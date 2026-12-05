// Nodecraft plugin: Write File. The server builds this file itself (a .NET 10 file-based app) and loads it.
// It needs no NuGet packages beyond the SDK. To change it, edit and save: the server rebuilds it in the
// background, and a restart loads the new build.
#:package Nodecraft.Abstractions@0.1.0
#:property Title=Write File
#:property Version=0.1.1
#:property Description=Writes data to a file on the server's filesystem.
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Nodecraft.Abstractions;
using Microsoft.Extensions.Logging;

namespace Nodecraft.Nodes.Files;

/// <summary>How the incoming data becomes the file's bytes.</summary>
public enum FileWriteFormat
{
    /// <summary>Strings are written as text; anything else (objects, lists, numbers) as indented JSON.</summary>
    Auto,

    /// <summary>The data as text: strings as-is, anything else as compact JSON.</summary>
    Text,

    /// <summary>The data serialized as indented JSON, even when it is a string.</summary>
    Json,

    /// <summary>The data is a base64 string, decoded and written as raw bytes (images, archives, …).</summary>
    Base64,
}

/// <summary>What to do when the file already exists.</summary>
public enum FileWriteMode
{
    /// <summary>Replace the file's contents.</summary>
    Overwrite,

    /// <summary>Add to the end of the file (creating it if needed).</summary>
    Append,

    /// <summary>Fail the node instead of touching an existing file.</summary>
    FailIfExists,
}

/// <summary>What one write did.</summary>
public sealed record FileWriteResult(string Path, long Bytes, string Mode, bool Created, double DurationMs);

[Node("file.write", "Write File", Category = "Files", Icon = "file",
      Idempotent = false, Description = "Saves the incoming data to a file on the server's filesystem.")]
public sealed partial class WriteFileNode : NodeBase
{
    [Input("Path", Required = true,
        Description = "File to write, e.g. 'out/report.json' or {{ 'out/' + $json.id + '.json' }}. Relative paths start at the base folder.")]
    public partial string Path { get; set; }

    [Input("Data", Description = "What to write: connect it, or use {{ $json }} for the whole incoming item.")]
    public partial JsonNode? Data { get; set; }

    [Parameter("Format", Description = "How the data becomes the file's contents.")]
    public FileWriteFormat Format { get; set; } = FileWriteFormat.Auto;

    [Parameter("If the file exists")]
    public FileWriteMode Mode { get; set; } = FileWriteMode.Overwrite;

    [Parameter("Add newline when appending", Description = "Ends each appended write with a newline, so each item gets its own line (JSON Lines, logs)."),
     ShowWhen(nameof(Mode), FileWriteMode.Append)]
    public bool AppendNewline { get; set; } = true;

    [Parameter("Create folders", Description = "Creates missing parent folders.")]
    public bool CreateDirectories { get; set; } = true;

    [Parameter("Base folder", Description = "Relative paths resolve against this folder, and writes outside it are refused. Empty uses the server's files folder (Nodecraft__FilesPath, /data/files in Docker) or else its working folder, without restriction.")]
    public string? BaseFolder { get; set; }

    [Output("Result")]
    public partial FileWriteResult Result { get; set; }

    public override async ValueTask ExecuteAsync(INodeContext context, CancellationToken cancellationToken)
    {
        var path = Resolve(Path, BaseFolder);
        var bytes = Encode(Data);
        var exists = File.Exists(path);

        if (exists && Mode == FileWriteMode.FailIfExists)
        {
            throw new NodeExecutionException($"{path} already exists.") { Port = "path" };
        }

        var folder = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
        {
            if (!CreateDirectories)
            {
                throw new NodeExecutionException($"The folder {folder} doesn't exist. Turn on 'Create folders' to create it.") { Port = "path" };
            }

            Directory.CreateDirectory(folder);
        }

        var clock = Stopwatch.StartNew();
        try
        {
            if (Mode == FileWriteMode.Append)
            {
                if (AppendNewline)
                {
                    bytes = [.. bytes, (byte)'\n'];
                }

                await using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read, 4096, useAsync: true);
                await stream.WriteAsync(bytes, cancellationToken);
            }
            else
            {
                // Write next to the target and swap it in, so readers never see a half-written file.
                var temp = path + "." + Guid.NewGuid().ToString("N")[..8] + ".tmp";
                try
                {
                    await File.WriteAllBytesAsync(temp, bytes, cancellationToken);
                    File.Move(temp, path, overwrite: Mode == FileWriteMode.Overwrite);
                }
                finally
                {
                    if (File.Exists(temp))
                    {
                        File.Delete(temp);
                    }
                }
            }
        }
        catch (IOException e) when (Mode == FileWriteMode.FailIfExists && File.Exists(path))
        {
            throw new NodeExecutionException($"{path} already exists.", e) { Port = "path" };
        }
        catch (UnauthorizedAccessException e)
        {
            throw new NodeExecutionException($"No permission to write {path}: {e.Message}", e);
        }
        catch (IOException e)
        {
            throw new NodeExecutionException($"Couldn't write {path}: {e.Message}", e) { Retryable = true };
        }

        var verb = Mode == FileWriteMode.Append ? (exists ? "Appended" : "Created") : (exists ? "Overwrote" : "Created");
        context.Logger.LogInformation("{Verb} {Path}: {Bytes} bytes in {Elapsed:0} ms", verb, path, bytes.Length, clock.Elapsed.TotalMilliseconds);
        Result = new FileWriteResult(path, bytes.Length, Mode.ToString(), !exists, Math.Round(clock.Elapsed.TotalMilliseconds, 1));
    }

    private byte[] Encode(JsonNode? data)
    {
        var isString = data is JsonValue value && value.GetValueKind() == JsonValueKind.String;
        switch (Format)
        {
            case FileWriteFormat.Base64:
                if (!isString)
                {
                    throw new NodeExecutionException("Base64 format needs the data to be a base64 string.") { Port = "data" };
                }

                try
                {
                    var text = data!.GetValue<string>();
                    // Accept data URLs ("data:image/png;base64,....") as well as bare base64.
                    var comma = text.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ? text.IndexOf(',') : -1;
                    return Convert.FromBase64String(comma >= 0 ? text[(comma + 1)..] : text);
                }
                catch (FormatException e)
                {
                    throw new NodeExecutionException($"The data isn't valid base64: {e.Message}", e) { Port = "data" };
                }

            case FileWriteFormat.Json:
                return Encoding.UTF8.GetBytes(Serialize(data, indented: true));

            case FileWriteFormat.Text:
                return Encoding.UTF8.GetBytes(isString ? data!.GetValue<string>() : Serialize(data, indented: false));

            default:
                return Encoding.UTF8.GetBytes(isString ? data!.GetValue<string>() : Serialize(data, indented: Mode != FileWriteMode.Append));
        }
    }

    private static string Serialize(JsonNode? data, bool indented) =>
        data?.ToJsonString(new JsonSerializerOptions { WriteIndented = indented }) ?? "null";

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
