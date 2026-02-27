using Octokit;

namespace ReviewerAi.Api;

public class GitHubService(
    IGitHubAppAuthenticator authenticator,
    ILogger<GitHubService> logger,
    HttpClient httpClient) : IGitHubService
{
    private static GitHubClient CreateOctokitClient(string installationToken)
    {
        var client = new GitHubClient(new ProductHeaderValue("ReviewerAi", "1.0"));
        client.Credentials = new Credentials(installationToken);
        return client;
    }

    public async Task<string> GetPullRequestDiffAsync(
        string owner, string repo, int prNumber,
        long installationId, CancellationToken cancellationToken)
    {
        var token = await authenticator.GetInstallationTokenAsync(installationId, cancellationToken);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://api.github.com/repos/{owner}/{repo}/pulls/{prNumber}");
        request.Headers.Add("Authorization", $"Bearer {token}");
        request.Headers.Add("Accept", "application/vnd.github.v3.diff");
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        request.Headers.Add("User-Agent", "ReviewerAi/1.0");

        var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var diff = await response.Content.ReadAsStringAsync(cancellationToken);
        logger.LogInformation("Fetched diff for {Owner}/{Repo}#{PrNumber}: {Bytes} bytes.",
            owner, repo, prNumber, diff.Length);
        return diff;
    }

    public async Task PostReviewCommentAsync(
        string owner, string repo, int prNumber,
        string commitSha, string body,
        long installationId, CancellationToken cancellationToken)
    {
        var token = await authenticator.GetInstallationTokenAsync(installationId, cancellationToken);
        var client = CreateOctokitClient(token);

        var review = new PullRequestReviewCreate
        {
            Body = body,
            CommitId = commitSha,
            Event = PullRequestReviewEvent.Comment
        };

        await client.PullRequest.Review.Create(owner, repo, prNumber, review);
        logger.LogInformation("Posted review comment on {Owner}/{Repo}#{PrNumber}.", owner, repo, prNumber);
    }

    public async Task PostIssueCommentAsync(
        string owner, string repo, int prNumber,
        string body, long installationId, CancellationToken cancellationToken)
    {
        var token = await authenticator.GetInstallationTokenAsync(installationId, cancellationToken);
        var client = CreateOctokitClient(token);
        await client.Issue.Comment.Create(owner, repo, prNumber, body);
    }
}
