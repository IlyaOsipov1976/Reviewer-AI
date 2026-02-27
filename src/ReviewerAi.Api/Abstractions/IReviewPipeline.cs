namespace ReviewerAi.Api;

public interface IReviewPipeline
{
    Task RunAsync(ReviewRequest request, CancellationToken cancellationToken);
}
