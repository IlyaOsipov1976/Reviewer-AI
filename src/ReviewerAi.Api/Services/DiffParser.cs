using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace ReviewerAi.Api;

public partial class DiffParser(IOptions<ReviewOptions> options) : IDiffParser
{
    [GeneratedRegex(@"^diff --git a/(.+) b/(.+)$")]
    private static partial Regex FileDiffPattern();

    [GeneratedRegex(@"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@(.*)$")]
    private static partial Regex HunkHeaderPattern();

    public ParsedDiff Parse(string rawDiff)
    {
        var files = new List<DiffFile>();
        var lines = rawDiff.Split('\n');
        var i = 0;

        while (i < lines.Length)
        {
            var match = FileDiffPattern().Match(lines[i]);
            if (!match.Success) { i++; continue; }

            var oldPath = match.Groups[1].Value.Trim();
            var newPath = match.Groups[2].Value.Trim();
            i++;

            while (i < lines.Length && !lines[i].StartsWith("@@") && !lines[i].StartsWith("diff "))
                i++;

            var ext = Path.GetExtension(newPath).ToLowerInvariant();
            if (options.Value.ExcludedExtensions.Contains(ext))
            {
                while (i < lines.Length && !lines[i].StartsWith("diff --git"))
                    i++;
                continue;
            }

            var hunks = new List<DiffHunk>();
            while (i < lines.Length && !lines[i].StartsWith("diff --git"))
            {
                var hunkMatch = HunkHeaderPattern().Match(lines[i]);
                if (!hunkMatch.Success) { i++; continue; }

                var oldStart = int.Parse(hunkMatch.Groups[1].Value);
                var oldCount = hunkMatch.Groups[2].Success ? int.Parse(hunkMatch.Groups[2].Value) : 1;
                var newStart = int.Parse(hunkMatch.Groups[3].Value);
                var newCount = hunkMatch.Groups[4].Success ? int.Parse(hunkMatch.Groups[4].Value) : 1;
                var header = hunkMatch.Groups[5].Value.Trim();
                i++;

                var diffLines = new List<DiffLine>();
                var oldLine = oldStart;
                var newLine = newStart;

                while (i < lines.Length && !lines[i].StartsWith("@@") && !lines[i].StartsWith("diff "))
                {
                    var line = lines[i];
                    if (line.StartsWith('+'))
                    {
                        diffLines.Add(new DiffLine(DiffLineType.Added, null, newLine++, line[1..]));
                    }
                    else if (line.StartsWith('-'))
                    {
                        diffLines.Add(new DiffLine(DiffLineType.Removed, oldLine++, null, line[1..]));
                    }
                    else if (line.StartsWith(' '))
                    {
                        diffLines.Add(new DiffLine(DiffLineType.Context, oldLine++, newLine++, line[1..]));
                    }
                    i++;
                }

                hunks.Add(new DiffHunk(oldStart, oldCount, newStart, newCount, header, diffLines));
            }

            var changeType = oldPath == "/dev/null" ? DiffChangeType.Added
                : newPath == "/dev/null" ? DiffChangeType.Deleted
                : oldPath != newPath ? DiffChangeType.Renamed
                : DiffChangeType.Modified;

            files.Add(new DiffFile(newPath, oldPath, changeType, hunks));
        }

        return new ParsedDiff(files);
    }
}
