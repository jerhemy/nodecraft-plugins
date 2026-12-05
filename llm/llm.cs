// Nodecraft plugin: LLM Chat. The server builds this file itself (a .NET 10 file-based app) and loads it.
// It needs no NuGet packages beyond the SDK. Works with any OpenAI-compatible chat completions API:
// OpenAI, Azure OpenAI (v1 endpoint), OpenRouter, Groq, Together, Mistral, Ollama, LM Studio, vLLM, llama.cpp…
#:package Nodecraft.Abstractions@0.1.0
#:property Title=LLM Chat
#:property Version=0.1.0
#:property Description=Calls an OpenAI-compatible chat completions endpoint.
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Nodecraft.Abstractions;
using Microsoft.Extensions.Logging;

namespace Nodecraft.Nodes.Llm;

[CredentialType("llm.openai", "OpenAI-compatible endpoint",
    Description = "Base URL and API key of an OpenAI-compatible API, e.g. https://api.openai.com/v1 or http://localhost:11434/v1 for Ollama.")]
public sealed class LlmEndpoint
{
    [CredentialField("Base URL", Required = true, Description = "The API root that /chat/completions is under, e.g. https://api.openai.com/v1.")]
    public string? BaseUrl { get; init; }

    [CredentialField("API key", Secret = true, Description = "Sent as 'Authorization: Bearer <key>'. Leave empty for local servers that don't need one.")]
    public string? ApiKey { get; init; }

    [CredentialField("Default model", Description = "Used when the node's Model is empty, e.g. gpt-4o-mini or llama3.1.")]
    public string? DefaultModel { get; init; }
}

public enum LlmResponseFormat
{
    /// <summary>Plain text.</summary>
    Text,

    /// <summary>Ask for a JSON object (response_format: json_object) and parse it.</summary>
    Json,

    /// <summary>Ask for JSON matching a schema (response_format: json_schema) and parse it.</summary>
    JsonSchema,
}

/// <summary>What one chat completion returned.</summary>
public sealed record LlmResult(
    string Text,
    JsonNode? Json,
    string Model,
    string? FinishReason,
    JsonNode? Usage,
    JsonArray Messages,
    double DurationMs);

[Node("llm.chat", "LLM Chat", Category = "AI/LLM", Icon = "sparkles",
      Description = "Sends a prompt to an OpenAI-compatible model and returns its reply.")]
