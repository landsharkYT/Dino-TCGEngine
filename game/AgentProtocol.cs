using System.Text.Json;
using System.Text.Json.Serialization;

public enum AgentPlayerId
{
    PlayerOne,
    PlayerTwo
}

public enum AgentDecisionKind
{
    OpeningHand,
    OpeningBottomCard,
    TurnAction,
    AttackerDeclaration,
    BlockerDeclaration,
    ResponsePriority,
    PendingCardChoice,
    PendingBiomeChoice
}

public enum AgentActionKind
{
    None = 0,
    KeepOpeningHand,
    RedrawOpeningHand,
    PutOpeningCardOnBottom,

    AdvancePhase,
    PlaceBiomass,
    TapBiomass,
    PlayDinosaurFromHand,
    PlayDinosaurFromBiomass,
    PlayUnearthedDinosaur,
    PlayPhenomenon,
    PlayAdaptation,
    MigrateDinosaur,
    DiscardCard,

    DeclareAttackers,
    DeclareBlocker,
    FinishBlockerDeclaration,
    ResolveCombat,

    // Preserve existing numeric action values.
    OpenResponseWindow = 22,
    PassPriority = 18,
    PlayInstant,
    SubmitPendingCardChoice,
    UseActivatedAbility,
    ClearProposedBlocks = 23,
    SubmitPendingBiomeChoice = 24
}

public enum AgentAttackAbilityKind
{
    Devastate,
    Grappler,
    Hunter
}

public enum AgentActivatedAbilityKind
{
    Archelon,
    Dilophosaurus,
    Corythosaurus,
    Maiasaura,
    Majungasaurus,
    Oviraptor,
    Repair,
    Runner,
    Scavenge
}

public sealed record AgentObservation
{
    public int SchemaVersion { get; init; } = 1;
    public AgentPlayerId Viewer { get; init; }
    public AgentDecisionKind Decision { get; init; }

    public GameInstance.GameStatus GameStatus { get; init; }
    public int TurnNumber { get; init; }
    public GameInstance.GamePhases Phase { get; init; }
    public GameInstance.CombatStep CombatStep { get; init; }

    public AgentPlayerId? ActivePlayer { get; init; }
    public AgentPlayerId? PriorityPlayer { get; init; }
    public bool ResponseWindowOpen { get; init; }
    public bool CombatStartPending { get; init; }

    public long? CurrentPhenomenonInstanceId { get; init; }

    public AgentPlayerObservation You { get; init; } = new AgentPlayerObservation();
    public AgentPlayerObservation Opponent { get; init; } = new AgentPlayerObservation();

    public IReadOnlyList<AgentCardObservation> CardsInPlay { get; init; } = Array.Empty<AgentCardObservation>();

    public AgentCombatObservation? Combat { get; init; }

    // Public effects are visible to both players, ordered with the next effect first.
    public IReadOnlyList<AgentPendingEffectObservation> PendingEffects { get; init; } = Array.Empty<AgentPendingEffectObservation>();

    public IReadOnlyList<PublicCardReveal> PublicCardReveals { get; init; } = Array.Empty<PublicCardReveal>();

    // Populate this only when the viewer is the player who must make the choice.
    public AgentPendingChoiceObservation? PendingCardChoice { get; init; }
    public AgentPendingBiomeChoiceObservation? PendingBiomeChoice { get; init; }
}

public sealed record AgentPlayerObservation
{
    public AgentPlayerId Player { get; init; }

    public int Health { get; init; }
    public int CurrentBiomass { get; init; }
    public bool PhenomenonBiomassBonusUsedThisTurn { get; init; }
    public bool PhenomenonBiomassBonusAvailableThisTurn { get; init; }

    public int HandCount { get; init; }
    public int DeckCount { get; init; }
    public int BiomassCount { get; init; }
    public int TarpitsCount { get; init; }
    public int ExileCount { get; init; }

    // For the opponent, leave HandCards empty and show only HandCount.
    public IReadOnlyList<AgentCardObservation> HandCards { get; init; } = Array.Empty<AgentCardObservation>();

    // For the opponent, include only face-up Biomass cards.
    public IReadOnlyList<AgentCardObservation> BiomassCards { get; init; } = Array.Empty<AgentCardObservation>();

    // Tarpits identities are public in the current game view.
    public IReadOnlyList<AgentCardObservation> TarpitsCards { get; init; } = Array.Empty<AgentCardObservation>();
}

public sealed record AgentCardObservation
{
    public long InstanceId { get; init; }
    public AgentPlayerId? Controller { get; init; }
    public string Name { get; init; } = string.Empty;
    public CardType CardType { get; init; }
    public string RulesText { get; init; } = string.Empty;
    public IReadOnlyList<string> AbilityKeys { get; init; } = Array.Empty<string>();

    public string Zone { get; init; } = string.Empty;
    public BiomeType? Biome { get; init; }

    public int PrintedBiomassCost { get; init; }
    public int CurrentBiomassCost { get; init; }
    public int? UnearthedPlayCost { get; init; }

    public int? CurrentHealth { get; init; }
    public int? MaximumHealth { get; init; }
    public int? CurrentAttack { get; init; }
    public int? CurrentDefense { get; init; }
    public int? CurrentSize { get; init; }
    public int? ArmorDamage { get; init; }

    public bool IsTapped { get; init; }
    public bool? IsFaceUp { get; init; }
    public int? BiomassProduction { get; init; }

    public string? SpeciesKey { get; init; }
    public int? TribeId { get; init; }

