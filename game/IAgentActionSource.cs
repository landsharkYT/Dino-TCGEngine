using System.Threading;
using System.Threading.Tasks;

public enum AgentActionSourceStatus
{
    Action,
    EndOfInput,
    Quit,
    Disconnected,
    Failed
}

public sealed record AgentActionSourceResult(AgentActionSourceStatus Status, AgentAction? Action = null, string? Detail = null)
{
    public static AgentActionSourceResult FromAction(AgentAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return new AgentActionSourceResult(AgentActionSourceStatus.Action, action);
    }
    public static AgentActionSourceResult EndOfInput()
    {
        return new AgentActionSourceResult(AgentActionSourceStatus.EndOfInput);
    }
    public static AgentActionSourceResult Quit()
    {
        return new AgentActionSourceResult(AgentActionSourceStatus.Quit);
    }
    public static AgentActionSourceResult Disconnected(string detail)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(detail);
        return new AgentActionSourceResult(AgentActionSourceStatus.Disconnected, Detail: detail);
    }
    public static AgentActionSourceResult Failed(string detail)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(detail);
        return new AgentActionSourceResult(AgentActionSourceStatus.Failed, Detail: detail);
    }
}

public interface IAgentActionSource
{
    Task<AgentActionSourceResult> GetActionAsync(AgentObservation observation, CancellationToken cancellationToken);
    void ReceiveFeedback(string message);
}
