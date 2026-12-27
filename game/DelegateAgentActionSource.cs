using System;
using System.Threading;
using System.Threading.Tasks;

public sealed class DelegateAgentActionSource : IAgentActionSource
{
    private readonly Func<AgentObservation, CancellationToken, Task<AgentActionSourceResult>> _getAction;
    private readonly Action<string> _receiveFeedback;

    public DelegateAgentActionSource(Func<AgentObservation, AgentActionSourceResult> getAction, Action<string> receiveFeedback)
    {
        ArgumentNullException.ThrowIfNull(getAction);
        ArgumentNullException.ThrowIfNull(receiveFeedback);
        _getAction = (observation, cancellationToken) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(getAction(observation));
        };
        _receiveFeedback = receiveFeedback;
    }
    public DelegateAgentActionSource(Func<AgentObservation, CancellationToken, Task<AgentActionSourceResult>> getAction, Action<string> receiveFeedback)
    {
        ArgumentNullException.ThrowIfNull(getAction);
        ArgumentNullException.ThrowIfNull(receiveFeedback);
        _getAction = getAction;
        _receiveFeedback = receiveFeedback;
    }
    public Task<AgentActionSourceResult> GetActionAsync(AgentObservation observation, CancellationToken cancellationToken)
    {
        return _getAction(observation, cancellationToken);
    }
    public void ReceiveFeedback(string message)
    {
        _receiveFeedback(message);
    }
}
