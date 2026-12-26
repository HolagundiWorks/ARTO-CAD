using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.UI.Dispatching;

namespace Arto.Cad;

/// <param name="Command">The agent's command-line program.</param>
/// <param name="Arguments">{mcpConfig} stands for the file that points the agent back at this drawing.</param>
public sealed record AgentSettings(bool Enabled, string Command, IReadOnlyList<string> Arguments)
{
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Arto CAD");
    public static string File => Path.Combine(Folder, "agent.json");

    // Claude Code in print mode, with its own tools off and only the drawing's tools allowed.
    private static readonly AgentSettings Default = new(false, "claude",
        ["-p", "--strict-mcp-config", "--mcp-config", "{mcpConfig}", "--tools", "", "--allowedTools", "mcp__artocad"]);

    public static AgentSettings Load()
    {
        try
        {
            var read = System.IO.File.Exists(File) ? JsonSerializer.Deserialize<AgentSettings>(System.IO.File.ReadAllText(File)) : null;
            return read is { Command: not null, Arguments: not null } ? read : Default;
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException) { return Default; }
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        System.IO.File.WriteAllText(File, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>The program's full path: as given, on PATH, or where Claude Code installs itself.</summary>
    public string? Resolve()
    {
        if (Path.IsPathRooted(Command)) return System.IO.File.Exists(Command) ? Command : null;
        var folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"));
        return folders.Where(Path.IsPathRooted)
            .SelectMany(f => new[] { ".exe", ".cmd" }.Select(x => Path.Combine(f, Command + x)))
            .FirstOrDefault(System.IO.File.Exists);
    }
}

/// <summary>
/// The two ends of the AI link: a pipe on this PC, for any MCP agent to work on the open drawing, and the command-line
/// agent that the command bar hands a sentence to. Nothing listens on the network.
/// </summary>
public sealed class Agent(Mcp mcp, DispatcherQueue dispatcher)
{
    public static readonly string PipeName = $"artocad-mcp-{Environment.UserName}";
    private Process? running;
    public bool Busy => running is not null;

    public static string ClientConfig => JsonSerializer.Serialize(new
    {
        mcpServers = new { artocad = new { command = Environment.ProcessPath, args = new[] { "--mcp" } } }
    }, new JsonSerializerOptions { WriteIndented = true });

    /// <summary>Serves the pipe until the window closes. False when another ARTO CAD window already serves it.</summary>
    public bool Listen()
    {
        NamedPipeServerStream first;
        try { first = Create(true); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return false; }
        _ = Accept(first);
        return true;
    }

    private static NamedPipeServerStream Create(bool first) => new(PipeName, PipeDirection.InOut, 4, PipeTransmissionMode.Byte,
        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | (first ? PipeOptions.FirstPipeInstance : PipeOptions.None));

    private async Task Accept(NamedPipeServerStream pipe)
    {
        while (true)
        {
            await pipe.WaitForConnectionAsync().ConfigureAwait(false);
            _ = Serve(pipe);
            while (true)
            {
                try { pipe = Create(false); break; }
                // All instances are taken; wait for one to close.
                catch (IOException) { await Task.Delay(1000).ConfigureAwait(false); }
            }
        }
    }

    private async Task Serve(NamedPipeServerStream pipe)
    {
        var utf8 = new UTF8Encoding(false);
        try
        {
            await using (pipe.ConfigureAwait(false))
            {
                using var reader = new StreamReader(pipe, utf8, false, 4096, leaveOpen: true);
                var writer = new StreamWriter(pipe, utf8, 4096, leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
                while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line)
                {
                    if (line.Length > 1_000_000 || Parse(line) is not { } request) continue;
                    // The drawing belongs to the window's thread.
                    var done = new TaskCompletionSource<JsonObject?>();
                    dispatcher.TryEnqueue(() =>
                    {
                        try { done.SetResult(mcp.Handle(request)); }
                        catch (Exception exception) { done.SetException(exception); }
                    });
                    if (await done.Task.ConfigureAwait(false) is { } reply) await writer.WriteLineAsync(reply.ToJsonString()).ConfigureAwait(false);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException) { }
    }

    private static JsonObject? Parse(string line)
    {
        try { return JsonNode.Parse(line) as JsonObject; }
        catch (JsonException) { return null; }
    }

    /// <summary>Hands a sentence to the agent and returns what it says when it has finished.</summary>
    public async Task<string> Ask(AgentSettings settings, string sentence)
    {
        var program = settings.Resolve()
            ?? throw new InvalidOperationException($"\"{settings.Command}\" was not found. Install Claude Code, or edit {AgentSettings.File}.");
        var work = Path.Combine(AgentSettings.Folder, "agent");
        Directory.CreateDirectory(work);
        var config = Path.Combine(work, "mcp.json");
        await File.WriteAllTextAsync(config, ClientConfig);
        var start = new ProcessStartInfo(program)
        {
            WorkingDirectory = work, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in settings.Arguments) start.ArgumentList.Add(argument.Replace("{mcpConfig}", config));
        using var process = Process.Start(start) ?? throw new InvalidOperationException("The agent did not start.");
        running = process;
        try
        {
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            await process.StandardInput.WriteAsync("Work on the open ARTO CAD drawing through the artocad tools. Request: " + sentence);
            process.StandardInput.Close();
            using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(5));
            try { await process.WaitForExitAsync(limit.Token); }
            catch (OperationCanceledException)
            {
                Stop();
                throw new InvalidOperationException("The agent took more than five minutes and was stopped.");
            }
            var text = (await output).Trim();
            return process.ExitCode == 0 ? text : $"The agent stopped with an error. {(await errors).Trim()} {text}".Trim();
        }
        finally { running = null; }
    }

    public void Stop()
    {
        try { running?.Kill(entireProcessTree: true); }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception) { }
    }
}
