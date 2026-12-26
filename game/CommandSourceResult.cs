public enum CommandSourceStatus
{
    Command,
    EndOfInput,
    Quit,
    Disconnected,
    Failed
}

public sealed record CommandSourceResult(CommandSourceStatus Status, string? Command = null, string? Detail = null)
{
    public static CommandSourceResult FromCommand(string command)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command);
        return new CommandSourceResult(CommandSourceStatus.Command, command);
    }
    public static CommandSourceResult EndOfInput()
    {
        return new CommandSourceResult(CommandSourceStatus.EndOfInput);
    }
    public static CommandSourceResult Quit()
    {
        return new CommandSourceResult(CommandSourceStatus.Quit);
    }
    public static CommandSourceResult Disconnected(string detail)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(detail);
        return new CommandSourceResult(CommandSourceStatus.Disconnected, Detail: detail);
    }
    public static CommandSourceResult Failed(string detail)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(detail);
        return new CommandSourceResult(CommandSourceStatus.Failed, Detail: detail);
    }
}
