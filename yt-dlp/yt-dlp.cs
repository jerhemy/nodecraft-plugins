// Nodecraft plugin: yt-dlp. The server builds this file itself (a .NET 10 file-based app) and loads it.
// The #:tool lines are the programs it runs: yt-dlp itself (Python is built in), ffmpeg for merging HD video
// with its audio and for audio conversion, and Deno, which yt-dlp needs for full YouTube support. Once you
// approve them on the Plugins page, the server downloads the ones for its platform into this plugin's own
// folder and checks each against its pinned SHA-256; deleting this file deletes them. To update yt-dlp,
// change its version, URLs and hashes (from the release's SHA2-256SUMS), then approve again.
#:package Nodecraft.Abstractions@0.1.0
#:tool yt-dlp@2026.11.23 win-x64 https://github.com/yt-dlp/yt-dlp/releases/download/2026.11.23/yt-dlp.exe sha256:622ed48023cac1daa52a3bf3a6ac38f03514de214b5f0fa069389fd0f6d17e5c
#:tool yt-dlp@2026.11.23 win-arm64 https://github.com/yt-dlp/yt-dlp/releases/download/2026.11.23/yt-dlp_arm64.exe sha256:9bb324203d02970b70dab6c9f6a48bd5ff185db7859d562cdacd1dc655ccb72a
#:tool yt-dlp@2026.11.23 linux-x64 https://github.com/yt-dlp/yt-dlp/releases/download/2026.11.23/yt-dlp_linux sha256:249ddb058234276bc449b9cd9492aad9f133bda5923c61a9e39983ae114ef17d
#:tool yt-dlp@2026.11.23 linux-arm64 https://github.com/yt-dlp/yt-dlp/releases/download/2026.11.23/yt-dlp_linux_aarch64 sha256:fb847a2e4a9ddc8cf5fcfb4bb7f42ba8969ecf72068def0278074f9d300bd13c
#:tool yt-dlp@2026.11.23 linux-musl-x64 https://github.com/yt-dlp/yt-dlp/releases/download/2026.11.23/yt-dlp_musllinux sha256:2c8e854c85f713bee8fa654ba40f39952f0885d9581b90fe7c911ffa56ee2366
#:tool yt-dlp@2026.11.23 linux-musl-arm64 https://github.com/yt-dlp/yt-dlp/releases/download/2026.11.23/yt-dlp_musllinux_aarch64 sha256:af5ea01471dc4ba7df0093ab089c27c156fc2ee9d0210e2bb3a498c13b44f16b
#:tool yt-dlp@2026.11.23 osx-x64 https://github.com/yt-dlp/yt-dlp/releases/download/2026.11.23/yt-dlp_macos sha256:57654854886d0398a798895aadf5173e2749fbb5e249b9f3728022ab376e11fb
#:tool yt-dlp@2026.11.23 osx-arm64 https://github.com/yt-dlp/yt-dlp/releases/download/2026.11.23/yt-dlp_macos sha256:57654854886d0398a798895aadf5173e2749fbb5e249b9f3728022ab376e11fb
#:tool ffmpeg@N-128251 win-x64 https://github.com/yt-dlp/FFmpeg-Builds/releases/download/autobuild-2026-10-31-18-18/ffmpeg-N-128251-g6d1bfd7609-win64-gpl-shared.zip sha256:de0839788c3f9a649dfb49f6f800a58532c5055ad9af7a75c0aa02043b880591 ffmpeg-N-128251-g6d1bfd7609-win64-gpl-shared/bin/ffmpeg.exe
#:tool ffmpeg@N-128251 win-arm64 https://github.com/yt-dlp/FFmpeg-Builds/releases/download/autobuild-2026-10-31-18-18/ffmpeg-N-128251-g6d1bfd7609-winarm64-gpl-shared.zip sha256:0bc90d3ce54884b38e67ff0f149c64afb70192a21d336f9a7528e0014b19af48 ffmpeg-N-128251-g6d1bfd7609-winarm64-gpl-shared/bin/ffmpeg.exe
#:tool ffmpeg@N-128251 linux-x64 https://github.com/yt-dlp/FFmpeg-Builds/releases/download/autobuild-2026-10-31-18-18/ffmpeg-N-128251-g6d1bfd7609-linux64-gpl.tar.xz sha256:15a749965405a91d76b524ce0d1a61d230825c9e55c51110450b63c92a62036a ffmpeg-N-128251-g6d1bfd7609-linux64-gpl/bin/ffmpeg
#:tool ffmpeg@N-128251 linux-arm64 https://github.com/yt-dlp/FFmpeg-Builds/releases/download/autobuild-2026-10-31-18-18/ffmpeg-N-128251-g6d1bfd7609-linuxarm64-gpl.tar.xz sha256:bfce20e02a59d2557924263a7ad50698b2241e8910a2265edb83cfb2f757d31f ffmpeg-N-128251-g6d1bfd7609-linuxarm64-gpl/bin/ffmpeg
#:tool deno@2.9.8 win-x64 https://github.com/denoland/deno/releases/download/v2.9.8/deno-x86_64-pc-windows-msvc.zip sha256:cba84b26e0df5ae7f74fc66b86a95b866872a86292ebd84fa1e959927edd93bf deno.exe
#:tool deno@2.9.8 win-arm64 https://github.com/denoland/deno/releases/download/v2.9.8/deno-aarch64-pc-windows-msvc.zip sha256:b413b92b735b50c198e8fe3b85af1aa50e29d5f72e229aab701d132286e14cef deno.exe
#:tool deno@2.9.8 linux-x64 https://github.com/denoland/deno/releases/download/v2.9.8/deno-x86_64-unknown-linux-gnu.zip sha256:e890975bc2549807bbcc0b584ffafda72cc7c93349dd99c80483dd784f6c4609 deno
#:tool deno@2.9.8 linux-arm64 https://github.com/denoland/deno/releases/download/v2.9.8/deno-aarch64-unknown-linux-gnu.zip sha256:d49596c20b9788cf8f5d8ddf644103d4bde56ed239753f0bdb92ba9361d51905 deno
#:tool deno@2.9.8 osx-x64 https://github.com/denoland/deno/releases/download/v2.9.8/deno-x86_64-apple-darwin.zip sha256:4b2f5edd2639b7470f034238b321d7002d8dfb4726d8558f52c17afac370eb2c deno
#:tool deno@2.9.8 osx-arm64 https://github.com/denoland/deno/releases/download/v2.9.8/deno-aarch64-apple-darwin.zip sha256:9f0bf660393da2eaff044cdc7444cb08c73f235849b61d224d825a194ce7c98e deno
#:property Title=yt-dlp Video Downloader
#:property Version=0.2.3
#:property Description=Downloads video and audio, and reads video details, with yt-dlp.
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Nodecraft.Abstractions;
using Microsoft.Extensions.Logging;

