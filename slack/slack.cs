// Nodecraft plugin: Slack. Starts a workflow for each message in a Slack channel, and posts replies.
// It needs no NuGet packages beyond the SDK, so it loads without approval.
//
// The trigger uses Slack's Socket Mode: Nodecraft opens a WebSocket to Slack, so it needs no public URL and no open port.
// Slack app setup (api.slack.com/apps → Create New App → From scratch):
//   1. Socket Mode: turn it on, and create an app-level token with the connections:write scope (xapp-…).
//   2. OAuth & Permissions → Bot Token Scopes: chat:write, channels:history, groups:history, app_mentions:read,
//      and channels:read + groups:read to use channel names instead of IDs. Install the app, copy the bot token (xoxb-…).
//   3. Event Subscriptions: turn them on and subscribe to the bot events message.channels, message.groups, app_mention.
//   4. Invite the app to the channel: /invite @your-app.
#:package Nodecraft.Abstractions@0.1.0
#:property Version=0.1.0
#:property Description=Starts workflows from Slack messages (Socket Mode) and posts replies.
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Nodecraft.Abstractions;
using Microsoft.Extensions.Logging;

namespace Nodecraft.Nodes.Slack;

[CredentialType("slack.app", "Slack app",
    Description = "A Slack app's bot token, and for the Slack Message trigger its app-level Socket Mode token.")]
public sealed class SlackApp
{
    [CredentialField("Bot token", Secret = true, Required = true,
        Description = "xoxb-… from OAuth & Permissions. Needs chat:write, plus channels:history/groups:history to read messages.")]
    public string? BotToken { get; init; }

    [CredentialField("App-level token", Secret = true,
        Description = "xapp-… with connections:write, from Basic Information → App-Level Tokens. Needed by the Slack Message trigger.")]
    public string? AppToken { get; init; }
}

public enum SlackTriggerOn
{
    /// <summary>Every message posted in the channels.</summary>
    Messages,

    /// <summary>Only messages that @mention the app.</summary>
    Mentions,
}

/// <summary>Holds a Socket Mode connection to Slack while its workflow is active, and starts a run per message.</summary>
[Node("slack.message", "Slack Message", Category = "Chat/Slack", Icon = "message-square",
      Description = "Starts the workflow when a message is posted in a Slack channel. Uses Socket Mode: no public URL needed.")]
public sealed partial class SlackMessageTrigger(HttpClient http) : TriggerBase
{
    private const int RecentEvents = 500;

    [Parameter("Channels", Description = "Channel IDs (C0123…) or names (#general), one per line or comma-separated. Empty: every channel the app is in.")]
    [Editor(EditorKind.Multiline)]
    public string? Channels { get; set; }

    [Parameter("Trigger on")]
    public SlackTriggerOn TriggerOn { get; set; } = SlackTriggerOn.Messages;

    [Parameter("Include thread replies", Description = "Also start for replies inside threads, not just new messages.")]
    public bool IncludeThreadReplies { get; set; }

    [Parameter("Ignore bots", Description = "Skip messages posted by bots and apps. Messages from this app itself are always skipped.")]
    public bool IgnoreBots { get; set; } = true;

    [Parameter("Test payload", Description = "The item a manual run from the editor starts with."), Editor(EditorKind.Json)]
    public JsonNode? TestPayload { get; set; }

    [Credential("slack.app", Required = true)]
    public SlackApp App { get; set; } = null!;

