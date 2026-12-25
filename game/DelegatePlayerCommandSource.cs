public sealed class DelegatePlayerCommandSource : IPlayerCommandSource
{
    private readonly Func<string, string, string?> _getCommand;
    private readonly Action<string> _receiveFeedback;

    public DelegatePlayerCommandSource(Func<string, string, string?> getCommand, Action<string> receiveFeedback)
    {
        ArgumentNullException.ThrowIfNull(getCommand);
        ArgumentNullException.ThrowIfNull(receiveFeedback);
        _getCommand = getCommand;
        _receiveFeedback = receiveFeedback;
    }
    public string? GetCommand(string observation, string prompt)
    {
        return _getCommand(observation, prompt);
    }
    public void ReceiveFeedback(string message)
    {
        _receiveFeedback(message);
    }
}
