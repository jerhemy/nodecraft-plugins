// Nodecraft plugin: Slack. Starts a workflow for each message in a Slack channel, and posts replies.
// It needs no NuGet packages beyond the SDK, so it loads without approval.
//
// The trigger uses Slack's Socket Mode: Nodecraft opens a WebSocket to Slack, so it needs no public URL and no open port.
// Slack app setup (api.slack.com/apps → Create New App → From scratch):
//   1. Socket Mode: turn it on, and create an app-level token with the connections:write scope (xapp-…).
//   2. OAuth & Permissions → Bot Token Scopes: chat:write, files:write (to attach files), channels:history, groups:history, app_mentions:read,
//      and channels:read + groups:read to use channel names instead of IDs. Install the app, copy the bot token (xoxb-…).
//   3. Event Subscriptions: turn them on and subscribe to the bot events message.channels, message.groups, app_mention.
//   4. Invite the app to the channel: /invite @your-app.
// To post as yourself (Slack Post as Me), add User Token Scopes instead: chat:write, files:write, channels:read, groups:read, im:write;
// reinstall, and copy the User OAuth Token (xoxp-…) into a Slack user token credential. That needs no bot, Socket Mode or invites.
#:package Nodecraft.Abstractions@0.1.0
#:property Title=Slack
#:property Version=0.3.0
#:property Description=Starts workflows from Slack messages (Socket Mode) and posts replies, with files, as the app or as you.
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

                    if (type == "hello")
                    {
                        // Slack spreads events over all of an app's open connections, so others would take some (or all) of them.
                        var connections = envelope?["num_connections"]?.GetValue<int>() ?? 1;
                        log.LogInformation("Slack connection ready ({Count} open for this app{Note})", connections,
                            connections > 1 ? "; events go to any of them, so another Nodecraft or program using this app token may be receiving them" : "");
                    }
                    else if (type != "disconnect")
                    {
                        log.LogInformation("Received {Type} from Slack{Event}", type,
                            envelope?["payload"]?["event"]?["type"]?.GetValue<string>() is { } t ? $": {t} event" : "");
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

                    if (payload["event"] is JsonObject e)
                    {
                        var item = ToItem(e, payload, channels, botUserId, botId, out var skipped);
                        if (item is not null)
                        {
                            await FireAsync(context, item, cancellationToken);
                        }
                        else
                        {
                            log.LogInformation("Skipped {Type} in {Channel}: {Reason}", e["type"]?.GetValue<string>(),
                                e["channel"]?.GetValue<string>() ?? "?", skipped);
                        }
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
    private JsonObject? ToItem(JsonObject e, JsonObject payload, HashSet<string>? channels, string? botUserId, string? botId, out string skipped)
    {
        skipped = "";
        var eventType = e["type"]?.GetValue<string>();
        var subtype = e["subtype"]?.GetValue<string>();
        var wanted = TriggerOn == SlackTriggerOn.Mentions ? "app_mention" : "message";
        if (eventType != wanted)
        {
            skipped = TriggerOn == SlackTriggerOn.Mentions
                ? "Trigger on is 'Mentions', and this isn't an @mention of the app (that arrives as a separate app_mention event)"
                : "Trigger on is 'Messages', so app_mention events are skipped (the same message also arrives as a message event)";
            return null;
        }

        // Edits, deletions, joins and the like aren't new messages.
        if (subtype is not (null or "file_share" or "thread_broadcast" or "bot_message"))
        {
            skipped = $"it's a '{subtype}' event, not a new message";
            return null;
        }

        var user = e["user"]?.GetValue<string>();
        var fromBot = subtype == "bot_message" || e["bot_id"] is not null;
        if ((user is not null && user == botUserId) || (botId is not null && e["bot_id"]?.GetValue<string>() == botId)
            || (fromBot && IgnoreBots))
        {
            skipped = fromBot && IgnoreBots ? "it's from a bot ('Ignore bots' is on)" : "it's from this app itself";
            return null;
        }

        var channel = e["channel"]?.GetValue<string>();
        if (channel is null || (channels is not null && !channels.Contains(channel)))
        {
            skipped = "the channel isn't in 'Channels'";
            return null;
        }

        var ts = e["ts"]?.GetValue<string>();
        var threadTs = e["thread_ts"]?.GetValue<string>();
        var isReply = threadTs is not null && threadTs != ts;
        if (isReply && !IncludeThreadReplies)
        {
            skipped = "it's a thread reply ('Include thread replies' is off)";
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

/// <summary>A file uploaded with a message.</summary>
public sealed record SlackUploadedFile(string Id, string Name, long Bytes, string? Permalink);

/// <summary>What Slack returned for a posted message. Ts is empty when the message only went out with uploaded files.</summary>
public sealed record SlackPostedMessage(string Channel, string Ts, string? ThreadTs, string Text, string Permalink, IReadOnlyList<SlackUploadedFile> Files);

[Node("slack.send", "Slack Send Message", Category = "Chat/Slack", Icon = "send",
      Description = "Posts a message to a Slack channel, or as a reply in a thread, optionally with files attached.")]
public sealed partial class SlackSendMessageNode(HttpClient http) : NodeBase
{
    [Input("Channel", Required = true, Description = "Channel ID, e.g. {{ $('Slack Message').item.json.channel }}.")]
    public partial string Channel { get; set; }

    [Input("Text", Description = "The message. Slack mrkdwn: *bold*, _italic_, `code`, <https://url|link>. Required unless files are attached."),
     Editor(EditorKind.Multiline)]
    public partial string? Text { get; set; }

    [Input("Thread", Description = "Reply in this thread: the ts of its first message, e.g. {{ $('Slack Message').item.json.threadTs }}. Empty posts to the channel.")]
    public partial string? ThreadTs { get; set; }

    [Input("Files", Description = "Files to attach, from this computer (or the container): a path, a list of paths, objects with a path, or a result holding files: wire Download Video's Result straight in. Needs the files:write scope.")]
    public partial JsonNode? Files { get; set; }

    [Input("Blocks", Description = "Optional Block Kit blocks; Text is then the notification fallback. Not sent with files.")]
    public partial JsonArray? Blocks { get; set; }

    [Parameter("Also send to channel", Description = "Show a thread reply in the channel as well. Not available with files.")]
    public bool ReplyBroadcast { get; set; }

    [Parameter("Unfurl links")]
    public bool UnfurlLinks { get; set; } = true;

    [Parameter("Upload timeout (minutes)", Description = "How long uploading all the files may take.")]
    public int UploadTimeoutMinutes { get; set; } = 30;

    [Credential("slack.app", Required = true)]
    public SlackApp App { get; set; } = null!;

    [Output("Message")]
    public partial SlackPostedMessage Message { get; set; }

    public override async ValueTask ExecuteAsync(INodeContext context, CancellationToken cancellationToken) =>
        Message = await new SlackSender(http, App.BotToken!, SlackTokenKind.Bot).SendAsync(
            new SlackSendRequest(Channel, Text, ThreadTs, Files, Blocks, ReplyBroadcast, UnfurlLinks, UploadTimeoutMinutes),
            context, cancellationToken);
}

[CredentialType("slack.user", "Slack user token",
    Description = "A Slack user token (xoxp-…). Messages sent with it are posted as you, not as an app.")]
public sealed class SlackUser
{
    [CredentialField("User token", Secret = true, Required = true,
        Description = "xoxp-… from OAuth & Permissions → User OAuth Token. Needs the user scope chat:write; files:write to attach files; "
            + "channels:read and groups:read to use channel names; im:write to message people by user ID.")]
    public string? UserToken { get; init; }
}

[Node("slack.post-as-me", "Slack Post as Me", Category = "Chat/Slack", Icon = "send",
      Description = "Posts a message as you, with your own Slack user token: in a channel, a thread or a direct message, optionally with files.")]
public sealed partial class SlackPostAsMeNode(HttpClient http) : NodeBase
{
    [Input("Channel", Required = true,
        Description = "A channel ID (C0123…), a channel name (#general), or a person's user ID (U0123…) to send them a direct message.")]
    public partial string Channel { get; set; }

    [Input("Text", Description = "The message. Slack mrkdwn: *bold*, _italic_, `code`, <https://url|link>. Required unless files are attached."),
     Editor(EditorKind.Multiline)]
    public partial string? Text { get; set; }

    [Input("Thread", Description = "Reply in this thread: the ts of its first message. Empty posts to the channel.")]
    public partial string? ThreadTs { get; set; }

    [Input("Files", Description = "Files to attach, from this computer (or the container): a path, a list of paths, objects with a path, or a result holding files. Needs the files:write user scope.")]
    public partial JsonNode? Files { get; set; }

    [Input("Blocks", Description = "Optional Block Kit blocks; Text is then the notification fallback. Not sent with files.")]
    public partial JsonArray? Blocks { get; set; }

    [Parameter("Also send to channel", Description = "Show a thread reply in the channel as well. Not available with files.")]
    public bool ReplyBroadcast { get; set; }

    [Parameter("Unfurl links")]
    public bool UnfurlLinks { get; set; } = true;

    [Parameter("Upload timeout (minutes)", Description = "How long uploading all the files may take.")]
    public int UploadTimeoutMinutes { get; set; } = 30;

    [Credential("slack.user", Required = true)]
    public SlackUser User { get; set; } = null!;

    [Output("Message")]
    public partial SlackPostedMessage Message { get; set; }

    public override async ValueTask ExecuteAsync(INodeContext context, CancellationToken cancellationToken)
    {
        var token = User.UserToken?.Trim() ?? "";
        if (!token.StartsWith("xoxp-", StringComparison.Ordinal))
        {
            throw new NodeExecutionException(token.StartsWith("xoxb-", StringComparison.Ordinal)
                ? "The Slack user token credential holds a bot token (xoxb-…). Use the User OAuth Token (xoxp-…) from OAuth & Permissions, or use Slack Send Message to post as the app."
                : "The Slack user token credential needs a user token that starts with xoxp-.");
        }

        Message = await new SlackSender(http, token, SlackTokenKind.User).SendAsync(
            new SlackSendRequest(Channel, Text, ThreadTs, Files, Blocks, ReplyBroadcast, UnfurlLinks, UploadTimeoutMinutes),
            context, cancellationToken);
    }
}

internal enum SlackTokenKind
{
    Bot,
    User,
}

internal sealed record SlackSendRequest(string Channel, string? Text, string? ThreadTs, JsonNode? Files, JsonArray? Blocks,
    bool ReplyBroadcast, bool UnfurlLinks, int UploadTimeoutMinutes);

/// <summary>Posts messages and files with a bot token (as the app) or a user token (as the person who owns it).</summary>
internal sealed class SlackSender(HttpClient http, string token, SlackTokenKind kind)
{
    // Uploads can be large and slow; the shared client times out after 100 s, so they get their own.
    private static readonly HttpClient UploadClient = new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    private readonly SlackApi api = new(http, token);

    public async Task<SlackPostedMessage> SendAsync(SlackSendRequest r, INodeContext context, CancellationToken cancellationToken)
    {
        var thread = string.IsNullOrWhiteSpace(r.ThreadTs) ? null : r.ThreadTs.Trim();
        var paths = FilePaths(r.Files);
        if (paths.Count == 0 && string.IsNullOrWhiteSpace(r.Text))
        {
            throw new NodeExecutionException("Set Text, or attach files.") { Port = "text" };
        }

        var scope = paths.Count > 0 ? "files:write" : "chat:write";
        try
        {
            var channel = await ResolveChannelAsync(r.Channel.Trim(), cancellationToken);
            if (paths.Count == 0 || r.Blocks is { Count: > 0 })
            {
                // A normal message; with blocks and files, the files follow it in the same thread.
                var posted = await PostAsync(r, channel, thread, context, cancellationToken);
                if (paths.Count == 0)
                {
                    return posted;
                }

                var files = await UploadAsync(r, paths, channel, thread, comment: null, context, cancellationToken);
                return posted with { Files = files };
            }

            var uploaded = await UploadAsync(r, paths, channel, thread, r.Text, context, cancellationToken);
            return new SlackPostedMessage(channel, "", thread, r.Text ?? "", uploaded[0].Permalink ?? "", uploaded);
        }
        catch (SlackApiException e)
        {
            throw new NodeExecutionException(Explain(e, r, scope), e)
            {
                Retryable = e.Error is "ratelimited" or "internal_error" or "fatal_error" or "service_unavailable",
            };
        }
        catch (HttpRequestException e)
        {
            throw new NodeExecutionException($"Couldn't reach Slack: {e.Message}", e) { Retryable = true };
        }
    }

    private string Explain(SlackApiException e, SlackSendRequest r, string scope)
    {
        var user = kind == SlackTokenKind.User;
        return e.Error switch
        {
            "not_in_channel" => user
                ? "You aren't a member of that channel. Join it in Slack first."
                : "The app isn't in that channel. Invite it with /invite @your-app.",
            "channel_not_found" => user
                ? $"Slack has no channel '{r.Channel}' that you can see. Use the channel's ID, or check that you're in it."
                : $"Slack has no channel '{r.Channel}' that the app can see. Use the channel's ID.",
            "user_not_found" => $"Slack has no person with the ID '{r.Channel}'.",
            "missing_scope" => user
                ? $"The user token is missing the {e.Needed ?? scope} scope"
                    + (e.Provided is null ? "" : $" (it has: {e.Provided})")
                    + ". Add it under OAuth & Permissions → User Token Scopes, click Reinstall to Workspace, and update the Slack user token credential with the new xoxp- token."
                : $"The bot token is missing the {e.Needed ?? scope} scope"
                    + (e.Provided is null ? "" : $" (it has: {e.Provided})")
                    + ". Add it under OAuth & Permissions → Bot Token Scopes, click Reinstall to Workspace, and if the bot token changed, update the Slack app credential.",
            "not_allowed_token_type" => user
                ? "Slack doesn't accept this token here. The credential needs the User OAuth Token (xoxp-…)."
                : "Slack doesn't accept this token here. The Slack app credential needs the Bot User OAuth Token (xoxb-…).",
            "invalid_auth" or "token_revoked" or "token_expired" or "account_inactive" => user
                ? $"Slack refused the user token ({e.Error}). Reinstall the app to get a new xoxp- token and update the credential."
                : $"Slack refused the bot token ({e.Error}). Check the Slack app credential.",
            "invalid_thread_ts" or "thread_not_found" => $"'{r.ThreadTs}' isn't a message ts in that channel.",
            "restricted_action" or "is_archived" => $"Slack won't let you post there ({e.Error}).",
            _ => e.Message,
        };
    }

    // Bot tokens pass the channel through as before. User tokens also take #names (conversations.list)
    // and user IDs (conversations.open, which gives the direct message channel with that person).
    private async Task<string> ResolveChannelAsync(string channel, CancellationToken cancellationToken)
    {
        if (kind != SlackTokenKind.User || LooksLikeId(channel, 'C', 'G', 'D'))
        {
            return channel;
        }

        if (LooksLikeId(channel.TrimStart('@'), 'U', 'W'))
        {
            var opened = await api.CallAsync("conversations.open", new JsonObject { ["users"] = channel.TrimStart('@') }, cancellationToken);
            return opened["channel"]?["id"]?.GetValue<string>() ?? throw new SlackApiException("conversations.open", "channel_not_found");
        }

        var name = channel.TrimStart('#').ToLowerInvariant();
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
                if (c?["name"]?.GetValue<string>() == name && c["id"]?.GetValue<string>() is { } id)
                {
                    return id;
                }
            }

            cursor = page["response_metadata"]?["next_cursor"]?.GetValue<string>();
        }
        while (!string.IsNullOrEmpty(cursor));

        throw new SlackApiException("conversations.list", "channel_not_found");
    }

    private static bool LooksLikeId(string value, params char[] prefixes) =>
        value.Length >= 9 && prefixes.Contains(value[0]) && value.All(ch => char.IsAsciiLetterUpper(ch) || char.IsAsciiDigit(ch));

    private async Task<SlackPostedMessage> PostAsync(SlackSendRequest r, string channel, string? thread, INodeContext context, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["channel"] = channel,
            ["text"] = r.Text ?? "",
            ["unfurl_links"] = r.UnfurlLinks,
        };
        if (thread is not null)
        {
            body["thread_ts"] = thread;
            body["reply_broadcast"] = r.ReplyBroadcast;
        }

        if (r.Blocks is { Count: > 0 })
        {
            body["blocks"] = r.Blocks.DeepClone();
        }

        var result = await api.CallAsync("chat.postMessage", body, cancellationToken);
        var ts = result["ts"]?.GetValue<string>() ?? "";
        var posted = result["channel"]?.GetValue<string>() ?? channel;
        context.Logger.LogInformation("Posted {Ts} in {Channel}{Thread}{As}", ts, posted, thread is null ? "" : $" (thread {thread})",
            kind == SlackTokenKind.User ? " as you" : "");
        return new SlackPostedMessage(posted, ts, thread, r.Text ?? "", $"https://slack.com/archives/{posted}/p{ts.Replace(".", "")}", []);
    }

    // Slack's upload flow: ask for an upload URL per file, send the bytes there, then share them all in one message.
    private async Task<IReadOnlyList<SlackUploadedFile>> UploadAsync(SlackSendRequest r, IReadOnlyList<string> paths, string channel, string? thread,
        string? comment, INodeContext context, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(Math.Clamp(r.UploadTimeoutMinutes, 1, 24 * 60)));
        var uploaded = new List<(string Id, string Name, long Bytes)>();
        try
        {
            foreach (var path in paths)
            {
                var file = new FileInfo(path);
                if (!file.Exists)
                {
                    throw new NodeExecutionException($"File not found: {path}") { Port = "files" };
                }

                var target = await api.FormAsync("files.getUploadURLExternal", new Dictionary<string, string>
                {
                    ["filename"] = file.Name,
                    ["length"] = file.Length.ToString(System.Globalization.CultureInfo.InvariantCulture),
                }, timeout.Token);
                var url = target["upload_url"]?.GetValue<string>() ?? throw new SlackApiException("files.getUploadURLExternal", "no_upload_url");
                var id = target["file_id"]?.GetValue<string>() ?? throw new SlackApiException("files.getUploadURLExternal", "no_file_id");

                context.Logger.LogInformation("Uploading {Name} ({Size:0.0} MB)", file.Name, file.Length / 1048576.0);
                await using (var stream = file.OpenRead())
                {
                    using var content = new StreamContent(stream);
                    content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    using var response = await UploadClient.PostAsync(url, content, timeout.Token);
                    if (!response.IsSuccessStatusCode)
                    {
                        throw new NodeExecutionException($"Slack refused the upload of {file.Name}: HTTP {(int)response.StatusCode}")
                        {
                            Retryable = (int)response.StatusCode >= 500,
                        };
                    }
                }

                uploaded.Add((id, file.Name, file.Length));
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new NodeExecutionException($"Uploading didn't finish within {r.UploadTimeoutMinutes} minutes.") { Retryable = true };
        }

        var form = new Dictionary<string, string>
        {
            ["files"] = new JsonArray(uploaded.Select(f => (JsonNode?)new JsonObject { ["id"] = f.Id, ["title"] = f.Name }).ToArray()).ToJsonString(),
            ["channel_id"] = channel,
        };
        if (!string.IsNullOrWhiteSpace(comment))
        {
            form["initial_comment"] = comment;
        }

        if (thread is not null)
        {
            form["thread_ts"] = thread;
        }

        var completed = await api.FormAsync("files.completeUploadExternal", form, cancellationToken);
        var permalinks = (completed["files"]?.AsArray() ?? [])
            .Where(f => f?["id"] is not null)
            .ToDictionary(f => f!["id"]!.GetValue<string>(), f => f!["permalink"]?.GetValue<string>());
        context.Logger.LogInformation("Shared {Count} file(s) in {Channel}{Thread}", uploaded.Count, channel, thread is null ? "" : $" (thread {thread})");
        return uploaded.Select(f => new SlackUploadedFile(f.Id, f.Name, f.Bytes, permalinks.GetValueOrDefault(f.Id))).ToList();
    }

    // "a.mp4", ["a.mp4", "b.mp4"], { path }, [{ path }, …], or { files: [...] } (Download Video's whole result).
    private static List<string> FilePaths(JsonNode? files)
    {
        var paths = new List<string>();
        void Add(JsonNode? node)
        {
            switch (node)
            {
                case JsonArray array:
                    foreach (var element in array)
                    {
                        Add(element);
                    }

                    break;
                case JsonObject obj:
                    // A file ({ path }), or a result that holds files ({ files: [...] }, e.g. Download Video's output).
                    Add(obj["path"] ?? obj["filePath"] ?? obj["fullPath"] ?? obj["files"]);
                    break;
                case JsonValue value when value.TryGetValue<string>(out var text) && !string.IsNullOrWhiteSpace(text):
                    paths.Add(text.Trim());
                    break;
            }
        }

        Add(files);
        return paths;
    }
}

/// <summary>Slack Web API call that failed with ok: false.</summary>
public sealed class SlackApiException(string method, string error, string? needed = null, string? provided = null)
    : Exception($"Slack {method} failed: {error}" + (needed is null ? "" : $" (needs {needed}; the token has {provided})"))
{
    public string Error { get; } = error;

    /// <summary>For missing_scope: the scope the call needs, and the ones the token has.</summary>
    public string? Needed { get; } = needed;

    public string? Provided { get; } = provided;
}

internal sealed class SlackApi(HttpClient http, string token)
{
    /// <summary>For methods that don't take JSON bodies (the file upload ones): form-encoded arguments.</summary>
    public async Task<JsonObject> FormAsync(string method, IReadOnlyDictionary<string, string> form, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"https://slack.com/api/{method}")
            {
                Content = new FormUrlEncodedContent(form),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
            using var response = await http.SendAsync(request, cancellationToken);
            if ((int)response.StatusCode == 429 && attempt < 3)
            {
                await Task.Delay(response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(1), cancellationToken);
                continue;
            }

            response.EnsureSuccessStatusCode();
            var result = JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellationToken)) as JsonObject
                ?? throw new SlackApiException(method, "invalid_response");
            return result["ok"]?.GetValue<bool>() == true
                ? result
                : throw new SlackApiException(method, result["error"]?.GetValue<string>() ?? "unknown_error",
                    result["needed"]?.GetValue<string>(), result["provided"]?.GetValue<string>());
        }
    }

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
                : throw new SlackApiException(method, result["error"]?.GetValue<string>() ?? "unknown_error",
                    result["needed"]?.GetValue<string>(), result["provided"]?.GetValue<string>());
        }
    }
}