    public bool? IsBeached { get; init; }
    public bool? IsCamoBroken { get; init; }
    public bool? CanUseActivatedAbilitiesThisTurn { get; init; }
    public bool? CanAttackThisTurn { get; init; }
    public bool? CanPayTapCostThisTurn { get; init; }
    public bool? CanBlockThisTurn { get; init; }

    public IReadOnlyList<string> ActiveTraits { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AgentKeywordObservation> ActiveKeywords { get; init; } = Array.Empty<AgentKeywordObservation>();

    public IReadOnlyList<AgentCounterObservation> Counters { get; init; } = Array.Empty<AgentCounterObservation>();

    public IReadOnlyList<AgentCardSummary> AttachedCards { get; init; } = Array.Empty<AgentCardSummary>();

    public IReadOnlyList<AgentStatusObservation> Statuses { get; init; } = Array.Empty<AgentStatusObservation>();

    public IReadOnlyList<AgentModifierObservation> Modifiers { get; init; } = Array.Empty<AgentModifierObservation>();
}

public sealed record AgentKeywordObservation(string Name, int Level);

public sealed record AgentCounterObservation(string Name, int Amount);

public sealed record AgentCardSummary(long InstanceId, string Name, CardType CardType, string RulesText);

public sealed record AgentStatusObservation(string Code, string Description, int? UntilTurn);

public sealed record AgentModifierObservation(string Kind, string Name, int? Amount, long? SourceInstanceId, string? Duration, int? ExpiresAfterTurn);

public sealed record AgentCombatObservation
{
    public GameInstance.CombatStep Step { get; init; }

    public IReadOnlyList<AgentAttackerObservation> Attackers { get; init; } = Array.Empty<AgentAttackerObservation>();
}

public sealed record AgentAttackerObservation
{
    public long AttackerInstanceId { get; init; }
    public bool RemovedFromCombat { get; init; }
    public bool PunctureActive { get; init; }
    public long? HunterTargetInstanceId { get; init; }

    public IReadOnlyList<long> AssignedBlockerInstanceIds { get; init; } = Array.Empty<long>();
    public IReadOnlyList<long> ProposedBlockerInstanceIds { get; init; } = Array.Empty<long>();
    public IReadOnlyList<AgentDamageAssignmentObservation> LockedDamageAssignments { get; init; } = Array.Empty<AgentDamageAssignmentObservation>();
}

public sealed record AgentDamageAssignmentObservation(long SourceInstanceId, long TargetInstanceId, int Damage);

public sealed record AgentPendingEffectObservation
{
    public int StackPosition { get; init; }
    public AgentPlayerId? Controller { get; init; }

    public long? SourceInstanceId { get; init; }
    public string SourceName { get; init; } = string.Empty;
    public string SourceRulesText { get; init; } = string.Empty;

    public long? TargetInstanceId { get; init; }
    public string? TargetName { get; init; }

    public string Summary { get; init; } = string.Empty;
}

public sealed record AgentPendingChoiceObservation
{
    public string Prompt { get; init; } = string.Empty;
    public bool AllowsNoSelection { get; init; }

    public IReadOnlyList<AgentChoiceCardObservation> Cards { get; init; } = Array.Empty<AgentChoiceCardObservation>();
}

public sealed record AgentPendingBiomeChoiceObservation
{
    public string Prompt { get; init; } = string.Empty;
    public bool AllowsNoSelection { get; init; }
    public IReadOnlyList<BiomeType> SelectableBiomes { get; init; } = Array.Empty<BiomeType>();
}

public sealed record AgentChoiceCardObservation(long InstanceId, string Name, string RulesText, bool IsSelectable);

public sealed record AgentAction
{
    public AgentActionKind Type { get; init; }

    // Main card or ability source for this action.
    public long? CardInstanceId { get; init; }

    public long? TargetInstanceId { get; init; }
    public long? SelectedCardInstanceId { get; init; }
    public BiomeType? Biome { get; init; }

    public bool UsePhenomenonBiomassBonus { get; init; }

    // An empty list on DeclareAttackers means “declare no attackers.”
    public IReadOnlyList<AgentAttackDeclaration> Attackers { get; init; } = Array.Empty<AgentAttackDeclaration>();

    public long? AttackerInstanceId { get; init; }
    public long? BlockerInstanceId { get; init; }
    public long? GrapplerTargetInstanceId { get; init; }

    public IReadOnlyList<long> TenontosaurusSourceInstanceIds { get; init; } = Array.Empty<long>();

    public bool PayForTrilobite { get; init; }

    // Distinguishes "choose no migrations" from "no migration choice supplied".
    public bool MigrationChoicesProvided { get; init; }
    public IReadOnlyList<AgentMigrationChoice> MigrationChoices { get; init; } = Array.Empty<AgentMigrationChoice>();

    public AgentActivatedAbilityKind? ActivatedAbility { get; init; }
    public MaiasauraBenefit? MaiasauraBenefit { get; init; }
}

public sealed record AgentAttackDeclaration
{
    public long AttackerInstanceId { get; init; }

    public long? DevastateTargetInstanceId { get; init; }
    public long? GrapplerTargetInstanceId { get; init; }
    public long? HunterTargetInstanceId { get; init; }
}

public sealed record AgentMigrationChoice(long DinosaurInstanceId, BiomeType DestinationBiome);

public static class AgentProtocolJson
{
    public static JsonSerializerOptions CreateOptions()
    {
        JsonSerializerOptions options = new JsonSerializerOptions();
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));

        return options;
    }
}
