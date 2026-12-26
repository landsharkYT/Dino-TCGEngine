internal static class MatchResultPrinter
{
    public static void Print(MatchRunResult result, TextWriter output)
    {
        string? message = result.Outcome switch
        {
            MatchRunOutcome.PlayerOneWon => "Player 1 wins.",
            MatchRunOutcome.PlayerTwoWon => "Player 2 wins.",
            MatchRunOutcome.Draw => "The game ended in a draw.",
            MatchRunOutcome.Interrupted => result.Detail,
            MatchRunOutcome.Disconnected => result.Detail ?? "A player disconnected.",
            MatchRunOutcome.Failed => result.Detail ?? "Match failed.",
            _ => throw new ArgumentOutOfRangeException(nameof(result))
        };
        if (message != null)
        {
            output.WriteLine(message);
        }
    }
}
