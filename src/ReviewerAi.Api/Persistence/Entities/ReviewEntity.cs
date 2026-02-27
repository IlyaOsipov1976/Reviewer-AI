namespace ReviewerAi.Api;

public class ReviewEntity
{
    public Guid Id { get; set; }
    public string DeliveryId { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public string Repo { get; set; } = string.Empty;
    public int PrNumber { get; set; }
    public string PrTitle { get; set; } = string.Empty;
    public string CommitSha { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public int FilesReviewed { get; set; }
    public int ChunksProcessed { get; set; }
    public int FindingCount { get; set; }
    public ReviewStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public List<FindingEntity> Findings { get; set; } = [];
}

public enum ReviewStatus { Pending, Completed, Failed }
