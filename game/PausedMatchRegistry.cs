using System.Collections.Concurrent;

public sealed record QueuedMatchResumeRequest(Guid MatchId, string PlayerOneExecutablePath, string PlayerTwoExecutablePath);

public sealed class PausedMatchRegistry
{
    private readonly ConcurrentDictionary<Guid, TaskCompletionSource<QueuedMatchResumeRequest>> _paused = new();

    public IReadOnlyList<Guid> GetPausedMatchIds()
    {
        return _paused.Keys.ToArray();
    }
    public bool TryResume(QueuedMatchResumeRequest request)
    {
        if (!_paused.TryGetValue(request.MatchId, out TaskCompletionSource<QueuedMatchResumeRequest>? waiting))
        {
            return false;
        }

        return waiting.TrySetResult(request);
    }
    public async Task<QueuedMatchResumeRequest> WaitForResumeAsync(Guid matchId, CancellationToken cancellationToken)
    {
        TaskCompletionSource<QueuedMatchResumeRequest> waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_paused.TryAdd(matchId, waiting))
        {
            throw new InvalidOperationException($"Match {matchId} is already paused.");
        }

        try
        {
            return await waiting.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            _paused.TryRemove(matchId, out _);
        }
    }
}
