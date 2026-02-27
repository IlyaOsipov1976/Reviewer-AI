namespace ReviewerAi.Api;

public interface IGitHubService
{
    Task<string> GetPullRequestDiffAsync(
        string owner, string repo, int prNumber,
        long installationId, CancellationToken cancellationToken);

    Task PostReviewCommentAsync(
        string owner, string repo, int prNumber,
        string commitSha, string body,
        long installationId, CancellationToken cancellationToken);

    Task PostIssueCommentAsync(
        string owner, string repo, int prNumber,
        string body, long installationId, CancellationToken cancellationToken);
}
