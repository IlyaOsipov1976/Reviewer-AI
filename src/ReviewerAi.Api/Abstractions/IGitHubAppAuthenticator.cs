namespace ReviewerAi.Api;

public interface IGitHubAppAuthenticator
{
    string GenerateJwt();
    Task<string> GetInstallationTokenAsync(long installationId, CancellationToken cancellationToken);
}
