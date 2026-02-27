using Microsoft.EntityFrameworkCore;

namespace ReviewerAi.Api;

public class ReviewRepository(ReviewerAiDbContext db) : IReviewRepository
{
    public async Task<bool> ExistsByDeliveryIdAsync(string deliveryId, CancellationToken cancellationToken)
    {
        return await db.Reviews.AnyAsync(r => r.DeliveryId == deliveryId, cancellationToken);
    }

    public async Task<ReviewEntity> CreatePendingAsync(ReviewRequest request, CancellationToken cancellationToken)
    {
        var entity = new ReviewEntity
        {
            Id = Guid.NewGuid(),
            DeliveryId = request.DeliveryId,
            Owner = request.Owner,
            Repo = request.Repo,
            PrNumber = request.PrNumber,
            PrTitle = request.PrTitle,
            CommitSha = request.CommitSha,
            Status = ReviewStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Reviews.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task CompleteAsync(Guid reviewId, ReviewResult result, CancellationToken cancellationToken)
    {
        var entity = await db.Reviews.FindAsync([reviewId], cancellationToken)
            ?? throw new InvalidOperationException($"Review {reviewId} not found.");

        entity.Status = ReviewStatus.Completed;
        entity.Summary = result.Summary;
        entity.FilesReviewed = result.FilesReviewed;
        entity.ChunksProcessed = result.ChunksProcessed;
        entity.FindingCount = result.Findings.Count;
        entity.CompletedAt = DateTimeOffset.UtcNow;

        var ordinal = 0;
        foreach (var finding in result.Findings)
        {
            entity.Findings.Add(new FindingEntity
            {
                Id = Guid.NewGuid(),
                ReviewId = reviewId,
                Category = finding.Category.ToString(),
                Severity = finding.Severity,
                FileName = finding.FileName,
                LineNumber = finding.LineNumber,
                Title = finding.Title,
                Description = finding.Description,
                SuggestedFix = finding.SuggestedFix,
                Ordinal = ordinal++
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task FailAsync(Guid reviewId, string errorMessage, CancellationToken cancellationToken)
    {
        var entity = await db.Reviews.FindAsync([reviewId], cancellationToken)
            ?? throw new InvalidOperationException($"Review {reviewId} not found.");

        entity.Status = ReviewStatus.Failed;
        entity.ErrorMessage = errorMessage;
        entity.CompletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }
}
