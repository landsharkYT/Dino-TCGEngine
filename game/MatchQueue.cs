public sealed record QueuedAgent(string AgentId, string DeckPath, string ExecutablePath);

public sealed record QueuedMatch(Guid MatchId, QueuedAgent PlayerOne, QueuedAgent PlayerTwo);

public sealed class MatchQueue
{
    private readonly object _lock = new object();
    private readonly Queue<QueuedAgent> _waiting = new Queue<QueuedAgent>();
    private readonly HashSet<string> _reservedAgentIds = new HashSet<string>(StringComparer.Ordinal);

    public bool TryJoin(QueuedAgent agent, out QueuedMatch? match)
    {
        ArgumentNullException.ThrowIfNull(agent);
        ArgumentException.ThrowIfNullOrWhiteSpace(agent.AgentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(agent.DeckPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(agent.ExecutablePath);
        lock (_lock)
        {
            match = null;
            if (!_reservedAgentIds.Add(agent.AgentId))
            {
                return false;
            }
            if (_waiting.Count == 0)
            {
                _waiting.Enqueue(agent);
                return true;
            }
            QueuedAgent first = _waiting.Dequeue();
            match = new QueuedMatch(Guid.NewGuid(), first, agent);
            return true;
        }
    }
    public void Complete(QueuedMatch match)
    {
        ArgumentNullException.ThrowIfNull(match);
        lock (_lock)
        {
            _reservedAgentIds.Remove(match.PlayerOne.AgentId);
            _reservedAgentIds.Remove(match.PlayerTwo.AgentId);
        }
    }
}