    public override async Task RunAsync(ITriggerContext context, CancellationToken cancellationToken)
    {
        var log = context.Logger;
        if (string.IsNullOrWhiteSpace(App.AppToken))
        {
            throw new InvalidOperationException("The Slack app credential needs an app-level token (xapp-…) for Socket Mode.");
        }

        var api = new SlackApi(http, App.BotToken!);
        var me = await api.CallAsync("auth.test", new JsonObject(), cancellationToken);
        var botUserId = me["user_id"]?.GetValue<string>();
        var botId = me["bot_id"]?.GetValue<string>();
        log.LogInformation("Signed in to Slack workspace {Team} as {User}", me["team"]?.GetValue<string>(), me["user"]?.GetValue<string>());

        var channels = await ResolveChannelsAsync(api, log, cancellationToken);
        var recent = new Queue<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        // Slack closes Socket Mode connections now and then (and asks for a refresh); reconnect until stopped.
        var failures = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var url = await OpenConnectionAsync(cancellationToken);
                using var socket = new ClientWebSocket();
                socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
                await socket.ConnectAsync(new Uri(url), cancellationToken);
                log.LogInformation("Connected to Slack (Socket Mode)");
                failures = 0;

                while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
                {
                    var message = await ReceiveAsync(socket, cancellationToken);
                    if (message is null)
                    {
                        break;
                    }

                    var envelope = JsonNode.Parse(message) as JsonObject;
                    var type = envelope?["type"]?.GetValue<string>();
                    if (envelope?["envelope_id"]?.GetValue<string>() is { } envelopeId)
                    {
                        // Acknowledge first: Slack expects it within 3 seconds and redelivers otherwise.
                        await SendAsync(socket, new JsonObject { ["envelope_id"] = envelopeId }, cancellationToken);
                    }

                    if (type == "disconnect")
                    {
                        log.LogDebug("Slack asked to reconnect: {Reason}", envelope?["reason"]?.GetValue<string>());
                        break;
                    }

                    if (type != "events_api" || envelope?["payload"] is not JsonObject payload)
                    {
                        continue;
                    }

                    // Redeliveries carry the same event id.
                    if (payload["event_id"]?.GetValue<string>() is { } eventId)
                    {
                        if (!seen.Add(eventId))
                        {
                            continue;
                        }

                        recent.Enqueue(eventId);
                        if (recent.Count > RecentEvents)
                        {
                            seen.Remove(recent.Dequeue());
                        }
                    }

                    if (payload["event"] is JsonObject e && ToItem(e, payload, channels, botUserId, botId) is { } item)
                    {
                        await FireAsync(context, item, cancellationToken);
                    }
                }

                if (socket.State == WebSocketState.Open)
                {
                    using var closing = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    try
                    {
                        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, closing.Token);
                    }
                    catch (Exception)
                    {
                        // Going away anyway.
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (SlackApiException e) when (e.Error is "invalid_auth" or "not_allowed_token_type" or "account_inactive" or "token_revoked")
            {
                // Reconnecting won't help; the host restarts the trigger with a growing delay.
                throw new InvalidOperationException($"Slack refused the app-level token: {e.Error}. Check the Slack app credential.", e);
            }
            catch (Exception e) when (e is WebSocketException or HttpRequestException or SlackApiException or JsonException)
            {
                failures++;
                var wait = TimeSpan.FromSeconds(Math.Min(60, Math.Pow(2, failures)));
                log.LogWarning("Slack connection lost ({Message}); reconnecting in {Seconds} s", e.Message, wait.TotalSeconds);
                await Task.Delay(wait, cancellationToken);
            }
        }
    }

