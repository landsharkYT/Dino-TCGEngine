using System;
using System.Threading;
using System.Threading.Tasks;

public sealed class DelegatePlayerCommandSource : IPlayerCommandSource
{
    private readonly Func<string, string, CancellationToken, Task<CommandSourceResult>> _getCommand;
    private readonly Action<string> _receiveFeedback;

    public DelegatePlayerCommandSource(Func<string, string, CommandSourceResult> getCommand, Action<string> receiveFeedback)
    {
        ArgumentNullException.ThrowIfNull(getCommand);
        ArgumentNullException.ThrowIfNull(receiveFeedback);
        _getCommand = (observation, prompt, cancellationToken) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(getCommand(observation, prompt));
        };
        _receiveFeedback = receiveFeedback;
    }
    public DelegatePlayerCommandSource(Func<string, string, CancellationToken, Task<CommandSourceResult>> getCommand, Action<string> receiveFeedback)
    {
        ArgumentNullException.ThrowIfNull(getCommand);
        ArgumentNullException.ThrowIfNull(receiveFeedback);
        _getCommand = getCommand;
        _receiveFeedback = receiveFeedback;
    }
    public Task<CommandSourceResult> GetCommandAsync(string observation, string prompt, CancellationToken cancellationToken)
    {
        return _getCommand(observation, prompt, cancellationToken);
    }
    public void ReceiveFeedback(string message)
    {
        _receiveFeedback(message);
    }
}
