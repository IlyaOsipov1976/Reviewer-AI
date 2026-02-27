namespace ReviewerAi.Api;

public interface IOpenAiReviewService
{
    Task<IReadOnlyList<ReviewFinding>> ReviewChunkAsync(
        DiffChunk chunk, CancellationToken cancellationToken);
}
