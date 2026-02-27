namespace ReviewerAi.Api.Tests.Fakes;

public sealed class FakeGitHubService : IGitHubService
{
    public string DiffToReturn { get; set; } = string.Empty;
    public List<(string Owner, string Repo, int PrNumber, string Body)> PostedIssueComments { get; } = [];
    public List<(string Owner, string Repo, int PrNumber, string CommitSha, string Body)> PostedReviewComments { get; } = [];

    public Task<string> GetPullRequestDiffAsync(
        string owner, string repo, int prNumber,
        long installationId, CancellationToken cancellationToken)
    {
        return Task.FromResult(DiffToReturn);
    }

    public Task PostReviewCommentAsync(
        string owner, string repo, int prNumber,
        string commitSha, string body,
        long installationId, CancellationToken cancellationToken)
    {
        PostedReviewComments.Add((owner, repo, prNumber, commitSha, body));
        return Task.CompletedTask;
    }

    public Task PostIssueCommentAsync(
        string owner, string repo, int prNumber,
        string body, long installationId, CancellationToken cancellationToken)
    {
        PostedIssueComments.Add((owner, repo, prNumber, body));
        return Task.CompletedTask;
    }
}
