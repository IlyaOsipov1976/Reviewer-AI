namespace ReviewerAi.Api;

public record DiffChunk(
    string FileName,
    int ChunkIndex,
    int TotalChunks,
    string Content,
    int StartLine,
    int EndLine);
