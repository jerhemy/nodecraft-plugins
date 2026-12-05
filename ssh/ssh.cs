// Nodecraft plugin: SSH Command. The server builds this file itself (a .NET 10 file-based app) and loads it.
// Its NuGet packages must be approved on the Plugins page first. To change it, edit and save: the server
// rebuilds it in the background, and a restart loads the new build.
#:package Nodecraft.Abstractions@0.1.0
#:package SSH.NET@2026.0.0
#:property Title=SSH Command
#:property Version=0.1.0
#:property Description=Runs shell commands on remote machines over SSH.
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Nodecraft.Abstractions;
using Microsoft.Extensions.Logging;
using Renci.SshNet;
using Renci.SshNet.Common;

namespace Nodecraft.Nodes.Ssh;

/// <summary>How the command's standard output becomes the result's <c>data</c> field.</summary>
public enum SshOutputFormat
{
    /// <summary>The output as text, without the trailing newline.</summary>
    Text,

    /// <summary>A list with one string per line.</summary>
    Lines,

    /// <summary>The output parsed as JSON (e.g. from <c>jq</c> or a script that prints JSON).</summary>
    Json,
}

/// <summary>
/// The <c>ssh.login</c> credential. Set a private key (PEM or OpenSSH text, usually <c>"file:~/.ssh/id_ed25519"</c>
/// in credentials.json), a password, or both.
/// </summary>
[CredentialType("ssh.login", "SSH login", Description = "A username with a private key, a password, or both.")]
public sealed class SshLogin
{
    [CredentialField("Username", Required = true)]
    public string? Username { get; init; }

    [CredentialField("Password", Secret = true, Description = "Leave empty to log in with the private key only.")]
    public string? Password { get; init; }

    [CredentialField("Private key", Secret = true, Multiline = true,
        Description = "OpenSSH or PEM private key text, e.g. the contents of ~/.ssh/id_ed25519.")]
    public string? PrivateKey { get; init; }

    [CredentialField("Key passphrase", Secret = true, Description = "Only if the private key is encrypted.")]
    public string? Passphrase { get; init; }
}

/// <summary>What one command run returned.</summary>
public sealed record SshResult(
    string Host,
    int Port,
    string Username,
    string Command,
    int ExitCode,
    string Stdout,
    string Stderr,
    JsonNode? Data,
    double DurationMs);

[Node("ssh.command", "SSH Command", Category = "Network", Icon = "terminal", Idempotent = false,
      Description = "Runs a shell command on a machine over SSH and returns its output.")]
public sealed partial class SshCommandNode : NodeBase, IDisposable
{
    private static readonly string[] DefaultKeys = ["id_ed25519", "id_ecdsa", "id_rsa"];

    // One connection per host and user for the whole node execution (all items).
    private readonly Dictionary<string, SshClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    [Input("Host", Required = true, Description = "Hostname or IP address, optionally with :port.")]
    public partial string Host { get; set; }

    [Input("Command", Required = true, Description = "Runs in the user's login shell, e.g. 'uptime' or 'df -h /'."), Editor(EditorKind.Multiline)]
    public partial string Command { get; set; }

    [Input("Username", Description = "Overrides the credential's username.")]
    public partial string? Username { get; set; }

    [Parameter("Port", Description = "Used when the host doesn't include one.")]
    public int Port { get; set; } = 22;

    [Parameter("Timeout (seconds)", Description = "For connecting and for the command itself.")]
    public int TimeoutSeconds { get; set; } = 60;

    [Parameter("Output format", Description = "How standard output becomes the result's data field.")]
    public SshOutputFormat OutputFormat { get; set; } = SshOutputFormat.Text;

    [Parameter("Fail on non-zero exit", Description = "When off, a failing command still produces a result with its exit code.")]
    public bool FailOnError { get; set; } = true;

    [Parameter("Host key fingerprint", Description = "Require this SHA256 fingerprint, e.g. 'SHA256:AbC…'. Empty accepts any key and logs it, so you can pin it.")]
    public string? HostKey { get; set; }

    [Credential("ssh.login")]
    public SshLogin? Login { get; set; }

    [Output("Result")]
    public partial SshResult Result { get; set; }

