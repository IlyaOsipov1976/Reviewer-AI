namespace ReviewerAi.Api;

public record ReviewRequest(
    string Owner,
    string Repo,
    int PrNumber,
    string PrTitle,
    string CommitSha,
    long InstallationId,
    string DeliveryId);