    private async Task<string> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var result = await new SlackApi(http, App.AppToken!).CallAsync("apps.connections.open", new JsonObject(), cancellationToken);
        return result["url"]?.GetValue<string>() ?? throw new SlackApiException("apps.connections.open", "no_url");
    }

    // A message event becomes one item, or null when the trigger's settings skip it.
    private JsonObject? ToItem(JsonObject e, JsonObject payload, HashSet<string>? channels, string? botUserId, string? botId)
    {
        var eventType = e["type"]?.GetValue<string>();
        var subtype = e["subtype"]?.GetValue<string>();
        var wanted = TriggerOn == SlackTriggerOn.Mentions ? "app_mention" : "message";
        if (eventType != wanted)
        {
            return null;
        }

        // Edits, deletions, joins and the like aren't new messages.
        if (subtype is not (null or "file_share" or "thread_broadcast" or "bot_message"))
        {
            return null;
        }

        var user = e["user"]?.GetValue<string>();
        var fromBot = subtype == "bot_message" || e["bot_id"] is not null;
        if ((user is not null && user == botUserId) || (botId is not null && e["bot_id"]?.GetValue<string>() == botId)
            || (fromBot && IgnoreBots))
        {
            return null;
        }

        var channel = e["channel"]?.GetValue<string>();
        if (channel is null || (channels is not null && !channels.Contains(channel)))
        {
            return null;
        }

        var ts = e["ts"]?.GetValue<string>();
        var threadTs = e["thread_ts"]?.GetValue<string>();
        var isReply = threadTs is not null && threadTs != ts;
        if (isReply && !IncludeThreadReplies)
        {
            return null;
        }

        return new JsonObject
        {
            ["text"] = e["text"]?.DeepClone(),
            ["user"] = user,
            ["channel"] = channel,
            ["ts"] = ts,
            // The thread to reply in: the message's own thread, or the message itself.
            ["threadTs"] = threadTs ?? ts,
            ["isThreadReply"] = isReply,
            ["fromBot"] = fromBot,
            ["team"] = (e["team"] ?? payload["team_id"])?.DeepClone(),
            ["eventType"] = eventType,
            ["eventId"] = payload["event_id"]?.DeepClone(),
            ["files"] = e["files"]?.DeepClone(),
            ["event"] = e.DeepClone(),
        };
    }

    private static async Task FireAsync(ITriggerContext context, JsonObject item, CancellationToken cancellationToken)
    {
        try
        {
            var run = await context.FireAsync([new Item(item)], cancellationToken);
            context.Logger.LogInformation("Message {Ts} in {Channel} started run {RunId}", item["ts"], item["channel"], run.RunId);
        }
        catch (TriggerFireException e)
        {
            context.Logger.LogWarning("Message {Ts} in {Channel} didn't start a run: {Message}", item["ts"], item["channel"], e.Message);
        }
    }

    // Channel names (#general) become IDs through conversations.list; IDs pass through. Null means every channel.
    private async Task<HashSet<string>?> ResolveChannelsAsync(SlackApi api, ILogger log, CancellationToken cancellationToken)
    {
        var entries = (Channels ?? "")
            .Split([',', '\n', '\r', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        if (entries.Count == 0)
        {
            return null;
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var names = new List<string>();
        foreach (var entry in entries)
        {
            if (entry.StartsWith('#') || !LooksLikeId(entry))
            {
                names.Add(entry.TrimStart('#').ToLowerInvariant());
            }
            else
            {
                ids.Add(entry);
            }
        }

        if (names.Count > 0)
        {
            var byName = new Dictionary<string, string>(StringComparer.Ordinal);
            string? cursor = null;
            do
            {
                var page = await api.CallAsync("conversations.list", new JsonObject
                {
                    ["types"] = "public_channel,private_channel",
                    ["exclude_archived"] = true,
                    ["limit"] = 1000,
                    ["cursor"] = cursor,
                }, cancellationToken);
                foreach (var c in page["channels"]?.AsArray() ?? [])
                {
                    if (c?["name"]?.GetValue<string>() is { } name && c["id"]?.GetValue<string>() is { } id)
                    {
                        byName[name] = id;
                    }
                }

                cursor = page["response_metadata"]?["next_cursor"]?.GetValue<string>();
            }
            while (!string.IsNullOrEmpty(cursor));

            foreach (var name in names)
            {
                if (byName.TryGetValue(name, out var id))
                {
                    ids.Add(id);
                }
                else
                {
                    log.LogWarning("No channel named #{Name} is visible to the app; invite it, or use the channel ID", name);
                }
            }
        }

        log.LogInformation("Listening in {Count} channel(s): {Ids}", ids.Count, string.Join(", ", ids));
        return ids;
    }

    private static bool LooksLikeId(string value) =>
        value.Length >= 9 && value[0] is 'C' or 'G' or 'D' && value.All(ch => char.IsAsciiLetterUpper(ch) || char.IsAsciiDigit(ch));

    private static async Task<string?> ReceiveAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[16 * 1024];
        using var message = new MemoryStream();
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return null;
            }

            message.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
            {
                return Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
            }
        }
    }

    private static Task SendAsync(ClientWebSocket socket, JsonNode message, CancellationToken cancellationToken) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(message.ToJsonString()), WebSocketMessageType.Text, true, cancellationToken);
}

/// <summary>What Slack returned for a posted message.</summary>
public sealed record SlackPostedMessage(string Channel, string Ts, string? ThreadTs, string Text, string Permalink);

[Node("slack.send", "Slack Send Message", Category = "Chat/Slack", Icon = "send",
      Description = "Posts a message to a Slack channel, or as a reply in a thread.")]
