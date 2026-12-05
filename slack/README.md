# Slack

Starts a workflow for each message posted in a Slack channel, and posts replies back, in the thread or the channel. It connects with Slack's Socket Mode, so Nodecraft needs no public URL, open port or tunnel.

**Nodes:** Slack Message (`slack.message`, a trigger) and Slack Send Message (`slack.send`), under *Chat → Slack*. **Needs:** nothing, so it loads without approval.

## Setting up the Slack app

At [api.slack.com/apps](https://api.slack.com/apps), choose *Create New App → From scratch*, then:

1. **Socket Mode:** turn it on and create an app-level token with the `connections:write` scope (`xapp-…`).
2. **OAuth & Permissions → Bot Token Scopes:** `chat:write`, `channels:history`, `groups:history`, `app_mentions:read`. Add `channels:read` and `groups:read` to use channel names instead of IDs. Install the app to the workspace and copy the bot token (`xoxb-…`).
3. **Event Subscriptions:** turn them on and subscribe to the bot events `message.channels`, `message.groups` and `app_mention`.
4. **Invite the app** to each channel: `/invite @your-app`.

In Nodecraft, add a *Slack app* credential with both tokens.

## Slack Message (trigger)

While the workflow is **active**, Nodecraft keeps a connection to Slack open and starts one run per message. Switching the workflow off, editing the trigger or updating the plugin closes or reopens the connection. The connection reconnects by itself when Slack drops it.

- **Channels:** IDs (`C0123ABCD`) or names (`#support`), one per line or comma-separated. Empty listens in every channel the app is in.
- **Trigger on:** every *Message*, or only *Mentions* of the app.
- **Include thread replies:** off by default, so only new messages start runs, not replies inside threads.
- **Ignore bots:** on by default. The app's own messages are always ignored, so replying never triggers itself.
- **Test payload:** the item a manual run from the editor starts with.
- **Item:** `{ text, user, channel, ts, threadTs, isThreadReply, fromBot, team, eventType, eventId, files, event }`. `threadTs` is the thread to reply in: the message's own thread, or the message itself. `event` is Slack's raw event.

Slack expects every event to be acknowledged within 3 seconds; the trigger does that before the run starts, so a slow workflow is fine. Redelivered events are skipped.

## Slack Send Message

Posts `chat.postMessage` with the bot token and returns `{ channel, ts, threadTs, text, permalink }`.

- **Channel, Text, Thread** are inputs. To reply to the message that started the run, set *Channel* to `{{ $('Slack Message').item.json.channel }}` and *Thread* to `{{ $('Slack Message').item.json.threadTs }}`. Leave *Thread* empty to post in the channel.
- **Blocks:** optional Block Kit blocks; *Text* is then the notification text.
- Also has *Also send to channel* (for thread replies) and *Unfurl links*.
- `not_in_channel` and missing scopes fail with a message that says what to fix. Rate limits are retried.

## Example: answer questions with an LLM

*Slack Message* (Trigger on: Mentions) → *LLM Chat* (Prompt: `{{ $json.text }}`) → *Slack Send Message* (Channel and Thread as above, Text: `{{ $json.text }}`).
