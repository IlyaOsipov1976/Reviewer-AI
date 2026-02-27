namespace ReviewerAi.Api;

public record ReviewResult(
    IReadOnlyList<ReviewFinding> Findings,
    string Summary,
    int FilesReviewed,
    int ChunksProcessed);
