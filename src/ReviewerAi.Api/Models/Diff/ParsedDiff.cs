namespace ReviewerAi.Api;

public record ParsedDiff(IReadOnlyList<DiffFile> Files);

public record DiffFile(
    string FileName,
    string OldFileName,
    DiffChangeType ChangeType,
    IReadOnlyList<DiffHunk> Hunks);

public record DiffHunk(
    int OldStart,
    int OldCount,
    int NewStart,
    int NewCount,
    string Header,
    IReadOnlyList<DiffLine> Lines);

public record DiffLine(DiffLineType Type, int? OldLineNumber, int? NewLineNumber, string Content);

public enum DiffChangeType { Added, Modified, Deleted, Renamed }

public enum DiffLineType { Context, Added, Removed }
