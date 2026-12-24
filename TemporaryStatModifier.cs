public enum TemporaryStat
{
    Attack,
    Defense,
    Size
}

public sealed record TemporaryStatModifier(TemporaryStat Stat, int Amount, int AppliedOnTurn, int ExpiresAfterTurn);