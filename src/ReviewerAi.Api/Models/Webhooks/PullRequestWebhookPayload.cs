using System.Text.Json.Serialization;

namespace ReviewerAi.Api;

public record PullRequestWebhookPayload
{
    [JsonPropertyName("action")]
    public string Action { get; init; } = string.Empty;

    [JsonPropertyName("number")]
    public int Number { get; init; }

    [JsonPropertyName("pull_request")]
    public PullRequestInfo PullRequest { get; init; } = new();

    [JsonPropertyName("repository")]
    public RepositoryInfo Repository { get; init; } = new();

    [JsonPropertyName("installation")]
    public InstallationInfo? Installation { get; init; }
}
