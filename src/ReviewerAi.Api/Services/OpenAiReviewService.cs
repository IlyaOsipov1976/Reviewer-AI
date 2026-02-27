using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace ReviewerAi.Api;

public class OpenAiReviewService(
    IOptions<OpenAiOptions> options,
    ILogger<OpenAiReviewService> logger) : IOpenAiReviewService
{
    private readonly ChatClient _client = new(
        model: options.Value.Model,
        apiKey: options.Value.ApiKey);

    private const string SystemPrompt = """
        You are ReviewerAi, an expert code reviewer. Analyze the provided unified diff and identify issues.
        You MUST respond with ONLY valid JSON matching this exact schema, no additional text:

        {
          "findings": [
            {
              "category": "Bug|Security|Performance|CleanCode|Architecture",
              "severity": "critical|high|medium|low|info",
              "fileName": "path/to/file.ext",
              "lineNumber": 42,
              "title": "Short descriptive title (max 80 chars)",
              "description": "Detailed explanation of the issue",
              "suggestedFix": "Optional: concrete code or approach to fix this"
            }
          ]
        }

        Rules:
        - Only report issues in ADDED lines (lines starting with +). Do not flag removed code.
        - lineNumber refers to the new file line number shown in the diff.
        - If there are no issues, return { "findings": [] }.
        - Focus on: null dereferences, SQL injection, XSS, insecure deserialization, N+1 queries,
          missing input validation, hardcoded secrets, race conditions, memory leaks,
          SOLID violations, naming clarity, dead code.
        - Be precise. One finding per distinct issue. No duplicates across files.
        """;

    public async Task<IReadOnlyList<ReviewFinding>> ReviewChunkAsync(
        DiffChunk chunk, CancellationToken cancellationToken)
    {
        var userMessage = $"""
            Review the following diff for file: {chunk.FileName}
            (Chunk {chunk.ChunkIndex + 1} of {chunk.TotalChunks})

            ```diff
            {chunk.Content}
            ```
            """;

        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(SystemPrompt),
            new UserChatMessage(userMessage)
        };

        var completionOptions = new ChatCompletionOptions
        {
            ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat(),
            Temperature = options.Value.Temperature,
            MaxOutputTokenCount = options.Value.MaxTokensPerChunk
        };

        try
        {
            var completion = await _client.CompleteChatAsync(messages, completionOptions, cancellationToken);
            var json = completion.Value.Content[0].Text;

            logger.LogDebug("OpenAI response for {File} chunk {Index}: {Json}",
                chunk.FileName, chunk.ChunkIndex, json);

            var response = JsonSerializer.Deserialize<OpenAiResponse>(json);
            if (response?.Findings is null)
                return [];

            return response.Findings
                .Select(f => new ReviewFinding(
                    Category: Enum.TryParse<FindingCategory>(f.Category, ignoreCase: true, out var cat)
                        ? cat : FindingCategory.CleanCode,
                    Severity: f.Severity,
                    FileName: f.FileName,
                    LineNumber: f.LineNumber,
                    Title: f.Title,
                    Description: f.Description,
                    SuggestedFix: f.SuggestedFix))
                .ToList();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "OpenAI review failed for {File} chunk {Index}.",
                chunk.FileName, chunk.ChunkIndex);
            return [];
        }
    }

    private record OpenAiResponse(
        [property: JsonPropertyName("findings")] List<OpenAiFinding>? Findings);

    private record OpenAiFinding(
        [property: JsonPropertyName("category")] string Category,
        [property: JsonPropertyName("severity")] string Severity,
        [property: JsonPropertyName("fileName")] string FileName,
        [property: JsonPropertyName("lineNumber")] int? LineNumber,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("description")] string Description,
        [property: JsonPropertyName("suggestedFix")] string? SuggestedFix);
}
