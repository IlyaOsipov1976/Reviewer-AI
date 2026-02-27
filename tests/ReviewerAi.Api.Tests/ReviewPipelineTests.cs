using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ReviewerAi.Api.Tests.Fakes;

namespace ReviewerAi.Api.Tests;

public class ReviewPipelineTests
{
    private static readonly ReviewRequest TestRequest = new(
        Owner: "testowner",
        Repo: "testrepo",
        PrNumber: 42,
        PrTitle: "Test PR",
        CommitSha: "abc1234567890",
        InstallationId: 1,
        DeliveryId: "delivery-001");

    private static readonly string TestDiff = """
        diff --git a/src/Foo.cs b/src/Foo.cs
        index abc..def 100644
        --- a/src/Foo.cs
        +++ b/src/Foo.cs
        @@ -1,3 +1,4 @@
         using System;
        +using System.Linq;

         namespace App
        """;

    private static (ReviewPipeline pipeline, FakeGitHubService github, FakeOpenAiReviewService openAi, FakeReviewRepository repo)
        CreatePipeline(ReviewFinding? finding = null)
    {
        var github = new FakeGitHubService { DiffToReturn = TestDiff };
        var openAi = new FakeOpenAiReviewService();
        if (finding is not null)
            openAi.FindingsToReturn = [finding];

        var repo = new FakeReviewRepository();
        var reviewOptions = Options.Create(new ReviewOptions());
        var diffParserOptions = Options.Create(new ReviewOptions());

        var pipeline = new ReviewPipeline(
            github,
            new DiffParser(diffParserOptions),
            new DiffChunker(reviewOptions),
            openAi,
            repo,
            reviewOptions,
            NullLogger<ReviewPipeline>.Instance);

        return (pipeline, github, openAi, repo);
    }

    [Fact]
    public async Task RunAsync_HappyPath_PostsCommentAndCompletes()
    {
        var (pipeline, github, openAi, repo) = CreatePipeline();

        await pipeline.RunAsync(TestRequest, CancellationToken.None);

        Assert.Single(repo.CreatedReviews);
        Assert.Single(repo.CompletedReviews);
        Assert.Empty(repo.FailedReviews);
        Assert.Single(github.PostedIssueComments);
        Assert.Single(github.PostedReviewComments);
    }

    [Fact]
    public async Task RunAsync_DuplicateDelivery_Skips()
    {
        var (pipeline, github, _, repo) = CreatePipeline();
        repo.ExistingDeliveryIds.Add("delivery-001");

        await pipeline.RunAsync(TestRequest, CancellationToken.None);

        Assert.Empty(repo.CreatedReviews);
        Assert.Empty(github.PostedIssueComments);
    }

    [Fact]
    public async Task RunAsync_WithFindings_IncludesInComment()
    {
        var finding = new ReviewFinding(
            FindingCategory.Bug, "high", "src/Foo.cs", 2,
            "Unused import", "System.Linq is imported but not used", null);
        var (pipeline, github, _, _) = CreatePipeline(finding);

        await pipeline.RunAsync(TestRequest, CancellationToken.None);

        var comment = github.PostedReviewComments[0].Body;
        Assert.Contains("Reviewer-AI Code Review", comment);
        Assert.Contains("Bug", comment);
        Assert.Contains("Unused import", comment);
    }

    [Fact]
    public async Task RunAsync_NoFindings_PostsLGTM()
    {
        var (pipeline, github, _, _) = CreatePipeline();

        await pipeline.RunAsync(TestRequest, CancellationToken.None);

        var comment = github.PostedReviewComments[0].Body;
        Assert.Contains("No issues detected", comment);
    }

    [Fact]
    public void FormatReviewComment_GroupsByCategory()
    {
        var result = new ReviewResult(
            Findings:
            [
                new ReviewFinding(FindingCategory.Bug, "high", "a.cs", 1, "Bug1", "desc", null),
                new ReviewFinding(FindingCategory.Security, "critical", "b.cs", 2, "Sec1", "desc", null),
                new ReviewFinding(FindingCategory.Bug, "low", "c.cs", 3, "Bug2", "desc", null),
            ],
            Summary: "Found 3 issues",
            FilesReviewed: 3,
            ChunksProcessed: 3);

        var comment = ReviewPipeline.FormatReviewComment(result, TestRequest);

        Assert.Contains("### Bug (2)", comment);
        Assert.Contains("### Security (1)", comment);
    }
}
