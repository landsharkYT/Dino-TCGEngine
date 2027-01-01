public sealed record AdaptationStatBonus(TemporaryStat Stat, int Amount);
public sealed record AdaptationPassiveDefinition(IReadOnlyList<AdaptationStatBonus> StatBonuses, IReadOnlyList<string> GrantedTraits, IReadOnlyList<KeywordType> GrantedKeywords, bool GrantsFreeMigrationOncePerTurn = false, int MaxHealthBonus = 0);
public static class BuiltInAdaptationEffectRegistry
{
    private static readonly Dictionary<string, AdaptationPassiveDefinition> PassiveEffects = new(StringComparer.OrdinalIgnoreCase)
        {
            ["alpha-effect"] = new(StatBonuses: [new(TemporaryStat.Attack, 2)], GrantedTraits: [], GrantedKeywords: [Keywords.Apex]),
            ["venom-glands-effect"] = new(StatBonuses: [], GrantedTraits: [], GrantedKeywords: [Keywords.Venomous]),
            ["osteoderm-armor-effect"] = new(StatBonuses: [new(TemporaryStat.Defense, 3)], GrantedTraits: [], GrantedKeywords: [Keywords.ThickHide]),
            ["feathered-coat-effect"] = new(StatBonuses: [], GrantedTraits: [Traits.Endotherm], GrantedKeywords: []),
            ["insular-dwarfism-effect"] = new(StatBonuses: [new(TemporaryStat.Size, -2)], GrantedTraits: [], GrantedKeywords: [], GrantsFreeMigrationOncePerTurn: true),
            ["gigantism-effect"] = new(StatBonuses: [new(TemporaryStat.Size, 2)], GrantedTraits: [], GrantedKeywords: [], MaxHealthBonus: 2),
            ["shed-skin-effect"] = new(StatBonuses: [], GrantedTraits: [], GrantedKeywords: [], MaxHealthBonus: 1),
            ["upward-strike-effect"] = new(StatBonuses: [], GrantedTraits: [], GrantedKeywords: [Keywords.Reach]),
            ["titanomyrma-effect"] = new(StatBonuses: [new(TemporaryStat.Attack, -1)], GrantedTraits: [], GrantedKeywords: []),
        };
    private static readonly Dictionary<string, Func<CardInstance, CardInstance, PlayerState, PendingEffect>>
    UpkeepEffectFactories = new(StringComparer.OrdinalIgnoreCase)
    {
        ["rapid-cell-division-effect"] = (adaptation, host, controller) => new RapidCellDivisionUpkeepEffect(adaptation, host, controller),
        ["symbiotic-parasite-effect"] = (adaptation, host, controller) => new SymbioticParasiteUpkeepEffect(adaptation, host, controller),
        ["foraging-instinct-effect"] = (adaptation, host, controller) => new ForagingInstinctUpkeepEffect(adaptation, host, controller),
        ["lingering-toxin-effect"] = (adaptation, host, controller) => new LingeringToxinUpkeepEffect(adaptation, host, controller),
        ["dust-bath-effect"] = (adaptation, host, controller) => new DustBathUpkeepEffect(adaptation, host, controller),
        ["titanomyrma-effect"] = (adaptation, host, controller) => new TitanomyrmaUpkeepEffect(adaptation, host, controller),
        ["pseudopulex-effect"] = (adaptation, host, controller) => new PseudopulexUpkeepEffect(adaptation, host, controller),
    };
    public static bool TryGetPassiveEffect(string abilityKey, out AdaptationPassiveDefinition? definition)
    {
        if (string.IsNullOrWhiteSpace(abilityKey))
        {
            definition = null;
            return false;
        }
        return PassiveEffects.TryGetValue(abilityKey, out definition);
    }
    public static bool TryCreateUpkeepEffect(string abilityKey, CardInstance adaptation, CardInstance host, PlayerState controller, out PendingEffect? effect)
    {
        effect = null;
        if (string.IsNullOrWhiteSpace(abilityKey))
        {
            return false;
        }
        ArgumentNullException.ThrowIfNull(adaptation);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(controller);
        if (!UpkeepEffectFactories.TryGetValue(abilityKey, out Func<CardInstance, CardInstance, PlayerState, PendingEffect>? factory))
        {
            return false;
        }
        if (factory == null)
        {
            return false;
        }
        effect = factory(adaptation, host, controller);
        return true;
    }
}
