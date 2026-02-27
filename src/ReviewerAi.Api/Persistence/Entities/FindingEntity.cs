namespace ReviewerAi.Api;

public class FindingEntity
{
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public ReviewEntity Review { get; set; } = null!;
    public string Category { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public int? LineNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? SuggestedFix { get; set; }
    public int Ordinal { get; set; }
}
