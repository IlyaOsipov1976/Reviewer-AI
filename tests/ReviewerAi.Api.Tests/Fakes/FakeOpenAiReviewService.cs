namespace ReviewerAi.Api.Tests.Fakes;

public sealed class FakeOpenAiReviewService : IOpenAiReviewService
{
    public List<ReviewFinding> FindingsToReturn { get; set; } = [];
    public List<DiffChunk> ReviewedChunks { get; } = [];

    public Task<IReadOnlyList<ReviewFinding>> ReviewChunkAsync(
        DiffChunk chunk, CancellationToken cancellationToken)
    {
        ReviewedChunks.Add(chunk);
        return Task.FromResult<IReadOnlyList<ReviewFinding>>(FindingsToReturn);
    }
}
