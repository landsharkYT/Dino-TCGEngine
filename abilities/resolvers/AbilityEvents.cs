public abstract record AbilityEvent
{
    public CardInstance? Source {get; init;}
    public PlayerState? Controller {get; init;}
}

public sealed record CardEnteredPlayEvent : AbilityEvent
{
    public BiomeType Biome { get; init; }
    public CardInstance? Target {get; init; }
}

public sealed record CardMigratedEvent : AbilityEvent
{
    public BiomeType PreviousBiome { get; init; }
    public BiomeType NewBiome { get; init; }
}

public sealed record AttackDeclaredEvent : AbilityEvent
{
    public CombatState Combat { get; init; } = null!;
}

public sealed record BlockDeclaredEvent : AbilityEvent
{
    public CardInstance Attacker { get; init; } = null!;
    public CardInstance Blocker { get; init; } = null!;
    public CombatState Combat { get; init; } = null!;
}

public sealed record CombatDamageDealtEvent : AbilityEvent
{
    public CardInstance Target { get; init; } = null!;
    public PlayerState? TargetController { get; init; }
    public int Damage { get; init; }
    public bool ReducedHealth { get; init; }
    public CombatState Combat { get; init; } = null!;
}

public sealed record CardSentToTarpitsEvent : AbilityEvent
{
    public CardInstance? CombatSource { get; init; }
    public bool EnteredTarpits { get; init; }

}

public sealed record UpkeepStartedEvent : AbilityEvent
{
}

public sealed record CleanupStartedEvent : AbilityEvent
{
}