namespace Nodecraft.Nodes.YtDlp;

/// <summary>Which streams to download, and what to turn them into.</summary>
public enum YtDlpQuality
{
    /// <summary>The best video and audio, merged (needs ffmpeg for most sites).</summary>
    Best,

    /// <summary>An .mp4 that plays everywhere: H.264 video and AAC audio where the site has them, even at a lower resolution than its AV1 or VP9 streams.</summary>
    Mp4,

    /// <summary>The best video up to 1080p.</summary>
    Max1080p,

    /// <summary>The best video up to 720p.</summary>
    Max720p,

    /// <summary>The best video up to 480p.</summary>
    Max480p,

    /// <summary>Audio only, converted to MP3 (needs ffmpeg).</summary>
    Mp3,

    /// <summary>Audio only, converted to M4A (needs ffmpeg).</summary>
    M4a,

    /// <summary>Audio only, in the best format the site offers.</summary>
    Audio,

    /// <summary>A yt-dlp format selector of your own (-f).</summary>
    Custom,
}

/// <summary>
/// The <c>ytdlp.cookies</c> credential: browser cookies in Netscape format, for videos that need a login
/// (members-only, age-restricted, private). Export them with a "cookies.txt" browser extension.
/// </summary>
[CredentialType("ytdlp.cookies", "yt-dlp cookies", Description = "Cookies from a signed-in browser, in Netscape cookies.txt format.")]
public sealed class YtDlpCookies
{
    [CredentialField("Cookies", Required = true, Secret = true, Multiline = true,
        Description = "The contents of a cookies.txt file (starts with '# Netscape HTTP Cookie File'). A JSON export from Cookie-Editor or EditThisCookie works too.")]
    public string? Cookies { get; init; }
}

/// <summary>One file yt-dlp saved.</summary>
public sealed record YtDlpFile(
    string Id,
    string Title,
    string Path,
    string FileName,
    string Extension,
    long Bytes,
    double? DurationSeconds,
    string? Uploader,
    string? Url,
    string? UploadDate);

/// <summary>What one download did.</summary>
public sealed record YtDlpDownloadResult(string Url, string Folder, IReadOnlyList<YtDlpFile> Files, double DurationMs);

[Node("ytdlp.download", "Download Video", Category = "Media", Icon = "file", Idempotent = false,
      Description = "Downloads a video, its audio or a whole playlist with yt-dlp, from YouTube and the other sites it supports.")]
public sealed partial class YtDlpDownloadNode : NodeBase
{
    private const string FileMarker = "[nodecraft-file] ";
    private const string ProgressMarker = "[nodecraft-progress] ";

    [Input("URL", Required = true, Description = "A video or playlist page, e.g. 'https://www.youtube.com/watch?v=…'.")]
    public partial string Url { get; set; }