    public override async ValueTask ExecuteAsync(INodeContext context, CancellationToken cancellationToken)
    {
        var (host, port) = ParseHost(Host, Port);
        var user = !string.IsNullOrWhiteSpace(Username) ? Username.Trim()
            : !string.IsNullOrWhiteSpace(Login?.Username) ? Login.Username.Trim()
            : throw new NodeExecutionException("Set a username: the Username input or the ssh.login credential's 'username'.") { Port = "username" };
        var timeout = TimeSpan.FromSeconds(Math.Clamp(TimeoutSeconds, 1, 24 * 3600));

        var client = await ConnectAsync(context.Logger, host, port, user, timeout, cancellationToken);

        context.Logger.LogInformation("{User}@{Host}:{Port} $ {Command}", user, host, port, Shorten(Command, 300));
        var clock = Stopwatch.StartNew();
        using var command = client.CreateCommand(Command);
        command.CommandTimeout = timeout;
        try
        {
            await command.ExecuteAsync(cancellationToken);
        }
        catch (SshOperationTimeoutException)
        {
            throw new NodeExecutionException($"The command didn't finish within {timeout.TotalSeconds:0} s on {host}.") { Retryable = true };
        }
        catch (SshConnectionException e)
        {
            Forget(host, port, user);
            throw new NodeExecutionException($"The connection to {host} dropped: {e.Message}", e) { Retryable = true };
        }

        var exit = command.ExitStatus ?? -1;
        var stdout = command.Result ?? "";
        var stderr = command.Error ?? "";
        context.Logger.Log(exit == 0 ? LogLevel.Information : LogLevel.Warning,
            "Exit code {Exit} in {Elapsed:0} ms; {Out} chars of output, {Err} chars of error output",
            exit, clock.Elapsed.TotalMilliseconds, stdout.Length, stderr.Length);
        foreach (var line in stderr.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(5))
        {
            context.Logger.LogWarning("stderr: {Line}", Shorten(line, 300));
        }

        if (exit != 0 && FailOnError)
        {
            var reason = stderr.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
            throw new NodeExecutionException($"'{Shorten(Command, 60)}' exited with code {exit} on {host}{(reason is null ? "." : $": {Shorten(reason, 200)}")}");
        }

        Result = new SshResult(host, port, user, Command, exit, stdout, stderr, Parse(stdout), Math.Round(clock.Elapsed.TotalMilliseconds, 1));
    }

    public void Dispose()
    {
        foreach (var client in _clients.Values)
        {
            try
            {
                if (client.IsConnected)
                {
                    client.Disconnect();
                }
            }
            catch (Exception)
            {
                // Best effort: the connection is going away either way.
            }

            client.Dispose();
        }

        _clients.Clear();
    }

    private async Task<SshClient> ConnectAsync(ILogger logger, string host, int port, string user, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var key = $"{user}@{host}:{port}";
        if (_clients.TryGetValue(key, out var existing) && existing.IsConnected)
        {
            return existing;
        }

        var methods = AuthenticationMethods(logger, user);
        var connection = new ConnectionInfo(host, port, user, methods)
        {
            Timeout = timeout < TimeSpan.FromSeconds(30) ? timeout : TimeSpan.FromSeconds(30),
        };

        var client = new SshClient(connection);
        string? fingerprint = null;
        var expected = Normalize(HostKey);
        client.HostKeyReceived += (_, e) =>
        {
            fingerprint = "SHA256:" + e.FingerPrintSHA256.TrimEnd('=');
            e.CanTrust = expected is null || string.Equals(Normalize(fingerprint), expected, StringComparison.Ordinal);
        };

        try
        {
            await client.ConnectAsync(cancellationToken);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            client.Dispose();
            throw Describe(e, host, port, user, fingerprint, expected);
        }

        if (expected is null)
        {
            logger.LogInformation("Connected to {Host}:{Port}. Host key {Fingerprint} accepted without checking; set 'Host key fingerprint' to pin it.", host, port, fingerprint);
        }
        else
        {
            logger.LogDebug("Connected to {Host}:{Port}; host key {Fingerprint} matches.", host, port, fingerprint);
        }

        _clients[key] = client;
        return client;
    }

