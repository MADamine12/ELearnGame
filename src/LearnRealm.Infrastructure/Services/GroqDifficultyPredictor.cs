using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LearnRealm.Infrastructure.Services;

/// <summary>Predicts question difficulty with the Groq chat API. Key comes from configuration "Groq:ApiKey".</summary>
public sealed class GroqDifficultyPredictor(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<GroqDifficultyPredictor> logger) : IDifficultyPredictor
{
    public async Task<DifficultyPrediction> PredictAsync(
        PredictDifficultyCommand command,
        CancellationToken cancellationToken)
    {
        var apiKey = configuration["Groq:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return Fallback("Groq API key is not configured.");
        }

        var model = configuration["Groq:Model"] ?? "llama-3.3-70b-versatile";
        var options = command.Options is { Count: > 0 } ? string.Join("; ", command.Options) : "none";
        var body = new
        {
            model,
            temperature = 0,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content =
                    "You rate educational quiz question difficulty. Reply ONLY with JSON: " +
                    "{\"difficulty\":\"Beginner|Easy|Medium|Hard|Expert\",\"reasoning\":\"one short sentence\"}." },
                new { role = "user", content =
                    $"Question type: {command.Type}\nQuestion: {command.Prompt}\nOptions: {options}" }
            }
        };

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions")
            {
                Content = JsonContent.Create(body)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            using var doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()!;
            using var result = JsonDocument.Parse(content);
            var name = result.RootElement.GetProperty("difficulty").GetString();
            var reasoning = result.RootElement.TryGetProperty("reasoning", out var r) ? r.GetString() ?? "" : "";
            if (Enum.TryParse<DifficultyLevel>(name, ignoreCase: true, out var level) && Enum.IsDefined(level))
            {
                return new DifficultyPrediction(level, DifficultyXp.For(level), reasoning);
            }

            return Fallback("Unrecognized difficulty from model.");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or KeyNotFoundException
                                       or InvalidOperationException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Groq difficulty prediction failed.");
            return Fallback("Prediction service unavailable.");
        }
    }

    private static DifficultyPrediction Fallback(string reason) =>
        new(DifficultyLevel.Medium, DifficultyXp.For(DifficultyLevel.Medium), reason);
}