    [Parameter("Quality", Description = "Which streams to download, and what to turn them into.")]
    public YtDlpQuality Quality { get; set; } = YtDlpQuality.Best;

    [Parameter("Format selector", Description = "A yt-dlp format selector, e.g. 'bv*[height<=1440]+ba/b'."),
     ShowWhen(nameof(Quality), YtDlpQuality.Custom)]
    public string? Format { get; set; }

    [Parameter("Download folder", Description = "Where files are saved. Empty uses ~/Downloads, or /data/downloads in Docker.")]
    public string? Folder { get; set; }

    [Parameter("File name", Description = "A yt-dlp output template, relative to the download folder; may include sub-folders.")]
    public string FileName { get; set; } = "%(title)s [%(id)s].%(ext)s";

    [Parameter("Whole playlist", Description = "When the URL is a video in a playlist, download the playlist instead of just the video.")]
    public bool Playlist { get; set; }

    [Parameter("Playlist items", Description = "Which entries to download, e.g. '1:5' or '1,3,7'. Empty downloads all of them."),
     ShowWhen(nameof(Playlist), true)]
    public string? PlaylistItems { get; set; }

    [Parameter("Skip already downloaded", Description = "Remembers downloaded videos in an archive file in the download folder and skips them next time: good for scheduled playlist or channel syncs.")]
    public bool UseArchive { get; set; }

    [Parameter("Subtitles", Description = "Also download subtitles, as separate files.")]
    public bool Subtitles { get; set; }

    [Parameter("Subtitle languages", Description = "Comma-separated, e.g. 'en,de' or 'en.*'; 'all' for every language."),
     ShowWhen(nameof(Subtitles), true)]
    public string SubtitleLanguages { get; set; } = "en";

    [Parameter("Embed metadata", Description = "Writes title, uploader, date and chapters into the file (needs ffmpeg).")]
    public bool EmbedMetadata { get; set; }

    [Parameter("Embed thumbnail", Description = "Adds the thumbnail as cover art (needs ffmpeg).")]
    public bool EmbedThumbnail { get; set; }

    [Parameter("Safe file names", Description = "ASCII-only file names without spaces or '&'.")]
    public bool RestrictFileNames { get; set; }

    [Parameter("Rate limit", Description = "Maximum download speed, e.g. '2M' or '500K'. Empty is unlimited.")]
    public string? RateLimit { get; set; }

    [Parameter("Proxy", Description = "HTTP, HTTPS or SOCKS proxy URL, e.g. 'socks5://127.0.0.1:1080'.")]
    public string? Proxy { get; set; }

    [Parameter("Extra arguments", Description = "More yt-dlp options, one per line, e.g. '--sponsorblock-remove sponsor'."), Editor(EditorKind.Multiline)]
    public string? ExtraArguments { get; set; }

    [Parameter("Timeout (minutes)", Description = "Stops yt-dlp if the download takes longer.")]
    public int TimeoutMinutes { get; set; } = 120;

    [Parameter("yt-dlp path", Description = "Use this yt-dlp program (or the folder it is in) instead of the one the plugin downloads.")]
    public string? ExecutablePath { get; set; }

    [Parameter("ffmpeg path", Description = "Use this ffmpeg program (or the folder it is in) instead of the one the plugin downloads.")]
    public string? FfmpegPath { get; set; }

    [Credential("ytdlp.cookies")]
    public YtDlpCookies? Cookies { get; set; }

    [Output("Result")]
    public partial YtDlpDownloadResult Result { get; set; }

