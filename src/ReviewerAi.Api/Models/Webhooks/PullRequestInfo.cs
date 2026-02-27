using System.Text.Json.Serialization;

namespace ReviewerAi.Api;

public record PullRequestInfo
{
    [JsonPropertyName("number")]
    public int Number { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("body")]
    public string? Body { get; init; }

    [JsonPropertyName("html_url")]
    public string HtmlUrl { get; init; } = string.Empty;

    [JsonPropertyName("head")]
    public PrRef Head { get; init; } = new();

    [JsonPropertyName("base")]
    public PrRef Base { get; init; } = new();

    [JsonPropertyName("user")]
    public GitHubUser User { get; init; } = new();
}

public record PrRef
{
    [JsonPropertyName("sha")]
    public string Sha { get; init; } = string.Empty;

    [JsonPropertyName("ref")]
    public string Ref { get; init; } = string.Empty;
}

public record GitHubUser
{
    [JsonPropertyName("login")]
    public string Login { get; init; } = string.Empty;
}
