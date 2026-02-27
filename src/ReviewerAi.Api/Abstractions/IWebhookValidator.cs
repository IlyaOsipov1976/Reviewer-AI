namespace ReviewerAi.Api;

public interface IWebhookValidator
{
    bool IsValidSignature(string payload, string signatureHeader);
}
