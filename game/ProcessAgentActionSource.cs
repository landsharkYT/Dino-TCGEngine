using System.Diagnostics;
using System.Text.Json;

public sealed record AgentProcessRequest(AgentObservation Observation, string? Feedback);

public sealed class ProcessAgentActionSource : IAgentActionSource, IAsyncDisposable
{
    private readonly Process _process;
    private readonly JsonSerializerOptions _jsonOptions;
    private string? _feedback;

    public ProcessAgentActionSource(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        ProcessStartInfo startInfo = new ProcessStartInfo(executablePath)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        };
        _process = Process.Start(startInfo) ?? throw new InvalidOperationException($"Could not start agent process: {executablePath}");
        _jsonOptions = AgentProtocolJson.CreateOptions();
    }
    public async Task<AgentActionSourceResult> GetActionAsync(AgentObservation observation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(observation);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            AgentProcessRequest request = new AgentProcessRequest(observation, _feedback);
            string requestLine = JsonSerializer.Serialize(request, _jsonOptions);
            await _process.StandardInput.WriteLineAsync(requestLine.AsMemory(), cancellationToken);
            await _process.StandardInput.FlushAsync(cancellationToken);
            _feedback = null;
            string? responseLine = await _process.StandardOutput.ReadLineAsync(cancellationToken);
            if (responseLine == null)
            {
                return AgentActionSourceResult.Disconnected("The agent process closed its output.");
            }
            AgentAction? action = JsonSerializer.Deserialize<AgentAction>(responseLine, _jsonOptions);
            if (action == null)
            {
                return AgentActionSourceResult.Failed("The agent returned a null action.");
            }
            return AgentActionSourceResult.FromAction(action);
        }
        catch (OperationCanceledException)
        {
            StopProcess();
            throw;
        }
        catch (JsonException exception)
        {
            return AgentActionSourceResult.Failed($"The agent returned invalid JSON: {exception.Message}");
        }
        catch (IOException exception)
        {
            return AgentActionSourceResult.Disconnected($"Agent communication failed: {exception.Message}");
        }
        catch (InvalidOperationException exception)
        {
            return AgentActionSourceResult.Disconnected($"Agent process stopped: {exception.Message}");
        }
    }
    public void ReceiveFeedback(string message)
    {
        _feedback = message;
    }
    public async ValueTask DisposeAsync()
    {
        StopProcess();
        try
        {
            await _process.WaitForExitAsync();
        }
        finally
        {
            _process.Dispose();
        }
    }
    private void StopProcess()
    {
        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
        }
    }
}
