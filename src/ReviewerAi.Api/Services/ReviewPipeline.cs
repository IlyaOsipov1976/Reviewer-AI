using System.Text;
using Microsoft.Extensions.Options;

namespace ReviewerAi.Api;

public class ReviewPipeline(
    IGitHubService gitHub,
    IDiffParser diffParser,
    IDiffChunker diffChunker,
    IOpenAiReviewService openAi,
    IReviewRepository repository,
    IOptions<ReviewOptions> reviewOptions,
    ILogger<ReviewPipeline> logger) : IReviewPipeline
{
    public async Task RunAsync(ReviewRequest request, CancellationToken cancellationToken)
    {
        if (await repository.ExistsByDeliveryIdAsync(request.DeliveryId, cancellationToken))
        {
            logger.LogInformation("Delivery {DeliveryId} already processed, skipping.", request.DeliveryId);
            return;
        }

        var review = await repository.CreatePendingAsync(request, cancellationToken);

        try
        {
            await gitHub.PostIssueCommentAsync(
                request.Owner, request.Repo, request.PrNumber,
                "> **Reviewer-AI** is analyzing this PR. Results will appear shortly...",
                request.InstallationId, cancellationToken);

            var rawDiff = await gitHub.GetPullRequestDiffAsync(
                request.Owner, request.Repo, request.PrNumber,
                request.InstallationId, cancellationToken);

            var parsedDiff = diffParser.Parse(rawDiff);
            var chunks = diffChunker.Chunk(parsedDiff);

            logger.LogInformation("PR {Owner}/{Repo}#{PrNumber}: {Files} files, {Chunks} chunks.",
                request.Owner, request.Repo, request.PrNumber, parsedDiff.Files.Count, chunks.Count);

            var semaphore = new SemaphoreSlim(reviewOptions.Value.MaxConcurrentChunks);
            var findingTasks = chunks.Select(async chunk =>
            {
                await semaphore.WaitAsync(cancellationToken);
                try { return await openAi.ReviewChunkAsync(chunk, cancellationToken); }
                finally { semaphore.Release(); }
            });

            var chunkResults = await Task.WhenAll(findingTasks);
            var allFindings = chunkResults.SelectMany(f => f).ToList();

            var result = new ReviewResult(
                Findings: allFindings,
                Summary: BuildSummary(allFindings, parsedDiff.Files.Count),
                FilesReviewed: parsedDiff.Files.Count,
                ChunksProcessed: chunks.Count);

            await repository.CompleteAsync(review.Id, result, cancellationToken);

            var commentBody = FormatReviewComment(result, request);
            await gitHub.PostReviewCommentAsync(
                request.Owner, request.Repo, request.PrNumber,
                request.CommitSha, commentBody,
                request.InstallationId, cancellationToken);

            logger.LogInformation("Review complete for {Owner}/{Repo}#{PrNumber}: {Count} findings.",
                request.Owner, request.Repo, request.PrNumber, allFindings.Count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Review pipeline failed for {Owner}/{Repo}#{PrNumber}.",
                request.Owner, request.Repo, request.PrNumber);
            await repository.FailAsync(review.Id, ex.Message, CancellationToken.None);
        }
    }

    private static string BuildSummary(List<ReviewFinding> findings, int fileCount)
    {
        if (findings.Count == 0)
            return $"No issues found across {fileCount} file(s). LGTM!";

        var critical = findings.Count(f => f.Severity == "critical");
        var high = findings.Count(f => f.Severity == "high");
        var parts = new List<string> { $"Found {findings.Count} issue(s) in {fileCount} file(s)" };
        if (critical > 0) parts.Add($"including {critical} critical");
        if (high > 0) parts.Add($"{high} high severity");
        return string.Join(", ", parts) + ".";
    }

    public static string FormatReviewComment(ReviewResult result, ReviewRequest request)
    {
        var severityOrder = new Dictionary<string, int>
        {
            ["critical"] = 0, ["high"] = 1, ["medium"] = 2, ["low"] = 3, ["info"] = 4
        };

        var sb = new StringBuilder();
        sb.AppendLine("## Reviewer-AI Code Review");
        sb.AppendLine();
        sb.AppendLine($"**Summary:** {result.Summary}");
        sb.AppendLine($"**Files reviewed:** {result.FilesReviewed} | **Chunks processed:** {result.ChunksProcessed}");
        sb.AppendLine();

        if (result.Findings.Count == 0)
        {
            sb.AppendLine("> No issues detected. Great work!");
            return sb.ToString();
        }

        var categories = new[] { FindingCategory.Bug, FindingCategory.Security,
            FindingCategory.Performance, FindingCategory.Architecture, FindingCategory.CleanCode };

        foreach (var category in categories)
        {
            var catFindings = result.Findings
                .Where(f => f.Category == category)
                .OrderBy(f => severityOrder.GetValueOrDefault(f.Severity, 99))
                .ToList();

            if (catFindings.Count == 0) continue;

            var label = category switch
            {
                FindingCategory.Bug => "Bug",
                FindingCategory.Security => "Security",
                FindingCategory.Performance => "Performance",
                FindingCategory.Architecture => "Architecture",
                FindingCategory.CleanCode => "Clean Code",
                _ => category.ToString()
            };

            sb.AppendLine($"### {label} ({catFindings.Count})");
            sb.AppendLine();

            foreach (var f in catFindings)
            {
                var loc = f.LineNumber.HasValue ? $"`{f.FileName}:{f.LineNumber}`" : $"`{f.FileName}`";
                sb.AppendLine($"#### [{f.Severity.ToUpperInvariant()}] {f.Title}");
                sb.AppendLine($"**Location:** {loc}");
                sb.AppendLine();
                sb.AppendLine(f.Description);
                if (!string.IsNullOrWhiteSpace(f.SuggestedFix))
                {
                    sb.AppendLine();
                    sb.AppendLine($"**Suggested fix:** {f.SuggestedFix}");
                }
                sb.AppendLine();
                sb.AppendLine("---");
                sb.AppendLine();
            }
        }

        sb.AppendLine($"<sub>Reviewer-AI for commit {request.CommitSha[..7]}</sub>");
        return sb.ToString();
    }
}