    private AuthenticationMethod[] AuthenticationMethods(ILogger logger, string user)
    {
        var methods = new List<AuthenticationMethod>();
        if (!string.IsNullOrWhiteSpace(Login?.PrivateKey))
        {
            try
            {
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Login.PrivateKey.Trim() + "\n"));
                var keyFile = string.IsNullOrEmpty(Login.Passphrase) ? new PrivateKeyFile(stream) : new PrivateKeyFile(stream, Login.Passphrase);
                methods.Add(new PrivateKeyAuthenticationMethod(user, keyFile));
            }
            catch (Exception e) when (e is SshException or ArgumentException or InvalidOperationException)
            {
                throw new NodeExecutionException($"The ssh.login credential's private key can't be read: {e.Message}");
            }
        }

        if (!string.IsNullOrEmpty(Login?.Password))
        {
            methods.Add(new PasswordAuthenticationMethod(user, Login.Password));
        }

        if (methods.Count > 0)
        {
            return [.. methods];
        }

        // No credential: try the server account's own keys, like the ssh command line does.
        var folder = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh");
        var keys = new List<IPrivateKeySource>();
        foreach (var name in DefaultKeys)
        {
            var path = Path.Join(folder, name);
            if (!File.Exists(path))
            {
                continue;
            }

            try
            {
                keys.Add(new PrivateKeyFile(path));
                logger.LogDebug("Trying key {Key}", path);
            }
            catch (Exception e) when (e is SshException or ArgumentException or InvalidOperationException)
            {
                logger.LogDebug("Skipping key {Key}: {Reason}", path, e.Message);
            }
        }

        return keys.Count > 0
            ? [new PrivateKeyAuthenticationMethod(user, [.. keys])]
            : throw new NodeExecutionException(
                $"No way to log in: set an ssh.login credential (privateKey or password), or add an unencrypted key to {folder}.");
    }

    private static NodeExecutionException Describe(Exception e, string host, int port, string user, string? fingerprint, string? expected) => e switch
    {
        SshConnectionException when expected is not null && fingerprint is not null && Normalize(fingerprint) != expected =>
            new($"{host} presented host key {fingerprint}, not the expected SHA256:{expected}. If the machine was rebuilt, update the fingerprint.", e),
        SshAuthenticationException =>
            new($"{user}@{host} rejected the login: {e.Message}", e),
        SocketException s =>
            new($"Couldn't connect to {host}:{port}: {s.Message}", e) { Retryable = true },
        SshOperationTimeoutException =>
            new($"Timed out connecting to {host}:{port}.", e) { Retryable = true },
        _ => new($"SSH to {host}:{port} failed: {e.Message}", e) { Retryable = e is SshConnectionException },
    };

    private void Forget(string host, int port, string user)
    {
        if (_clients.Remove($"{user}@{host}:{port}", out var client))
        {
            client.Dispose();
        }
    }

    private JsonNode? Parse(string stdout)
    {
        var text = stdout.TrimEnd('\r', '\n');
        switch (OutputFormat)
        {
            case SshOutputFormat.Lines:
                return new JsonArray(text.Length == 0
                    ? []
                    : text.Split('\n').Select(l => (JsonNode?)JsonValue.Create(l.TrimEnd('\r'))).ToArray());
            case SshOutputFormat.Json:
                try
                {
                    return text.Length == 0 ? null : JsonNode.Parse(text);
                }
                catch (JsonException e)
                {
                    throw new NodeExecutionException($"The output isn't valid JSON ({e.Message}). Output starts with: {Shorten(text, 120)}");
                }

            default:
                return JsonValue.Create(text);
        }
    }

    internal static (string Host, int Port) ParseHost(string value, int defaultPort)
    {
        var host = value.Trim();
        if (host.Length == 0)
        {
            throw new NodeExecutionException("Host is empty.") { Port = "host" };
        }

        // "pi4:2222" and "[fe80::1]:2222" carry a port; a bare IPv6 address doesn't.
        if (host.StartsWith('[') && host.IndexOf(']') is var end and > 0)
        {
            var port = host.Length > end + 2 && host[end + 1] == ':' && int.TryParse(host[(end + 2)..], out var p) ? p : defaultPort;
            return (host[1..end], port);
        }

        var colon = host.LastIndexOf(':');
        if (colon > 0 && host.IndexOf(':') == colon && int.TryParse(host[(colon + 1)..], out var explicitPort))
        {
            return (host[..colon], explicitPort);
        }

        return (host, defaultPort);
    }

    private static string? Normalize(string? fingerprint)
    {
        if (string.IsNullOrWhiteSpace(fingerprint))
        {
            return null;
        }

        var value = fingerprint.Trim();
        if (value.StartsWith("SHA256:", StringComparison.OrdinalIgnoreCase))
        {
            value = value[7..];
        }

        return value.TrimEnd('=');
    }

    private static string Shorten(string text, int max)
    {
        var single = text.ReplaceLineEndings(" ⏎ ");
        return single.Length <= max ? single : single[..(max - 1)] + "…";
    }
}
