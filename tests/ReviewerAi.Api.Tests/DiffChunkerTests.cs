using Microsoft.Extensions.Options;

namespace ReviewerAi.Api.Tests;

public class DiffChunkerTests
{
    private static DiffChunker CreateChunker(int maxChunkLines = 150)
    {
        var options = Options.Create(new ReviewOptions { MaxChunkLines = maxChunkLines });
        return new DiffChunker(options);
    }

    [Fact]
    public void Chunk_SmallFile_ReturnsSingleChunk()
    {
        var diff = new ParsedDiff([
            new DiffFile("src/Foo.cs", "src/Foo.cs", DiffChangeType.Modified, [
                new DiffHunk(1, 3, 1, 4, "", [
                    new DiffLine(DiffLineType.Context, 1, 1, "line1"),
                    new DiffLine(DiffLineType.Added, null, 2, "new"),
                    new DiffLine(DiffLineType.Context, 2, 3, "line2"),
                ])
            ])
        ]);

        var chunks = CreateChunker().Chunk(diff);

        Assert.Single(chunks);
        Assert.Equal("src/Foo.cs", chunks[0].FileName);
        Assert.Equal(0, chunks[0].ChunkIndex);
        Assert.Equal(1, chunks[0].TotalChunks);
    }

    [Fact]
    public void Chunk_LargeFile_SplitsIntoMultipleChunks()
    {
        var lines = Enumerable.Range(1, 10)
            .Select(i => new DiffLine(DiffLineType.Added, null, i, $"line{i}"))
            .ToList();

        var diff = new ParsedDiff([
            new DiffFile("big.cs", "big.cs", DiffChangeType.Modified, [
                new DiffHunk(1, 0, 1, 5, "", lines.Take(5).ToList()),
                new DiffHunk(10, 0, 10, 5, "", lines.Skip(5).ToList()),
            ])
        ]);

        var chunks = CreateChunker(maxChunkLines: 5).Chunk(diff);

        Assert.Equal(2, chunks.Count);
        Assert.Equal(0, chunks[0].ChunkIndex);
        Assert.Equal(1, chunks[1].ChunkIndex);
        Assert.Equal(2, chunks[0].TotalChunks);
        Assert.Equal(2, chunks[1].TotalChunks);
    }

    [Fact]
    public void Chunk_MultipleFiles_NeverMixesFiles()
    {
        var diff = new ParsedDiff([
            new DiffFile("a.cs", "a.cs", DiffChangeType.Modified, [
                new DiffHunk(1, 1, 1, 2, "", [
                    new DiffLine(DiffLineType.Added, null, 1, "a-line"),
                ])
            ]),
            new DiffFile("b.cs", "b.cs", DiffChangeType.Modified, [
                new DiffHunk(1, 1, 1, 2, "", [
                    new DiffLine(DiffLineType.Added, null, 1, "b-line"),
                ])
            ])
        ]);

        var chunks = CreateChunker().Chunk(diff);

        Assert.Equal(2, chunks.Count);
        Assert.Equal("a.cs", chunks[0].FileName);
        Assert.Equal("b.cs", chunks[1].FileName);
    }

    [Fact]
    public void Chunk_EmptyDiff_ReturnsEmpty()
    {
        var diff = new ParsedDiff([]);

        var chunks = CreateChunker().Chunk(diff);

        Assert.Empty(chunks);
    }

    [Fact]
    public void Chunk_ContentContainsDiffHeaders()
    {
        var diff = new ParsedDiff([
            new DiffFile("src/Foo.cs", "src/Foo.cs", DiffChangeType.Modified, [
                new DiffHunk(1, 2, 1, 3, "class Foo", [
                    new DiffLine(DiffLineType.Context, 1, 1, "old"),
                    new DiffLine(DiffLineType.Added, null, 2, "new"),
                ])
            ])
        ]);

        var chunks = CreateChunker().Chunk(diff);

        Assert.Contains("--- a/", chunks[0].Content);
        Assert.Contains("+++ b/", chunks[0].Content);
        Assert.Contains("@@", chunks[0].Content);
    }
}
