namespace ReviewerAi.Api;

public record ReviewFinding(
    FindingCategory Category,
    string Severity,
    string FileName,
    int? LineNumber,
    string Title,
    string Description,
    string? SuggestedFix);
