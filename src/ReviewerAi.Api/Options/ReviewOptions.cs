namespace ReviewerAi.Api;

public record ReviewOptions
{
    public int MaxChunkLines { get; init; } = 150;
    public int MaxConcurrentChunks { get; init; } = 5;
    public int MaxFileSizeBytes { get; init; } = 512_000;
    public string[] ExcludedExtensions { get; init; } =
        [".lock", ".min.js", ".min.css", ".png", ".jpg", ".jpeg", ".gif", ".svg", ".pdf"];
}
