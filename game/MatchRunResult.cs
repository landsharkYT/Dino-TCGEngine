public enum MatchRunOutcome
{
    PlayerOneWon,
    PlayerTwoWon,
    Draw,
    Interrupted,
    Failed,
    Disconnected
}

public sealed record MatchRunResult(MatchRunOutcome Outcome, string? Detail = null);
