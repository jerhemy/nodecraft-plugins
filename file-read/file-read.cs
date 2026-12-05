// Nodecraft plugin: Read File. The server builds this file itself (a .NET 10 file-based app) and loads it.
// It needs no NuGet packages beyond the SDK. The counterpart of Write File (file-write.cs).
#:package Nodecraft.Abstractions@0.1.0
#:property Title=Read File
#:property Version=0.1.1
#:property Description=Reads files from the server's filesystem as text, JSON, lines or base64.
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Nodecraft.Abstractions;
using Microsoft.Extensions.Logging;

namespace Nodecraft.Nodes.Files;

/// <summary>How the file's bytes become data.</summary>
public enum FileReadFormat
{
    /// <summary>JSON for .json files, JSON Lines for .jsonl/.ndjson, text otherwise.</summary>
    Auto,

    /// <summary>The contents as one string.</summary>
    Text,

    /// <summary>The contents parsed as JSON.</summary>
    Json,

    /// <summary>One JSON value per line (JSON Lines / NDJSON), as a list.</summary>
    JsonLines,

    /// <summary>A list with one string per line.</summary>
    Lines,

    /// <summary>The raw bytes as a base64 string (images, archives, …).</summary>
    Base64,
}

/// <summary>Facts about the file that was read.</summary>
public sealed record FileReadInfo(string Path, string Name, long Bytes, DateTimeOffset Modified, string Format);

[Node("file.read", "Read File", Category = "Files", Icon = "file-read",
      Description = "Loads a file from the server's filesystem as text, JSON, lines or base64.")]
public sealed partial class ReadFileNode : NodeBase
{
    [Input("Path", Required = true,
        Description = "File to read, e.g. 'data/leases.json' or '~/exports/report.json'. Relative paths start at the base folder.")]
    public partial string Path { get; set; }

    [Parameter("Format", Description = "How the file's contents become data.")]
    public FileReadFormat Format { get; set; } = FileReadFormat.Auto;

    [Parameter("Base folder", Description = "Relative paths resolve against this folder, and reads outside it are refused. Empty uses the server's files folder (Nodecraft__FilesPath, /data/files in Docker) or else its working folder, without restriction.")]
    public string? BaseFolder { get; set; }

    [Parameter("Max size (MB)", Description = "Refuse files larger than this, so a wrong path can't load gigabytes into a run.")]
    public int MaxSizeMb { get; set; } = 50;

    [Parameter("Fail if missing", Description = "When off, a missing file goes to the Missing output instead of failing.")]
    public bool FailIfMissing { get; set; } = true;

    [Output("Data")]
    public partial JsonNode? Data { get; set; }

    [Output("File")]
    public partial FileReadInfo File { get; set; }

    [Output("Missing")]
    public partial string Missing { get; set; }

    public override async ValueTask ExecuteAsync(INodeContext context, CancellationToken cancellationToken)
    {
        var path = Resolve(Path, BaseFolder);
        var info = new FileInfo(path);
        if (!info.Exists)
        {
            if (FailIfMissing)
            {
                throw new NodeExecutionException($"{path} doesn't exist.") { Port = "path" };
            }

            context.Logger.LogWarning("{Path} doesn't exist", path);
            Missing = path;
            return;
        }

        if (info.Length > (long)Math.Max(1, MaxSizeMb) * 1024 * 1024)
        {
            throw new NodeExecutionException($"{path} is {info.Length / (1024.0 * 1024):0.#} MB, over the {MaxSizeMb} MB limit. Raise 'Max size (MB)' to read it.");
        }

        byte[] bytes;
        try
        {
            bytes = await System.IO.File.ReadAllBytesAsync(path, cancellationToken);
        }
        catch (UnauthorizedAccessException e)
        {
            throw new NodeExecutionException($"No permission to read {path}: {e.Message}", e);
        }
        catch (IOException e)
        {
            throw new NodeExecutionException($"Couldn't read {path}: {e.Message}", e) { Retryable = true };
        }

        var format = Format == FileReadFormat.Auto ? Detect(path) : Format;
        Data = Decode(bytes, format, path);
        File = new FileReadInfo(path, info.Name, bytes.Length, info.LastWriteTimeUtc, format.ToString());
        context.Logger.LogInformation("Read {Path}: {Bytes} bytes as {Format}", path, bytes.Length, format);
    }

    private static FileReadFormat Detect(string path) => System.IO.Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".json" => FileReadFormat.Json,
        ".jsonl" or ".ndjson" => FileReadFormat.JsonLines,
        ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".pdf" or ".zip" or ".gz" or ".bin" => FileReadFormat.Base64,
        _ => FileReadFormat.Text,
    };

    private static JsonNode? Decode(byte[] bytes, FileReadFormat format, string path)
    {
        if (format == FileReadFormat.Base64)
        {
            return JsonValue.Create(Convert.ToBase64String(bytes));
        }

        var text = Encoding.UTF8.GetString(bytes).TrimStart('﻿');
        var options = new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };
        switch (format)
        {
            case FileReadFormat.Json:
                try
                {
                    return JsonNode.Parse(text, documentOptions: options);
                }
                catch (JsonException e)
                {
                    throw new NodeExecutionException($"{path} isn't valid JSON: {e.Message}", e);
                }

            case FileReadFormat.JsonLines:
                var list = new JsonArray();
                var number = 0;
                foreach (var line in text.Split('\n'))
                {
                    number++;
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    try
                    {
                        list.Add(JsonNode.Parse(line, documentOptions: options));
                    }
                    catch (JsonException e)
                    {
                        throw new NodeExecutionException($"{path} line {number} isn't valid JSON: {e.Message}", e);
                    }
                }

                return list;

            case FileReadFormat.Lines:
                var lines = text.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
                if (lines.Count > 0 && lines[^1].Length == 0)
                {
                    lines.RemoveAt(lines.Count - 1);
                }

                return new JsonArray(lines.Select(l => (JsonNode?)JsonValue.Create(l)).ToArray());

            default:
                return JsonValue.Create(text);
        }
    }

    internal static string Resolve(string path, string? baseFolder)
    {
        var raw = path.Trim();
        if (raw.Length == 0)
        {
            throw new NodeExecutionException("Path is empty.") { Port = "path" };
        }

        var root = string.IsNullOrWhiteSpace(baseFolder) ? null : System.IO.Path.GetFullPath(ExpandHome(baseFolder.Trim()));
        var full = System.IO.Path.GetFullPath(ExpandHome(raw), root ?? DefaultFolder());

        if (root is not null)
        {
            var relative = System.IO.Path.GetRelativePath(root, full);
            if (relative == ".." || relative.StartsWith(".." + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal)
                || System.IO.Path.IsPathRooted(relative))
            {
                throw new NodeExecutionException($"{full} is outside the base folder {root}.") { Port = "path" };
            }
        }

        if (Directory.Exists(full))
        {
            throw new NodeExecutionException($"{full} is a folder; give a file name.") { Port = "path" };
        }

        return full;
    }

    // Where relative paths go without a base folder: Nodecraft__FilesPath when it's set (the Docker image sets
    // /data/files, as its working folder isn't writable), else the server's working folder.
    internal static string DefaultFolder() =>
        Environment.GetEnvironmentVariable("Nodecraft__FilesPath") is { Length: > 0 } files
            ? System.IO.Path.GetFullPath(ExpandHome(files.Trim()))
            : Environment.CurrentDirectory;

    private static string ExpandHome(string path) =>
        path == "~" || path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal)
            ? System.IO.Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[1..].TrimStart('/', '\\'))
            : path;
}