public sealed partial class SlackSendMessageNode(HttpClient http) : NodeBase
{
    [Input("Channel", Required = true, Description = "Channel ID, e.g. {{ $('Slack Message').item.json.channel }}.")]
    public partial string Channel { get; set; }

    [Input("Text", Required = true, Description = "The message. Slack mrkdwn: *bold*, _italic_, `code`, <https://url|link>."), Editor(EditorKind.Multiline)]
    public partial string Text { get; set; }

    [Input("Thread", Description = "Reply in this thread: the ts of its first message, e.g. {{ $('Slack Message').item.json.threadTs }}. Empty posts to the channel.")]
    public partial string? ThreadTs { get; set; }

    [Input("Blocks", Description = "Optional Block Kit blocks; Text is then the notification fallback.")]
    public partial JsonArray? Blocks { get; set; }

    [Parameter("Also send to channel", Description = "Show a thread reply in the channel as well.")]
    public bool ReplyBroadcast { get; set; }

    [Parameter("Unfurl links")]
    public bool UnfurlLinks { get; set; } = true;

    [Credential("slack.app", Required = true)]
    public SlackApp App { get; set; } = null!;

    [Output("Message")]
    public partial SlackPostedMessage Message { get; set; }

    public override async ValueTask ExecuteAsync(INodeContext context, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["channel"] = Channel.Trim(),
            ["text"] = Text,
            ["unfurl_links"] = UnfurlLinks,
        };
        if (!string.IsNullOrWhiteSpace(ThreadTs))
        {
            body["thread_ts"] = ThreadTs.Trim();
            body["reply_broadcast"] = ReplyBroadcast;
        }

        if (Blocks is { Count: > 0 })
        {
            body["blocks"] = Blocks.DeepClone();
        }

        JsonObject result;
        try
        {
            result = await new SlackApi(http, App.BotToken!).CallAsync("chat.postMessage", body, cancellationToken);
        }
        catch (SlackApiException e)
        {
            throw new NodeExecutionException(e.Error switch
            {
                "not_in_channel" => "The app isn't in that channel. Invite it with /invite @your-app.",
                "channel_not_found" => $"Slack has no channel '{Channel}' that the app can see.",
                "missing_scope" => "The bot token is missing the chat:write scope.",
                _ => e.Message,
            }, e)
            { Retryable = e.Error is "ratelimited" or "internal_error" or "fatal_error" or "service_unavailable" };
        }
        catch (HttpRequestException e)
        {
            throw new NodeExecutionException($"Couldn't reach Slack: {e.Message}", e) { Retryable = true };
        }

        var ts = result["ts"]?.GetValue<string>() ?? "";
        var channel = result["channel"]?.GetValue<string>() ?? Channel;
        context.Logger.LogInformation("Posted {Ts} in {Channel}{Thread}", ts, channel,
            string.IsNullOrWhiteSpace(ThreadTs) ? "" : $" (thread {ThreadTs})");
        Message = new SlackPostedMessage(channel, ts, string.IsNullOrWhiteSpace(ThreadTs) ? null : ThreadTs.Trim(), Text,
            $"https://slack.com/archives/{channel}/p{ts.Replace(".", "")}");
    }
}

/// <summary>Slack Web API call that failed with ok: false.</summary>
public sealed class SlackApiException(string method, string error) : Exception($"Slack {method} failed: {error}")
{
    public string Error { get; } = error;
}

internal sealed class SlackApi(HttpClient http, string token)
{
    public async Task<JsonObject> CallAsync(string method, JsonObject body, CancellationToken cancellationToken)
    {
        foreach (var key in body.Where(p => p.Value is null).Select(p => p.Key).ToList())
        {
            body.Remove(key);
        }

        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"https://slack.com/api/{method}")
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
            using var response = await http.SendAsync(request, cancellationToken);
            if ((int)response.StatusCode == 429 && attempt < 3)
            {
                // Rate limited: wait as long as Slack asks.
                var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(1);
                await Task.Delay(wait, cancellationToken);
                continue;
            }

            response.EnsureSuccessStatusCode();
            var result = JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellationToken)) as JsonObject
                ?? throw new SlackApiException(method, "invalid_response");
            return result["ok"]?.GetValue<bool>() == true
                ? result
                : throw new SlackApiException(method, result["error"]?.GetValue<string>() ?? "unknown_error");
        }
    }
}