public sealed partial class LlmChatNode(HttpClient http) : NodeBase
{
    // For servers on the LAN with self-signed certificates, when 'Ignore TLS errors' is on.
    private static readonly Lazy<HttpClient> InsecureClient = new(() => new HttpClient(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        SslOptions = { RemoteCertificateValidationCallback = (_, _, _, _) => true },
    })
    { Timeout = Timeout.InfiniteTimeSpan });

    [Input("Prompt", Description = "The user message. Expressions work, e.g. Summarize: {{ $json.body }}."), Editor(EditorKind.Multiline)]
    public partial string? Prompt { get; set; }

    [Input("System prompt", Description = "Instructions for the model, sent first."), Editor(EditorKind.Multiline)]
    public partial string? SystemPrompt { get; set; }

    [Input("Messages", Description = "Earlier conversation as [{ role, content }], e.g. the Messages of a previous LLM Chat. The prompt is added after them.")]
    public partial JsonArray? Messages { get; set; }

    [Input("Model", Description = "e.g. gpt-4o-mini, llama3.1, mistral-small. Empty uses the credential's default model.")]
    public partial string? Model { get; set; }

    [Parameter("Base URL", Description = "Overrides the credential's base URL, e.g. http://localhost:1234/v1. Needed when no credential is set.")]
    public string? BaseUrl { get; set; }

    [Parameter("Response format")]
    public LlmResponseFormat ResponseFormat { get; set; } = LlmResponseFormat.Text;

    [Parameter("JSON schema", Description = "The schema the reply must match, e.g. { \"type\": \"object\", \"properties\": { … } }."),
     Editor(EditorKind.Json), ShowWhen(nameof(ResponseFormat), LlmResponseFormat.JsonSchema)]
    public JsonNode? Schema { get; set; }

    [Parameter("Temperature", Description = "0 is most predictable, 1+ more varied. Empty uses the server's default.")]
    public double? Temperature { get; set; }

    [Parameter("Max tokens", Description = "Longest reply allowed. Empty uses the server's default.")]
    public int? MaxTokens { get; set; }

    [Parameter("Extra request fields", Description = "Merged into the request body for provider-specific options, e.g. { \"top_p\": 0.9, \"seed\": 1 }."),
     Editor(EditorKind.Json)]
    public JsonObject? ExtraBody { get; set; }

    [Parameter("Timeout (seconds)")]
    public int TimeoutSeconds { get; set; } = 120;

    [Parameter("Ignore TLS errors", Description = "Accept any server certificate. Insecure: only for trusted local servers.")]
    public bool IgnoreTlsErrors { get; set; }

    [Credential("llm.openai")]
    public LlmEndpoint? Endpoint { get; set; }

    [Output("Result")]
    public partial LlmResult Result { get; set; }

    public override async ValueTask ExecuteAsync(INodeContext context, CancellationToken cancellationToken)
    {
        var url = CompletionsUrl(!string.IsNullOrWhiteSpace(BaseUrl) ? BaseUrl : Endpoint?.BaseUrl);
        var model = !string.IsNullOrWhiteSpace(Model) ? Model.Trim()
            : !string.IsNullOrWhiteSpace(Endpoint?.DefaultModel) ? Endpoint.DefaultModel.Trim()
            : throw new NodeExecutionException("Set a model: the Model input or the credential's default model.") { Port = "model" };

        var messages = BuildMessages();
        var body = new JsonObject
        {
            ["model"] = model,
            ["messages"] = messages.DeepClone(),
        };
        if (Temperature is { } temperature)
        {
            body["temperature"] = temperature;
        }

        if (MaxTokens is { } maxTokens)
        {
            body["max_tokens"] = maxTokens;
        }

        switch (ResponseFormat)
        {
            case LlmResponseFormat.Json:
                body["response_format"] = new JsonObject { ["type"] = "json_object" };
                break;
            case LlmResponseFormat.JsonSchema:
                if (Schema is null)
                {
                    throw new NodeExecutionException("Response format 'JSON schema' needs a JSON schema.");
                }

                body["response_format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["json_schema"] = new JsonObject { ["name"] = "response", ["strict"] = true, ["schema"] = Schema.DeepClone() },
                };
                break;
        }

        foreach (var (key, value) in ExtraBody ?? [])
        {
            body[key] = value?.DeepClone();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        if (!string.IsNullOrWhiteSpace(Endpoint?.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Endpoint.ApiKey.Trim());
        }

        if (IgnoreTlsErrors)
        {
            context.Logger.LogWarning("TLS certificate validation is disabled for this request");
        }

        context.Logger.LogInformation("POST {Url} model {Model}, {Count} messages", url, model, messages.Count);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(TimeoutSeconds, 1, 3600)));
        var clock = Stopwatch.StartNew();
        HttpResponseMessage response;
        string text;
        try
        {
            response = await Client().SendAsync(request, timeout.Token);
            text = await response.Content.ReadAsStringAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new NodeExecutionException($"No reply from {url} within {TimeoutSeconds} s.") { Retryable = true };
        }
        catch (HttpRequestException e)
        {
            throw new NodeExecutionException($"Couldn't reach {url}: {e.Message}", e) { Retryable = true };
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var status = (int)response.StatusCode;
                throw new NodeExecutionException($"HTTP {status} from {url}: {ErrorMessage(text) ?? response.ReasonPhrase}")
                {
                    Retryable = status >= 500 || response.StatusCode == HttpStatusCode.TooManyRequests,
                };
            }
        }

        JsonNode? reply;
        try
        {
            reply = JsonNode.Parse(text);
        }
        catch (JsonException e)
        {
            throw new NodeExecutionException($"{url} didn't return JSON: {Shorten(text, 200)}", e);
        }

        var choice = reply?["choices"]?[0];
        var message = choice?["message"];
        var content = ContentText(message?["content"]);
        var finish = choice?["finish_reason"]?.GetValue<string>();
        var usage = reply?["usage"]?.DeepClone();
        context.Logger.LogInformation("Reply in {Elapsed:0} ms: {Length} chars, finish reason {Finish}, {Tokens} tokens",
            clock.Elapsed.TotalMilliseconds, content.Length, finish ?? "none", usage?["total_tokens"]?.ToString() ?? "?");
        if (finish == "length")
        {
            context.Logger.LogWarning("The reply was cut off at the token limit; raise Max tokens to get all of it.");
        }

        JsonNode? json = null;
        if (ResponseFormat != LlmResponseFormat.Text)
        {
            try
            {
                json = JsonNode.Parse(StripFences(content));
            }
            catch (JsonException e)
            {
                throw new NodeExecutionException($"The model's reply isn't valid JSON ({e.Message}). Reply starts with: {Shorten(content, 200)}", e)
                {
                    Retryable = true,
                };
            }
        }

        messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = content });
        Result = new LlmResult(content, json, reply?["model"]?.GetValue<string>() ?? model, finish, usage, messages,
            Math.Round(clock.Elapsed.TotalMilliseconds, 1));
    }

    private HttpClient Client()
    {
        if (IgnoreTlsErrors)
        {
            return InsecureClient.Value;
        }

        // The node's own timeout applies. HttpClient refuses changes after its first request (the next item).
        if (http.Timeout != Timeout.InfiniteTimeSpan)
        {
            http.Timeout = Timeout.InfiniteTimeSpan;
        }

        return http;
    }

    private JsonArray BuildMessages()
    {
        var messages = new JsonArray();
        var history = Messages?.Select(m => m?.DeepClone()).Where(m => m is not null).ToList() ?? [];
        var historyHasSystem = history.Any(m => m?["role"]?.GetValue<string>() == "system");
        if (!string.IsNullOrWhiteSpace(SystemPrompt) && !historyHasSystem)
        {
            messages.Add(new JsonObject { ["role"] = "system", ["content"] = SystemPrompt });
        }

        foreach (var message in history)
        {
            if (message is not JsonObject { } o || o["role"] is null)
            {
                throw new NodeExecutionException("Each message needs a role and content, e.g. { \"role\": \"user\", \"content\": \"Hi\" }.") { Port = "messages" };
            }

            messages.Add(o);
        }

        if (!string.IsNullOrWhiteSpace(Prompt))
        {
            messages.Add(new JsonObject { ["role"] = "user", ["content"] = Prompt });
        }

        if (!messages.Any(m => m?["role"]?.GetValue<string>() is "user" or "assistant" or "tool"))
        {
            throw new NodeExecutionException("Give the model something to answer: set the Prompt, or connect Messages.") { Port = "prompt" };
        }

        return messages;
    }

    private static string CompletionsUrl(string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new NodeExecutionException("Set an endpoint: pick an OpenAI-compatible endpoint credential, or fill in Base URL.");
        }

        var trimmed = baseUrl.Trim().TrimEnd('/');
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            throw new NodeExecutionException($"'{baseUrl}' isn't an http(s) URL.");
        }

        return trimmed.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase) ? trimmed : trimmed + "/chat/completions";
    }

    // Content is usually a string; some servers return a list of { type: "text", text } parts.
    private static string ContentText(JsonNode? content) => content switch
    {
        JsonValue v when v.GetValueKind() == JsonValueKind.String => v.GetValue<string>(),
        JsonArray parts => string.Concat(parts.Select(p => p?["text"]?.GetValue<string>() ?? "")),
        null => "",
        _ => content.ToJsonString(),
    };

    // Models sometimes wrap JSON in ```json fences even when asked not to.
    private static string StripFences(string text)
    {
        var trimmed = text.Trim();
        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            return trimmed;
        }

        var firstLine = trimmed.IndexOf('\n');
        var end = trimmed.LastIndexOf("```", StringComparison.Ordinal);
        return firstLine > 0 && end > firstLine ? trimmed[(firstLine + 1)..end].Trim() : trimmed;
    }

    private static string? ErrorMessage(string body)
    {
        try
        {
            var error = JsonNode.Parse(body)?["error"];
            return error is JsonObject o ? o["message"]?.ToString() : error?.ToString();
        }
        catch (JsonException)
        {
            return string.IsNullOrWhiteSpace(body) ? null : Shorten(body, 300);
        }
    }

    private static string Shorten(string text, int max)
    {
        var single = text.ReplaceLineEndings(" ");
        return single.Length <= max ? single : single[..(max - 1)] + "…";
    }
}