    public override async ValueTask ExecuteAsync(INodeContext context, CancellationToken cancellationToken)
    {
        var url = YtDlp.CheckUrl(Url);
        var exe = YtDlp.Locate(ExecutablePath);
        var folder = YtDlp.DownloadFolder(Folder);
        Directory.CreateDirectory(folder);

        // Audio is extracted from a download named like the video ('Title [id].webm'). In the download folder itself,
        // yt-dlp would take a video saved there earlier for that download, convert it and delete it. So audio is
        // downloaded into a folder of its own, and the finished files are moved over.
        var staging = Quality is YtDlpQuality.Mp3 or YtDlpQuality.M4a or YtDlpQuality.Audio
            ? Path.Join(folder, ".yt-dlp-" + Guid.NewGuid().ToString("N")[..12])
            : null;
        var workFolder = staging ?? folder;

        using var cookies = YtDlp.CookieFile.Create(Cookies?.Cookies);
        var args = new List<string>
        {
            // --force-overwrites: a file left by an earlier run with other settings (say, Best before Mp4) is replaced,
            // not kept as "already downloaded". 'Skip already downloaded' (the archive) is the way to skip videos.
            "--newline", "--progress", "--no-simulate", "--force-overwrites",
            "--progress-template", "download:" + ProgressMarker
                + "%(progress.status)s|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s|%(info.id)s",
            "--print", "after_move:" + FileMarker
                + "%(.{id,title,filepath,ext,duration,uploader,channel,webpage_url,upload_date})j",
            "--paths", workFolder,
            "--output", string.IsNullOrWhiteSpace(FileName) ? "%(title)s [%(id)s].%(ext)s" : FileName.Trim(),
            Playlist ? "--yes-playlist" : "--no-playlist",
        };
        args.AddRange(QualityArguments());
        if (Playlist && !string.IsNullOrWhiteSpace(PlaylistItems))
        {
            args.AddRange(["--playlist-items", PlaylistItems.Trim()]);
        }

        if (UseArchive)
        {
            args.AddRange(["--download-archive", Path.Join(folder, ".yt-dlp-archive.txt")]);
        }

        if (Subtitles)
        {
            args.AddRange(["--write-subs", "--sub-langs", string.IsNullOrWhiteSpace(SubtitleLanguages) ? "en" : SubtitleLanguages.Trim()]);
        }

        if (EmbedMetadata)
        {
            args.Add("--embed-metadata");
        }

        if (EmbedThumbnail)
        {
            args.Add("--embed-thumbnail");
        }

        if (RestrictFileNames)
        {
            args.Add("--restrict-filenames");
        }

        YtDlp.AddCommon(args, RateLimit, Proxy, FfmpegPath, cookies, ExtraArguments);
        args.AddRange(["--", url]);

        var files = new List<YtDlpFile>();
        var progress = new ProgressLog(context.Logger);
        var clock = Stopwatch.StartNew();
        context.Logger.LogInformation("Downloading {Url} to {Folder} ({Quality})", url, folder, Quality);

        YtDlp.Run run;
        try
        {
            run = await YtDlp.RunAsync(exe, args, TimeSpan.FromMinutes(Math.Clamp(TimeoutMinutes, 1, 7 * 24 * 60)), context.Logger, line =>
            {
                if (line.StartsWith(ProgressMarker, StringComparison.Ordinal))
                {
                    progress.Report(line[ProgressMarker.Length..]);
                }
                else if (line.StartsWith(FileMarker, StringComparison.Ordinal) && ParseFile(line[FileMarker.Length..], workFolder) is { } file)
                {
                    if (staging is not null)
                    {
                        file = MoveOut(file, staging, folder);
                    }

                    files.Add(file);
                    context.Logger.LogInformation("Saved {Path} ({Size})", file.Path, YtDlp.Size(file.Bytes));
                }
                else if (line.Length > 0)
                {
                    context.Logger.LogDebug("{Line}", line);
                }
            }, cancellationToken);
        }
        finally
        {
            if (staging is not null)
            {
                MoveRest(staging, folder, context.Logger);
            }
        }

        // 101: stopped early on purpose (--max-downloads, --break-on-existing).
        if (run.ExitCode is not (0 or 101))
        {
            throw YtDlp.Failure(run, url, files.Count);
        }

        if (files.Count == 0)
        {
            context.Logger.LogInformation(UseArchive ? "Nothing new to download: everything is in the archive already." : "yt-dlp saved no files.");
        }

        Result = new YtDlpDownloadResult(url, folder, files, Math.Round(clock.Elapsed.TotalMilliseconds, 1));
    }

    private IEnumerable<string> QualityArguments() => Quality switch
    {
        // H.264 first: sites like Facebook and YouTube serve their best .mp4 streams as AV1, which many players can't decode.
        YtDlpQuality.Mp4 => ["--format", "bv*[ext=mp4]+ba[ext=m4a]/b[ext=mp4]/bv*+ba/b", "--format-sort", "vcodec:h264,res,acodec:aac", "--merge-output-format", "mp4"],
        YtDlpQuality.Max1080p => ["--format-sort", "res:1080"],
        YtDlpQuality.Max720p => ["--format-sort", "res:720"],
        YtDlpQuality.Max480p => ["--format-sort", "res:480"],
        YtDlpQuality.Mp3 => ["--extract-audio", "--audio-format", "mp3", "--audio-quality", "0"],
        YtDlpQuality.M4a => ["--extract-audio", "--audio-format", "m4a", "--audio-quality", "0"],
        YtDlpQuality.Audio => ["--format", "ba/b", "--extract-audio"],
        YtDlpQuality.Custom when string.IsNullOrWhiteSpace(Format) =>
            throw new NodeExecutionException("Quality is Custom: set a format selector, e.g. 'bv*+ba/b'."),
        YtDlpQuality.Custom => ["--format", Format!.Trim()],
        _ => [],
    };

