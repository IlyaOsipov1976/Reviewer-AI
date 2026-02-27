namespace ReviewerAi.Api;

public interface IDiffChunker
{
    IReadOnlyList<DiffChunk> Chunk(ParsedDiff diff);
}
