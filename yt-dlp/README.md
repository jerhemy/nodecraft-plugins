# yt-dlp

Downloads video and audio from YouTube and the other sites [yt-dlp](https://github.com/yt-dlp/yt-dlp) supports, and reads their details.

**Nodes:** Download Video (`ytdlp.download`) and Video Info (`ytdlp.info`), under *Media*. **Needs:** three programs, which you approve on the Plugins page before they're downloaded: yt-dlp itself (Python is built in), ffmpeg (for merging HD video with its audio, converting audio and embedding metadata) and Deno (for full YouTube support). Nodecraft downloads the copies for its platform into the plugin's own folder, checks each against the SHA-256 pinned in `yt-dlp.cs`, and deletes them with the plugin: about 160 MB on Windows and 240 MB on Linux.

- **Download Video** saves a video, its audio or a playlist to the *Download folder* (by default `~/Downloads`, or `/data/downloads` in Docker). It returns `{ url, folder, files: [{ id, title, path, fileName, extension, bytes, durationSeconds, uploader, url, uploadDate }], durationMs }`.
  - **Quality:** best, MP4, up to 1080p/720p/480p, MP3, M4A, audio in the site's own format, or your own `-f` format selector.
  - **File name:** a yt-dlp output template, by default `%(title)s [%(id)s].%(ext)s`.
  - **Playlists:** *Whole playlist* downloads them, optionally only some *Playlist items*. *Skip already downloaded* keeps an archive file in the folder, so a scheduled run only fetches new videos.
  - Also has *Subtitles*, *Embed metadata*, *Embed thumbnail*, *Safe file names*, *Rate limit*, *Proxy*, *Extra arguments* (one yt-dlp option per line) and *Timeout*. Progress is logged at 25, 50 and 75 percent.
- **Video Info** returns a video's or playlist's details without downloading it: title, uploader, duration, upload date, view count and so on. The large format, thumbnail and subtitle lists are left out unless you turn on *Include formats*.
- **Sign-in:** for members-only, age-restricted or private videos, add a *yt-dlp cookies* credential with a signed-in browser's cookies in `cookies.txt` format (a JSON export from Cookie-Editor or EditThisCookie works too).
- **Updating:** YouTube changes often, and an old yt-dlp stops working. To update, change the yt-dlp lines' version, URLs and hashes (from the release's `SHA2-256SUMS`) and approve again. *yt-dlp path* and *ffmpeg path* use copies of your own instead.

Platforms: Windows (x64, Arm64), Linux (x64, Arm64; glibc and musl for yt-dlp) and macOS. ffmpeg has no pinned macOS build: there, set *ffmpeg path* or install ffmpeg on the PATH.
