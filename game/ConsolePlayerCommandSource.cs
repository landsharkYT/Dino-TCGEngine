public sealed class ConsolePlayerCommandSource : IPlayerCommandSource
{
    public string? GetCommand(string observation, string prompt)
    {
        Console.Write(observation);
        Console.WriteLine(prompt);
        return Console.ReadLine();
    }
    public void ReceiveFeedback(string message)
    {
        Console.WriteLine(message);
    }
}
