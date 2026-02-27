namespace ReviewerAi.Api.Tests.Fakes;

public sealed class FakeReviewRepository : IReviewRepository
{
    public HashSet<string> ExistingDeliveryIds { get; } = [];
    public List<ReviewEntity> CreatedReviews { get; } = [];
    public List<(Guid ReviewId, ReviewResult Result)> CompletedReviews { get; } = [];
    public List<(Guid ReviewId, string ErrorMessage)> FailedReviews { get; } = [];

    public Task<bool> ExistsByDeliveryIdAsync(string deliveryId, CancellationToken cancellationToken)
    {
        return Task.FromResult(ExistingDeliveryIds.Contains(deliveryId));
    }

    public Task<ReviewEntity> CreatePendingAsync(ReviewRequest request, CancellationToken cancellationToken)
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
        CreatedReviews.Add(entity);
        return Task.FromResult(entity);
    }

    public Task CompleteAsync(Guid reviewId, ReviewResult result, CancellationToken cancellationToken)
    {
        CompletedReviews.Add((reviewId, result));
        return Task.CompletedTask;
    }

    public Task FailAsync(Guid reviewId, string errorMessage, CancellationToken cancellationToken)
    {
        FailedReviews.Add((reviewId, errorMessage));
        return Task.CompletedTask;
    }
}
