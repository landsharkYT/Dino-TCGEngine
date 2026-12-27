using System.Net.Sockets;
using System.Text;
using System.Text.Json;

public sealed record QueuedMatchResult(Guid MatchId, string PlayerOneAgentId, string PlayerTwoAgentId, MatchRunOutcome Outcome, string? Detail);

public sealed class AgentQueueServer
{
    private readonly string _socketPath;
    private readonly string _catalogPath;
    private readonly string _resultsPath;
    private readonly string? _mappingsPath;
    private readonly MatchQueue _queue = new MatchQueue();
    private readonly object _resultsLock = new object();
    private readonly JsonSerializerOptions _jsonOptions = AgentProtocolJson.CreateOptions();

    public AgentQueueServer(string socketPath, string catalogPath, string resultsPath, string? mappingsPath)
    {
        _socketPath = Path.GetFullPath(socketPath);
        _catalogPath = Path.GetFullPath(catalogPath);
        _resultsPath = Path.GetFullPath(resultsPath);
        if (mappingsPath != null)
        {
            _mappingsPath = Path.GetFullPath(mappingsPath);
        }
    }
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("The agent queue requires a Unix socket.");
        }
        if (File.Exists(_socketPath))
        {
            throw new IOException($"Socket path already exists: {_socketPath}");
        }
        List<Task> runningMatches = new List<Task>();
        Socket listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        bool socketBound = false;
        try
        {
            listener.Bind(new UnixDomainSocketEndPoint(_socketPath));
            socketBound = true;
            File.SetUnixFileMode(_socketPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            listener.Listen(32);
            Console.Error.WriteLine($"Agent queue listening at {_socketPath}");
            while (!cancellationToken.IsCancellationRequested)
            {
                using Socket client = await listener.AcceptAsync(cancellationToken);
                try
                {
                    QueuedMatch? match = await ReceiveRegistrationAsync(client, cancellationToken);
                    if (match != null)
                    {
                        runningMatches.Add(Task.Run(() => RunMatchAsync(match, cancellationToken)));
                        runningMatches.RemoveAll(task => task.IsCompletedSuccessfully);
                    }
                }
                catch (IOException exception)
                {
                    Console.Error.WriteLine($"Agent registration failed: {exception.Message}");
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            listener.Dispose();
            if (socketBound)
            {
                File.Delete(_socketPath);
            }
            await Task.WhenAll(runningMatches);
        }
    }
    private async Task<QueuedMatch?> ReceiveRegistrationAsync(Socket client, CancellationToken cancellationToken)
    {
        using NetworkStream stream = new NetworkStream(client, ownsSocket: false);
        using StreamReader reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        string? line = await reader.ReadLineAsync(cancellationToken);
        QueuedAgent? agent;
        try
        {
            agent = JsonSerializer.Deserialize<QueuedAgent>(line ?? string.Empty, _jsonOptions);
        }
        catch (JsonException)
        {
            await WriteReplyAsync(stream, new { status = "error", message = "Invalid registration JSON." });
            return null;
        }
        if (agent == null || string.IsNullOrWhiteSpace(agent.AgentId) || string.IsNullOrWhiteSpace(agent.DeckPath) || string.IsNullOrWhiteSpace(agent.ExecutablePath))
        {
            await WriteReplyAsync(stream, new { status = "error", message = "Registration fields are required." });
            return null;
        }
        if (!File.Exists(agent.DeckPath) || !File.Exists(agent.ExecutablePath))
        {
            await WriteReplyAsync(stream, new { status = "error", message = "Deck or agent executable was not found." });
            return null;
        }
        if (!_queue.TryJoin(agent, out QueuedMatch? match))
        {
            await WriteReplyAsync(stream, new { status = "error", message = "Agent ID is already queued or playing." });
            return null;
        }
        if (match == null)
        {
            await WriteReplyAsync(stream, new { status = "queued", message = (string?)null });
            return null;
        }
        await WriteReplyAsync(stream, new { status = "paired", matchId = match.MatchId });
        return match;
    }
    private async Task WriteReplyAsync<T>(NetworkStream stream, T reply)
    {
        string line = JsonSerializer.Serialize(reply, _jsonOptions) + "\n";
        try
        {
            await stream.WriteAsync(Encoding.UTF8.GetBytes(line));
        }
        catch (IOException exception)
        {
            Console.Error.WriteLine($"Could not reply to agent registration: {exception.Message}");
        }
    }
    private async Task RunMatchAsync(QueuedMatch match, CancellationToken cancellationToken)
    {
        MatchRunResult result;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using ProcessAgentActionSource first = new ProcessAgentActionSource(match.PlayerOne.ExecutablePath);
            await using ProcessAgentActionSource second = new ProcessAgentActionSource(match.PlayerTwo.ExecutablePath);
            HeadlessMatchHost host = new HeadlessMatchHost(first, second);
            result = await host.RunFromFilesAsync(_catalogPath, match.PlayerOne.DeckPath, match.PlayerTwo.DeckPath, _mappingsPath, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            result = new MatchRunResult(MatchRunOutcome.Interrupted, "Match was cancelled.");
        }
        catch (Exception exception)
        {
            result = new MatchRunResult(MatchRunOutcome.Failed, exception.Message);
        }
        finally
        {
            _queue.Complete(match);
        }
        QueuedMatchResult recorded = new QueuedMatchResult(match.MatchId, match.PlayerOne.AgentId, match.PlayerTwo.AgentId, result.Outcome, result.Detail);
        string line = JsonSerializer.Serialize(recorded, _jsonOptions);
        lock (_resultsLock)
        {
            File.AppendAllText(_resultsPath, line + Environment.NewLine);
        }
        Console.Error.WriteLine($"Match {match.MatchId}: {result.Outcome}");
    }
}
