using System.Text.Json.Serialization;

namespace ReviewerAi.Api;

public record InstallationInfo
{
    [JsonPropertyName("id")]
    public long Id { get; init; }
}
