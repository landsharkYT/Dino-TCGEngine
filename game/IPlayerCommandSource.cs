public interface IPlayerCommandSource
{
    string? GetCommand(string observation, string prompt);
    void ReceiveFeedback(string message);
}