    private static YtDlpFile? ParseFile(string json, string folder)
    {
        JsonObject? info;
        try
        {
            info = JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }

        var path = Text(info, "filepath");
        if (info is null || path is null)
        {
            return null;
        }

        path = Path.GetFullPath(path, folder);
        var bytes = File.Exists(path) ? new FileInfo(path).Length : 0;
        return new YtDlpFile(
            Text(info, "id") ?? "",
            Text(info, "title") ?? Path.GetFileNameWithoutExtension(path),
            path,
            Path.GetFileName(path),
            Path.GetExtension(path).TrimStart('.'),
            bytes,
            info["duration"] is JsonValue d && d.TryGetValue<double>(out var seconds) ? seconds : null,
            Text(info, "uploader") ?? Text(info, "channel"),
            Text(info, "webpage_url"),
            Text(info, "upload_date") is { Length: 8 } date ? $"{date[..4]}-{date[4..6]}-{date[6..]}" : null);
    }

    // A finished file, from the staging folder to the same place under the download folder.
    private static YtDlpFile MoveOut(YtDlpFile file, string staging, string folder)
    {
        var relative = Path.GetRelativePath(staging, file.Path);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative) || !File.Exists(file.Path))
        {
            return file;
        }

        var target = Path.Join(folder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Move(file.Path, target, overwrite: true);
        return file with { Path = target };
    }

    // Subtitles and other extras yt-dlp doesn't report; then the staging folder goes. Half-done downloads are dropped.
    private static void MoveRest(string staging, string folder, ILogger logger)
    {
        if (!Directory.Exists(staging))
        {
            return;
        }

        try
        {
            foreach (var path in Directory.EnumerateFiles(staging, "*", SearchOption.AllDirectories))
            {
                if (path.EndsWith(".part", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".ytdl", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var target = Path.Join(folder, Path.GetRelativePath(staging, path));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(path, target, overwrite: true);
            }

            Directory.Delete(staging, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Couldn't clean up {Folder}: {Message}", staging, e.Message);
        }
    }

    private static string? Text(JsonObject? info, string key) =>
        info?[key] is JsonValue value && value.TryGetValue<string>(out var text) && text.Length > 0 ? text : null;

    /// <summary>Logs each file's progress at 25, 50 and 75 percent, rather than every line yt-dlp prints.</summary>
    private sealed class ProgressLog(ILogger logger)
    {
        private string? _id;
        private int _next;

        public void Report(string line)
        {
            var parts = line.Split('|');
            if (parts.Length < 7 || parts[0] != "downloading")
            {
                return;
            }

            if (parts[6] != _id)
            {
                _id = parts[6];
                _next = 25;
            }

            var done = Number(parts[1]);
            var total = Number(parts[2]) ?? Number(parts[3]);
            if (done is null || total is not > 0 || done / total * 100 < _next)
            {
                return;
            }

            var percent = (int)(done.Value / total.Value * 100);
            _next = (percent / 25 + 1) * 25;
            var speed = Number(parts[4]);
            var eta = Number(parts[5]);
            logger.LogInformation("{Id}: {Percent}% of {Total}{Speed}{Eta}", _id, percent, YtDlp.Size((long)total.Value),
                speed is > 0 ? $" at {YtDlp.Size((long)speed.Value)}/s" : "",
                eta is > 0 ? $", {TimeSpan.FromSeconds(eta.Value):g} left" : "");
        }

        private static double? Number(string text) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
    }
}

[Node("ytdlp.info", "Video Info", Category = "Media", Icon = "search",
      Description = "Reads a video's or playlist's details (title, duration, uploader, formats, …) with yt-dlp, without downloading it.")]
public sealed partial class YtDlpInfoNode : NodeBase
{
    // Large and rarely needed: left out unless 'Include formats' is on.
    private static readonly string[] Bulky =
        ["formats", "requested_formats", "requested_downloads", "thumbnails", "automatic_captions", "subtitles", "heatmap", "http_headers"];

    [Input("URL", Required = true, Description = "A video or playlist page.")]
    public partial string Url { get; set; }

    [Parameter("Whole playlist", Description = "When the URL is a video in a playlist, describe the playlist instead of just the video.")]
    public bool Playlist { get; set; }

    [Parameter("Full playlist entries", Description = "Read each playlist entry's full details: slower, one request per video. When off, entries have their id, title and URL."),
     ShowWhen(nameof(Playlist), true)]
    public bool FullEntries { get; set; }

    [Parameter("Include formats", Description = "Keep the lists of formats, thumbnails and subtitles, which can be large.")]
    public bool IncludeFormats { get; set; }

    [Parameter("Proxy", Description = "HTTP, HTTPS or SOCKS proxy URL.")]
    public string? Proxy { get; set; }

    [Parameter("Extra arguments", Description = "More yt-dlp options, one per line."), Editor(EditorKind.Multiline)]
    public string? ExtraArguments { get; set; }

    [Parameter("Timeout (seconds)")]
    public int TimeoutSeconds { get; set; } = 120;

    [Parameter("yt-dlp path", Description = "Use this yt-dlp program (or the folder it is in) instead of the one the plugin downloads.")]
    public string? ExecutablePath { get; set; }

    [Credential("ytdlp.cookies")]
    public YtDlpCookies? Cookies { get; set; }

    [Output("Info")]
    public partial JsonObject Info { get; set; }

    public override async ValueTask ExecuteAsync(INodeContext context, CancellationToken cancellationToken)
    {
        var url = YtDlp.CheckUrl(Url);
        var exe = YtDlp.Locate(ExecutablePath);
        using var cookies = YtDlp.CookieFile.Create(Cookies?.Cookies);

        var args = new List<string> { "--dump-single-json", "--no-warnings", Playlist ? "--yes-playlist" : "--no-playlist" };
        if (!(Playlist && FullEntries))
        {
            args.Add("--flat-playlist");
        }

        YtDlp.AddCommon(args, null, Proxy, null, cookies, ExtraArguments);
        args.AddRange(["--", url]);

        var stdout = new StringBuilder();
        var run = await YtDlp.RunAsync(exe, args, TimeSpan.FromSeconds(Math.Clamp(TimeoutSeconds, 5, 24 * 3600)), context.Logger,
            line => stdout.AppendLine(line), cancellationToken);
        if (run.ExitCode != 0)
        {
            throw YtDlp.Failure(run, url, 0);
        }

        try
        {
            Info = JsonNode.Parse(stdout.ToString()) as JsonObject
                ?? throw new NodeExecutionException("yt-dlp printed no details.");
        }
        catch (JsonException e)
        {
            throw new NodeExecutionException($"yt-dlp's output isn't valid JSON: {e.Message}", e);
        }

        if (!IncludeFormats)
        {
            Trim(Info);
        }

        context.Logger.LogInformation("{Kind} '{Title}' ({Id}){Entries}",
            Info["_type"]?.GetValue<string>() == "playlist" ? "Playlist" : "Video",
            Info["title"]?.GetValue<string>(), Info["id"]?.GetValue<string>(),
            Info["entries"] is JsonArray entries ? $": {entries.Count} entries" : "");
    }

    private static void Trim(JsonObject info)
    {
        foreach (var key in Bulky)
        {
            info.Remove(key);
        }

        if (info["entries"] is JsonArray entries)
        {
            foreach (var entry in entries.OfType<JsonObject>())
            {
                Trim(entry);
            }
        }
    }
}

/// <summary>Finding and running yt-dlp, shared by the nodes.</summary>
internal static class YtDlp
{
    private static readonly string ExeName = OperatingSystem.IsWindows() ? "yt-dlp.exe" : "yt-dlp";

    public sealed record Run(int ExitCode, IReadOnlyList<string> Errors, bool TimedOut);

    public static string CheckUrl(string url)
    {
        var value = url.Trim();
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new NodeExecutionException($"'{value}' isn't an http(s) URL.") { Port = "url" };
        }

        return value;
    }

    public static string Locate(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var path = Path.GetFullPath(ExpandHome(configured.Trim()));
            if (Directory.Exists(path))
            {
                path = Path.Join(path, ExeName);
            }

            return File.Exists(path) ? path : throw new NodeExecutionException($"yt-dlp isn't at {path}. Check 'yt-dlp path'.");
        }

        // The copy the server downloaded for this plugin (its #:tool line), else one installed on the server.
        if (Tool("yt-dlp") is { } downloaded)
        {
            return downloaded;
        }

        var folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Append(Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"));
        foreach (var folder in folders)
        {
            var candidate = Path.Join(folder.Trim('"'), ExeName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new NodeExecutionException(
            "There's no yt-dlp download for this server's platform, and yt-dlp isn't on its PATH. Install it "
            + "(https://github.com/yt-dlp/yt-dlp#installation), or set 'yt-dlp path'.");
    }

    /// <summary>A program this plugin's #:tool lines downloaded, or null when there's none for this platform.</summary>
    public static string? Tool(string name) => PluginTools.Find(typeof(YtDlp).Assembly, name);

    public static string DownloadFolder(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.GetFullPath(ExpandHome(configured.Trim()));
        }

        var data = Environment.GetEnvironmentVariable("Nodecraft__DataPath");
        return !string.IsNullOrEmpty(data) && Directory.Exists(data)
            ? Path.Join(data, "downloads")
            : Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }

    public static void AddCommon(List<string> args, string? rateLimit, string? proxy, string? ffmpeg, CookieFile? cookies, string? extra)
    {
        if (!string.IsNullOrWhiteSpace(rateLimit))
        {
            args.AddRange(["--limit-rate", rateLimit.Trim()]);
        }

        if (!string.IsNullOrWhiteSpace(proxy))
        {
            args.AddRange(["--proxy", proxy.Trim()]);
        }

        // ffmpeg's folder, so yt-dlp finds ffprobe next to it.
        if (!string.IsNullOrWhiteSpace(ffmpeg))
        {
            args.AddRange(["--ffmpeg-location", Path.GetFullPath(ExpandHome(ffmpeg.Trim()))]);
        }
        else if (Tool("ffmpeg") is { } downloaded)
        {
            args.AddRange(["--ffmpeg-location", Path.GetDirectoryName(downloaded)!]);
        }

        if (Tool("deno") is { } deno)
        {
            args.AddRange(["--js-runtimes", "deno:" + deno]);
        }

        if (cookies is not null)
        {
            args.AddRange(["--cookies", cookies.Path]);
        }

        args.AddRange(SplitArguments(extra));
    }

    /// <summary>
    /// Extra options, one per line: "--sponsorblock-remove sponsor" splits at the first space into an option and its
    /// value; quote a value to keep it whole ("--match-filter \"duration > 60\"").
    /// </summary>
    internal static IEnumerable<string> SplitArguments(string? text)
    {
        foreach (var raw in (text ?? "").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var space = line.IndexOf(' ');
            if (space < 0 || !line.StartsWith('-'))
            {
                yield return Unquote(line);
                continue;
            }

            yield return line[..space];
            yield return Unquote(line[(space + 1)..].Trim());
        }

        static string Unquote(string value) =>
            value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0] ? value[1..^1] : value;
    }

    public static async Task<Run> RunAsync(string exe, IReadOnlyList<string> args, TimeSpan timeout, ILogger logger,
        Action<string> onOutput, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(exe)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        // yt-dlp is Python: make it print UTF-8 (titles in any language) whatever the server's locale.
        start.Environment["PYTHONIOENCODING"] = "utf-8";
        start.Environment["PYTHONUTF8"] = "1";

        using var process = new Process { StartInfo = start };
        var errors = new List<string>();
        try
        {
            process.Start();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            throw new NodeExecutionException($"Couldn't start {exe}: {e.Message}", e);
        }

        var stdout = Task.Run(async () =>
        {
            while (await process.StandardOutput.ReadLineAsync() is { } line)
            {
                onOutput(line);
            }
        });
        var stderr = Task.Run(async () =>
        {
            while (await process.StandardError.ReadLineAsync() is { } line)
            {
                if (line.StartsWith("ERROR:", StringComparison.Ordinal))
                {
                    errors.Add(line[6..].Trim());
                    logger.LogError("{Line}", line);
                }
                else if (line.StartsWith("WARNING:", StringComparison.Ordinal))
                {
                    logger.LogWarning("{Line}", line[8..].Trim());
                }
                else if (line.Length > 0)
                {
                    logger.LogDebug("{Line}", line);
                }
            }
        });

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(limit.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // Exited in the meantime.
            }

            cancellationToken.ThrowIfCancellationRequested();
            await Task.WhenAll(stdout, stderr);
            return new Run(-1, errors, TimedOut: true);
        }

        await Task.WhenAll(stdout, stderr);
        return new Run(process.ExitCode, errors, TimedOut: false);
    }

    public static NodeExecutionException Failure(Run run, string url, int saved)
    {
        if (run.TimedOut)
        {
            return new NodeExecutionException($"yt-dlp didn't finish {url} in time{(saved > 0 ? $" ({saved} file(s) saved before it was stopped)" : "")}.") { Retryable = true };
        }

        var reason = run.Errors.Count > 0 ? string.Join(" ", run.Errors.Distinct().Take(3)) : $"it exited with code {run.ExitCode}";
        var retryable = reason.Contains("timed out", StringComparison.OrdinalIgnoreCase)
            || reason.Contains("HTTP Error 5", StringComparison.OrdinalIgnoreCase)
            || reason.Contains("HTTP Error 429", StringComparison.OrdinalIgnoreCase)
            || reason.Contains("Connection", StringComparison.OrdinalIgnoreCase);
        var hint = reason.Contains("ffmpeg", StringComparison.OrdinalIgnoreCase) ? " There's no ffmpeg download for this server's platform: install ffmpeg, or set 'ffmpeg path'."
            : reason.Contains("Sign in", StringComparison.OrdinalIgnoreCase) ? " Add a ytdlp.cookies credential from a signed-in browser."
            : "";
        return new NodeExecutionException($"yt-dlp failed for {url}: {reason}{hint}") { Retryable = retryable, Port = "url" };
    }

    public static string Size(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (double)(1L << 30):0.##} GB",
        >= 1L << 20 => $"{bytes / (double)(1L << 20):0.#} MB",
        >= 1L << 10 => $"{bytes / 1024.0:0} KB",
        _ => $"{bytes} bytes",
    };

    private static string ExpandHome(string path) =>
        path == "~" || path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal)
            ? Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[1..].TrimStart('/', '\\'))
            : path;

    /// <summary>The cookies credential written to a private temp file for yt-dlp, deleted afterwards.</summary>
    public sealed class CookieFile : IDisposable
    {
        private CookieFile(string path) => Path = path;

        public string Path { get; }

        public static CookieFile? Create(string? cookies)
        {
            if (string.IsNullOrWhiteSpace(cookies))
            {
                return null;
            }

            var path = System.IO.Path.Join(System.IO.Path.GetTempPath(), $"nodecraft-ytdlp-{Guid.NewGuid():N}.txt");
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            // No byte order mark: yt-dlp would read the header line as a broken cookie and drop it, then refuse the file.
            using (var writer = new StreamWriter(path, new UTF8Encoding(false), options))
            {
                writer.Write(ToNetscape(cookies));
            }

            return new CookieFile(path);
        }

        private const string Header = "# Netscape HTTP Cookie File";

        /// <summary>
        /// The credential as a Netscape cookies file. Accepts what cookie exporters produce: a cookies.txt (with or
        /// without its header line or byte order mark, or with its tabs turned into spaces by copying), or a JSON list of
        /// cookies (Cookie-Editor, EditThisCookie).
        /// </summary>
        public static string ToNetscape(string cookies)
        {
            var text = cookies.Replace("﻿", "").ReplaceLineEndings("\n").Trim();
            if (text.StartsWith('[') || text.StartsWith('{'))
            {
                return FromJson(text);
            }

            var lines = new List<string> { Header };
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || Regex.IsMatch(line, "^#( Netscape)? HTTP Cookie File", RegexOptions.IgnoreCase))
                {
                    continue;
                }

                if (line.StartsWith('#') && !line.StartsWith("#HttpOnly_", StringComparison.Ordinal))
                {
                    lines.Add(line);
                    continue;
                }

                var fields = line.Split('\t');
                if (fields.Length != 7)
                {
                    // Copied out of a page or terminal, the tabs often became spaces. The value is last and may be empty.
                    var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                    fields = parts.Length switch
                    {
                        >= 7 => [.. parts[..6], string.Join(' ', parts[6..])],
                        6 => [.. parts, ""],
                        _ => throw new NodeExecutionException(
                            "The yt-dlp cookies credential isn't a cookies.txt file: a line doesn't have the 7 tab-separated fields "
                            + "(domain, subdomains, path, secure, expiry, name, value). Export the cookies again in Netscape/cookies.txt format.") { Port = "cookies" },
                    };
                }

                lines.Add(string.Join('\t', fields));
            }

            return string.Join('\n', lines) + "\n";
        }

        private static string FromJson(string text)
        {
            JsonNode? parsed;
            try
            {
                parsed = JsonNode.Parse(text);
            }
            catch (JsonException e)
            {
                throw new NodeExecutionException($"The yt-dlp cookies credential looks like JSON but isn't valid: {e.Message}") { Port = "cookies" };
            }

            var list = parsed as JsonArray ?? (parsed?["cookies"] as JsonArray)
                ?? throw new NodeExecutionException("The yt-dlp cookies credential is JSON but not a list of cookies. Export them in Netscape/cookies.txt format.") { Port = "cookies" };

            var lines = new List<string> { Header };
            foreach (var cookie in list.OfType<JsonObject>())
            {
                var domain = Text(cookie["domain"]);
                var name = Text(cookie["name"]);
                if (domain is null || name is null)
                {
                    continue;
                }

                var hostOnly = cookie["hostOnly"] is JsonValue h && h.TryGetValue<bool>(out var only) ? only : !domain.StartsWith('.');
                var secure = cookie["secure"] is JsonValue s && s.TryGetValue<bool>(out var isSecure) && isSecure;
                var httpOnly = cookie["httpOnly"] is JsonValue ho && ho.TryGetValue<bool>(out var isHttpOnly) && isHttpOnly;
                var expires = cookie["expirationDate"] ?? cookie["expires"] ?? cookie["expiry"];
                var expiry = expires is JsonValue e && e.TryGetValue<double>(out var seconds) && seconds > 0 ? (long)seconds : 0;
                if (!hostOnly && !domain.StartsWith('.'))
                {
                    domain = "." + domain;
                }

                lines.Add(string.Join('\t',
                    (httpOnly ? "#HttpOnly_" : "") + domain, hostOnly ? "FALSE" : "TRUE", Text(cookie["path"]) ?? "/",
                    secure ? "TRUE" : "FALSE", expiry.ToString(CultureInfo.InvariantCulture), name, Text(cookie["value"]) ?? ""));
            }

            if (lines.Count == 1)
            {
                throw new NodeExecutionException("The yt-dlp cookies credential's JSON has no cookies with a domain and name.") { Port = "cookies" };
            }

            return string.Join('\n', lines) + "\n";
        }

        private static string? Text(JsonNode? node) =>
            node is JsonValue v && v.TryGetValue<string>(out var s) && !string.IsNullOrEmpty(s) ? s : null;

        public void Dispose()
        {
            try
            {
                File.Delete(Path);
            }
            catch (IOException)
            {
                // Left in the temp folder; the OS cleans it up.
            }
        }
    }
}
