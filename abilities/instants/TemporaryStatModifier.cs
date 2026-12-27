public enum TemporaryStat
{
    Attack,
    Defense,
    Size,
    MaxHealth
}

public enum TemporaryStatModifierDuration
{
    EndOfTurn,
    EndOfCombatPhase,
    StartOfTurn
}

public enum TemporaryStatModifierOperation
{
    Add,
    Set
}

public sealed record TemporaryStatModifier(TemporaryStat Stat, int Amount, int AppliedOnTurn, TemporaryStatModifierDuration Duration, int? ExpiresAfterTurn, TemporaryStatModifierOperation Operation = TemporaryStatModifierOperation.Add, bool IsNegativeChange = false, long? SourceInstanceID = null);
