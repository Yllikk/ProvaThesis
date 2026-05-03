using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ProvaThesis.API.Options;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class AiReviewService(
    IHttpClientFactory httpClientFactory,
    IOptions<OpenRouterOptions> options,
    ILogger<AiReviewService> logger) : IAiReviewService
{
    // Requirement: retry once on invalid JSON (initial + 1 retry).
    private const int MaxAttempts = 2;

    public async Task<string> ReviewModuleAsync(string prompt, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("Prompt is required.", nameof(prompt));
        }

        var moduleName = TryExtractModuleName(prompt) ?? "Unknown";

        var cfg = options.Value;
        var apiKey = ResolveApiKey(cfg);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                $"Missing OpenRouter API key. Configure `{OpenRouterOptions.SectionName}:ApiKey` or set environment variable `OPENROUTER_API_KEY`.");
        }

        var client = httpClientFactory.CreateClient("OpenRouter");

        Exception? lastError = null;
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var raw = await SendToOpenRouterAsync(client, cfg, prompt, cancellationToken);
                LogLarge(logger, LogLevel.Debug, "OpenRouter raw response for module {ModuleName}: {Raw}", moduleName, raw);

                if (TryParseAiJson(raw, out var jsonDoc, out var cleaned))
                {
                    LogLarge(logger, LogLevel.Debug,
                        "OpenRouter cleaned JSON for module {ModuleName}: {Cleaned}", moduleName, cleaned);
                    logger.LogInformation("AI JSON parsed successfully for module {ModuleName}.", moduleName);

                    jsonDoc.Dispose();
                    return cleaned;
                }

                LogLarge(logger, LogLevel.Warning,
                    "Invalid AI JSON for module {ModuleName}. Clean attempt result: {Cleaned}", moduleName, cleaned);
                lastError = new InvalidOperationException("AI returned invalid JSON.");
            }
            catch (TimeoutException ex)
            {
                lastError = ex;
                logger.LogWarning(ex, "OpenRouter timeout for module {ModuleName} (attempt {Attempt}/{MaxAttempts}).",
                    moduleName, attempt, MaxAttempts);
            }
            catch (HttpRequestException ex)
            {
                lastError = ex;
                logger.LogWarning(ex, "OpenRouter HTTP failure for module {ModuleName} (attempt {Attempt}/{MaxAttempts}).",
                    moduleName, attempt, MaxAttempts);
            }
            catch (Exception ex)
            {
                lastError = ex;
                logger.LogWarning(ex, "OpenRouter review failed for module {ModuleName} (attempt {Attempt}/{MaxAttempts}).",
                    moduleName, attempt, MaxAttempts);
            }

            if (attempt < MaxAttempts)
            {
                await Task.Delay(GetRetryDelay(), cancellationToken);
            }
        }

        logger.LogError(lastError, "OpenRouter review ultimately failed for module {ModuleName}. Returning controlled JSON error object.",
            moduleName);
        return BuildControlledErrorJson(moduleName, lastError);
    }

    private static TimeSpan GetRetryDelay()
    {
        // Deterministic small backoff (avoid Random jitter for consistent behavior).
        return TimeSpan.FromMilliseconds(250);
    }

    private async Task<string> SendToOpenRouterAsync(HttpClient client, OpenRouterOptions cfg, string prompt, CancellationToken cancellationToken)
    {
        var apiKey = ResolveApiKey(cfg);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                $"Missing OpenRouter API key. Configure `{OpenRouterOptions.SectionName}:ApiKey` or set environment variable `OPENROUTER_API_KEY`.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var body = new
        {
            model = cfg.Model,
            messages = new object[]
            {
                new
                {
                    role = "system",
                    content =
                        "Role: senior software architect reviewer. " +
                        "Return ONLY valid JSON (one JSON object). " +
                        "No markdown, no explanations, no backticks, no extra text. " +
                        "Follow the scoring rubric and schema exactly."
                },
                new { role = "user", content = prompt }
            },
            // Deterministic settings.
            temperature = 0.0,
            top_p = 1.0,
            presence_penalty = 0.0,
            frequency_penalty = 0.0,
            // If the provider supports it, enforce JSON-only output.
            response_format = new { type = "json_object" }
        };

        request.Content = new StringContent(
            JsonSerializer.Serialize(body),
            Encoding.UTF8,
            "application/json");

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"OpenRouter request timed out for module '{TryExtractModuleName(prompt) ?? "Unknown"}'.", ex);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            string? errorBody = null;
            try
            {
                using var sr = new StreamReader(stream, leaveOpen: true);
                errorBody = await sr.ReadToEndAsync(cancellationToken);
            }
            catch
            {
                // ignore
            }

            logger.LogWarning("OpenRouter API returned {StatusCode}. Body: {Body}", (int)response.StatusCode, errorBody);
            response.EnsureSuccessStatusCode();
        }

        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var content = ExtractAssistantContent(doc);
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException("OpenRouter response did not contain choices[0].message.content.");
        }

        return content;
    }

    private static string? ExtractAssistantContent(JsonDocument doc)
    {
        if (doc.RootElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!doc.RootElement.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        if (choices.GetArrayLength() == 0)
        {
            return null;
        }

        var choice0 = choices[0];
        if (choice0.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!choice0.TryGetProperty("message", out var msg) || msg.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!msg.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return content.GetString();
    }

    public static bool TryParseAiJson(string response, out JsonDocument result)
        => TryParseAiJson(response, out result, out _);

    private static bool TryParseAiJson(string response, out JsonDocument result, out string cleanedJson)
    {
        result = default!;
        cleanedJson = string.Empty;

        if (string.IsNullOrWhiteSpace(response))
        {
            return false;
        }

        // First attempt: raw parse
        if (TryParseJsonObject(response, out result, out cleanedJson))
        {
            return true;
        }

        // Second attempt: strip code fences + extract JSON object region
        var cleaned = CleanAiResponse(response);
        if (TryParseJsonObject(cleaned, out result, out cleanedJson))
        {
            return true;
        }

        // Third attempt: try extracting a balanced JSON object substring
        var extracted = ExtractFirstJsonObject(cleaned);
        if (!string.IsNullOrWhiteSpace(extracted) && TryParseJsonObject(extracted, out result, out cleanedJson))
        {
            return true;
        }

        cleanedJson = string.IsNullOrWhiteSpace(extracted) ? cleaned : extracted;
        return false;
    }

    private static bool TryParseJsonObject(string s, out JsonDocument doc, out string normalized)
    {
        doc = default!;
        normalized = string.Empty;

        var trimmed = s.Trim();
        if (trimmed.Length == 0)
        {
            return false;
        }

        // Prefer extracting object boundaries if there is extra text.
        var candidate = ExtractFirstJsonObject(trimmed) ?? trimmed;
        candidate = candidate.Trim();
        if (candidate.Length == 0)
        {
            return false;
        }

        try
        {
            doc = JsonDocument.Parse(candidate);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                doc.Dispose();
                return false;
            }

            normalized = doc.RootElement.GetRawText();
            normalized = normalized.Trim();
            if (!normalized.StartsWith('{') || !normalized.EndsWith('}'))
            {
                doc.Dispose();
                normalized = string.Empty;
                return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string CleanAiResponse(string response)
    {
        var s = response.Trim();

        // Remove common markdown code fences.
        // Handles: ```json ... ``` and ``` ... ```
        s = StripCodeFences(s);
        s = s.Trim();

        // Remove leading "json" token if model echoed it (rare).
        if (s.StartsWith("json", StringComparison.OrdinalIgnoreCase))
        {
            s = s[4..].TrimStart();
        }

        return s;
    }

    private static string StripCodeFences(string s)
    {
        var trimmed = s.Trim();
        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            return s;
        }

        // Drop first fence line
        var firstNewline = trimmed.IndexOf('\n');
        if (firstNewline < 0)
        {
            return s;
        }

        var body = trimmed[(firstNewline + 1)..];
        var lastFence = body.LastIndexOf("```", StringComparison.Ordinal);
        if (lastFence >= 0)
        {
            body = body[..lastFence];
        }

        return body;
    }

    private static string? ExtractFirstJsonObject(string s)
    {
        var start = s.IndexOf('{');
        if (start < 0)
        {
            return null;
        }

        var depth = 0;
        var inString = false;
        var escape = false;
        for (var i = start; i < s.Length; i++)
        {
            var c = s[i];
            if (inString)
            {
                if (escape)
                {
                    escape = false;
                    continue;
                }

                if (c == '\\')
                {
                    escape = true;
                    continue;
                }

                if (c == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (c == '"')
            {
                inString = true;
                continue;
            }

            if (c == '{')
            {
                depth++;
                continue;
            }

            if (c == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return s[start..(i + 1)];
                }
            }
        }

        // Fallback: last '}' if braces were unbalanced
        var end = s.LastIndexOf('}');
        return end > start ? s[start..(end + 1)] : null;
    }

    private static string? TryExtractModuleName(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return null;
        }

        const string marker = "MODULE NAME:";
        var idx = prompt.IndexOf(marker, StringComparison.Ordinal);
        if (idx < 0)
        {
            return null;
        }

        idx += marker.Length;
        var end = prompt.IndexOfAny(['\r', '\n'], idx);
        if (end < 0)
        {
            end = prompt.Length;
        }

        var name = prompt[idx..end].Trim();
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }

    private static string BuildControlledErrorJson(string moduleName, Exception? ex)
    {
        var safeMessage = ex?.Message ?? "Unknown AI error.";
        var obj = new
        {
            moduleName,
            isAnalyzable = true,
            notAnalyzableReason = "",
            architectureDeductions = Array.Empty<string>(),
            securityDeductions = Array.Empty<string>(),
            codeQualityDeductions = Array.Empty<string>(),
            bestPracticesDeductions = Array.Empty<string>(),
            // Safe default scores for failure fallback (never 0 unless non-analyzable).
            architectureScore = 10,
            securityScore = 10,
            codeQualityScore = 10,
            bestPracticesScore = 10,
            goodPractices = Array.Empty<string>(),
            badPractices = Array.Empty<string>(),
            recommendations = new[] { "AI review failed or returned invalid JSON. Please retry or inspect logs." },
            architectureAnalysis = new
            {
                layering = "",
                separationOfConcerns = "",
                coupling = ""
            },
            securityIssues = Array.Empty<string>(),
            performanceIssues = Array.Empty<string>(),
            structureRating = 40,
            overallRating = 40,
            summary = $"AI review error: {safeMessage}"
        };

        return JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = true });
    }

    private static string? ResolveApiKey(OpenRouterOptions cfg)
    {
        if (!string.IsNullOrWhiteSpace(cfg.ApiKey))
        {
            return cfg.ApiKey;
        }

        // Optional fallback for production setups and CI.
        return Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
    }

    private static void LogLarge(ILogger logger, LogLevel level, string messageTemplate, string moduleName, string value)
    {
        // Avoid massive log lines while still being useful for debugging AI inconsistencies.
        const int maxChars = 4000;
        var s = value ?? string.Empty;
        if (s.Length > maxChars)
        {
            s = s[..maxChars] + "...[truncated]";
        }

        logger.Log(level, messageTemplate, moduleName, s);
    }
}

