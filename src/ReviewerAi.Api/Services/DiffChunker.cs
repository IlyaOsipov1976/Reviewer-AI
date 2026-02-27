using System.Text;
using Microsoft.Extensions.Options;

namespace ReviewerAi.Api;

public class DiffChunker(IOptions<ReviewOptions> options) : IDiffChunker
{
    public IReadOnlyList<DiffChunk> Chunk(ParsedDiff diff)
    {
        var result = new List<DiffChunk>();
        var maxLines = options.Value.MaxChunkLines;

        foreach (var file in diff.Files)
        {
            var currentHunks = new List<DiffHunk>();
            var currentLineCount = 0;
            var fileChunks = new List<(int start, int end, string content)>();

            foreach (var hunk in file.Hunks)
            {
                if (currentLineCount + hunk.Lines.Count > maxLines && currentHunks.Count > 0)
                {
                    fileChunks.Add(BuildChunkContent(file, currentHunks));
                    currentHunks.Clear();
                    currentLineCount = 0;
                }

                currentHunks.Add(hunk);
                currentLineCount += hunk.Lines.Count;
            }

            if (currentHunks.Count > 0)
                fileChunks.Add(BuildChunkContent(file, currentHunks));

            for (var idx = 0; idx < fileChunks.Count; idx++)
            {
                var (start, end, content) = fileChunks[idx];
                result.Add(new DiffChunk(file.FileName, idx, fileChunks.Count, content, start, end));
            }
        }

        return result;
    }

    private static (int start, int end, string content) BuildChunkContent(
        DiffFile file, List<DiffHunk> hunks)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"--- a/{file.OldFileName}");
        sb.AppendLine($"+++ b/{file.FileName}");

        var allLines = hunks.SelectMany(h => h.Lines).ToList();
        var start = allLines.FirstOrDefault(l => l.NewLineNumber.HasValue)?.NewLineNumber ?? 0;
        var end = allLines.LastOrDefault(l => l.NewLineNumber.HasValue)?.NewLineNumber ?? 0;

        foreach (var hunk in hunks)
        {
            sb.AppendLine($"@@ -{hunk.OldStart},{hunk.OldCount} +{hunk.NewStart},{hunk.NewCount} @@ {hunk.Header}");
            foreach (var line in hunk.Lines)
            {
                var prefix = line.Type switch
                {
                    DiffLineType.Added => "+",
                    DiffLineType.Removed => "-",
                    _ => " "
                };
                sb.AppendLine(prefix + line.Content);
            }
        }

        return (start, end, sb.ToString());
    }
}
