using System.Text.Json;

namespace ReviewerAi.Api;

public static class WebhookEndpoints
{
    public static void MapWebhookEndpoints(this WebApplication app)
    {
        app.MapPost("/webhook/github", HandleGitHubWebhookAsync)
           .WithName("GitHubWebhook")
           .DisableAntiforgery();

        app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "Reviewer-AI" }))
           .WithName("Health");
    }

    private static async Task<IResult> HandleGitHubWebhookAsync(
        HttpContext context,
        IWebhookValidator validator,
        IServiceScopeFactory scopeFactory,
        ILogger<Program> logger)
    {
        context.Request.EnableBuffering();
        using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
        var rawBody = await reader.ReadToEndAsync();
        context.Request.Body.Position = 0;

        var signature = context.Request.Headers["X-Hub-Signature-256"].FirstOrDefault() ?? string.Empty;
        if (!validator.IsValidSignature(rawBody, signature))
        {
            logger.LogWarning("Invalid webhook signature from {IP}.", context.Connection.RemoteIpAddress);
            return Results.Unauthorized();
        }

        var eventType = context.Request.Headers["X-GitHub-Event"].FirstOrDefault() ?? string.Empty;
        var deliveryId = context.Request.Headers["X-GitHub-Delivery"].FirstOrDefault() ?? string.Empty;

        if (eventType != "pull_request")
            return Results.Ok();

        PullRequestWebhookPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<PullRequestWebhookPayload>(rawBody);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to parse webhook payload for delivery {DeliveryId}.", deliveryId);
            return Results.BadRequest("Invalid payload.");
        }

        if (payload is null || payload.Installation is null)
            return Results.Ok();

        if (payload.Action is not ("opened" or "synchronize" or "reopened"))
            return Results.Ok();

        var reviewRequest = new ReviewRequest(
            Owner: payload.Repository.Owner.Login,
            Repo: payload.Repository.Name,
            PrNumber: payload.PullRequest.Number,
            PrTitle: payload.PullRequest.Title,
            CommitSha: payload.PullRequest.Head.Sha,
            InstallationId: payload.Installation.Id,
            DeliveryId: deliveryId);

        _ = Task.Run(async () =>
        {
            using var scope = scopeFactory.CreateScope();
            var pipeline = scope.ServiceProvider.GetRequiredService<IReviewPipeline>();
            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));
            await pipeline.RunAsync(reviewRequest, cts.Token);
        });

        logger.LogInformation(
            "Accepted webhook for {Owner}/{Repo}#{PrNumber} delivery={DeliveryId}.",
            reviewRequest.Owner, reviewRequest.Repo, reviewRequest.PrNumber, deliveryId);

        return Results.Accepted();
    }
}
