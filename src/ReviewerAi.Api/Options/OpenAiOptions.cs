namespace ReviewerAi.Api;

public record OpenAiOptions
{
    public string ApiKey { get; init; } = string.Empty;
    public string Model { get; init; } = "gpt-4o";
    public int MaxTokensPerChunk { get; init; } = 3000;
    public float Temperature { get; init; } = 0.2f;
}
