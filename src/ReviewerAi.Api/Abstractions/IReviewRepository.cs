namespace ReviewerAi.Api;

public interface IReviewRepository
{
    Task<bool> ExistsByDeliveryIdAsync(string deliveryId, CancellationToken cancellationToken);
    Task<ReviewEntity> CreatePendingAsync(ReviewRequest request, CancellationToken cancellationToken);
    Task CompleteAsync(Guid reviewId, ReviewResult result, CancellationToken cancellationToken);
    Task FailAsync(Guid reviewId, string errorMessage, CancellationToken cancellationToken);
}
