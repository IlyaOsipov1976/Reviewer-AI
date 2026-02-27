using System.Text.Json.Serialization;

namespace ReviewerAi.Api;

public record RepositoryInfo
{
    [JsonPropertyName("full_name")]
    public string FullName { get; init; } = string.Empty;

    [JsonPropertyName("owner")]
    public GitHubUser Owner { get; init; } = new();

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
}
