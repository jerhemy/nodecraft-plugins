# Slack

Starts a workflow for each message posted in a Slack channel, and posts replies back, in the thread or the channel, as the app or as you. It connects with Slack's Socket Mode, so Nodecraft needs no public URL, open port or tunnel.

**Nodes:** Slack Message (`slack.message`, a trigger), Slack Send Message (`slack.send`) and Slack Post as Me (`slack.post-as-me`), under *Chat → Slack*. **Needs:** nothing, so it loads without approval.

## Setting up the Slack app

At [api.slack.com/apps](https://api.slack.com/apps), choose *Create New App → From scratch*, then:

1. **Socket Mode:** turn it on and create an app-level token with the `connections:write` scope (`xapp-…`).
2. **OAuth & Permissions → Bot Token Scopes:** `chat:write`, `files:write` (to attach files), `channels:history`, `groups:history`, `app_mentions:read`. Add `channels:read` and `groups:read` to use channel names instead of IDs. Install the app to the workspace and copy the bot token (`xoxb-…`).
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

Posts `chat.postMessage` with the bot token, or uploads files, and returns `{ channel, ts, threadTs, text, permalink, files }`. `ts` is empty when the message went out with files.

- **Channel, Text, Thread** are inputs. To reply to the message that started the run, set *Channel* to `{{ $('Slack Message').item.json.channel }}` and *Thread* to `{{ $('Slack Message').item.json.threadTs }}`. Leave *Thread* empty to post in the channel.
- **Files:** attaches files from the machine Nodecraft runs on (in Docker, the container: Download Video saves to `/data/downloads`). Takes a path, a list of paths, objects with a `path`, or a result that holds `files`. So you can wire Download Video's *Result* straight into *Files* (or use `{{ $json.files }}`) to attach everything it downloaded. *Text* then goes with the files as their comment, in the thread when *Thread* is set. Needs the `files:write` scope. Large files can take a while; *Upload timeout* (30 minutes by default) caps it. Slack allows files up to 1 GB.
- **Blocks:** optional Block Kit blocks; *Text* is then the notification text. With files, the blocks message is posted first and the files follow it.
- Also has *Also send to channel* (for thread replies without files) and *Unfurl links*.
- `not_in_channel` and missing scopes fail with a message that says what to fix. Rate limits are retried.

## Slack Post as Me

Posts with your own **user token** (`xoxp-…`), so the message shows your name and picture, as if you'd typed it. It takes the same inputs and returns the same result as *Slack Send Message* (text, thread, files, blocks), and needs no bot, Socket Mode or invites: it can post wherever you can.

**Setting it up.** In your Slack app (the same one, or a new one) open **OAuth & Permissions → User Token Scopes** and add:

| Scope | For |
|---|---|
| `chat:write` | posting messages (required) |
| `files:write` | attaching files |
| `channels:read`, `groups:read` | channel names (`#general`) instead of IDs |
| `im:write` | direct messages to a person by user ID |

Click *Install* (or *Reinstall*) *to Workspace*, approve it as yourself, and copy the **User OAuth Token** (`xoxp-…`). In Nodecraft, add a *Slack user token* credential with it. Some workspaces need an admin to approve apps with user scopes.

- **Channel:** a channel ID (`C0123ABCD`), a name (`#general`), or a person's user ID (`U0123ABCD`) to message them directly. You have to be a member of the channel.
- A bot token (`xoxb-…`) in this credential is refused with a message that says so; use *Slack Send Message* to post as the app.
- **Careful with the trigger:** messages you post this way are *your* messages, not the app's, so the *Slack Message* trigger doesn't skip them. A workflow that replies as you in a channel it listens to (with *Include thread replies* on, or replying outside the thread) would start itself again. Reply in the thread with *Include thread replies* off, or listen and post in different channels.
- Treat the token like a password: it can do anything its scopes allow, as you.

## Example: answer questions with an LLM

*Slack Message* (Trigger on: Mentions) → *LLM Chat* (Prompt: `{{ $json.text }}`) → *Slack Send Message* (Channel and Thread as above, Text: `{{ $json.text }}`).
