public sealed record PhenomenonStatBonus(TemporaryStat Stat, int Amount, BiomeType? RequiredBiome = null, BiomeType? ExcludedBiome = null, string? RequiredTrait = null, string? ExcludedTrait = null);
public sealed record PhenomenonPassiveDefinition(IReadOnlyList<PhenomenonStatBonus> StatBonuses);
public sealed record PhenomenonAbilityGrantDefinition(IReadOnlyList<string> GrantedTraits, IReadOnlyList<KeywordType> GrantedKeywords, string? RequiredTrait = null);

public static class BuiltInPhenomenonEffectRegistry
{
    public const string OvergrowthAbilityKey = "overgrowth-effect";
    public const string LavaEruptionAbilityKey = "lava-eruption-effect";
    public const string MonsoonAbilityKey = "monsoon-effect";
    public const string HeatwaveAbilityKey = "heatwave-effect";
    public const string IceAgeAbilityKey = "ice-age-effect";
    public const string WaterspoutAbilityKey = "waterspout-effect";
    public const string LandBridgesAbilityKey = "land-bridges-effect";
    public const string PlagueOfGigatitanAbilityKey = "plague-of-gigatitan-effect";
    public const string RecedingFloodwatersAbilityKey = "receding-floodwaters-effect";
    private static readonly Dictionary<string, PhenomenonPassiveDefinition> PassiveEffects = new(StringComparer.OrdinalIgnoreCase)
    {
        ["oxygenrich-era-effect"] = new(
            StatBonuses: new List<PhenomenonStatBonus>
            {
                new(TemporaryStat.Size, 1)
            }.AsReadOnly()),
        ["famine-effect"] = new(
            StatBonuses: new List<PhenomenonStatBonus>
            {
                new(TemporaryStat.Size, -1)
            }.AsReadOnly()),
        [HeatwaveAbilityKey] = new(
            StatBonuses: new List<PhenomenonStatBonus>
            {
                new(TemporaryStat.MaxHealth, -1, ExcludedBiome: BiomeType.Wetlands),
                new(TemporaryStat.Defense,-1, RequiredTrait: Traits.Aquatic)
            }.AsReadOnly()),
        [IceAgeAbilityKey] = new(
            StatBonuses: new List<PhenomenonStatBonus>
            {
                new(TemporaryStat.Attack, -1, ExcludedTrait: Traits.Endotherm)
            }.AsReadOnly()),
        
            
    };

    public static bool TryGetPassiveEffect(string abilityKey, out PhenomenonPassiveDefinition? definition)
    {
        if (string.IsNullOrWhiteSpace(abilityKey))
        {
            definition = null;
            return false;
        }
        return PassiveEffects.TryGetValue(abilityKey, out definition);
    }

    private static readonly Dictionary<string, Func<CardInstance, PlayerState, BoardState?, PendingEffect?>> UpkeepEffectFactories = new(StringComparer.OrdinalIgnoreCase)
    {
        ["the-great-oasis-effect"] = (phenomenon, upkeepPlayer, _) => new GreatOasisUpkeepEffect(phenomenon, upkeepPlayer),
        [RecedingFloodwatersAbilityKey] = (phenomenon, upkeepPlayer, board) =>
        {
            if (board == null)
            {
                return null;
            }

            List<CardInstance> aquatics = board.GetCardsControlledBy(upkeepPlayer)
                .Where(card => card.GetCardType() == CardType.Dino)
                .Where(card => card.HasTrait(Traits.Aquatic))
                .Where(card => card.GetCurrentBiome() == BiomeType.Wetlands)
                .ToList();

            if (aquatics.Count < 3)
            {
                return null;
            }

            return new RecedingFloodwatersUpkeepEffect(phenomenon, upkeepPlayer, aquatics);
        }
    };

    public static bool TryCreateUpkeepEffect(string abilityKey, CardInstance phenomenon, PlayerState upkeepPlayer, out PendingEffect? effect)
    {
        return TryCreateUpkeepEffect(abilityKey, phenomenon, upkeepPlayer, null, out effect);
    }
    public static bool TryCreateUpkeepEffect(string abilityKey, CardInstance phenomenon, PlayerState upkeepPlayer, BoardState? board, out PendingEffect? effect)
    {
        effect = null;
        if (string.IsNullOrWhiteSpace(abilityKey))
        {
            return false;
        }
        ArgumentNullException.ThrowIfNull(phenomenon);
        ArgumentNullException.ThrowIfNull(upkeepPlayer);
        if (!UpkeepEffectFactories.TryGetValue(abilityKey, out Func<CardInstance, PlayerState, BoardState?, PendingEffect?>? factory))
        {
            return false;
        }

        effect = factory(phenomenon, upkeepPlayer, board);
        return effect != null;
    }

    private static readonly Dictionary<string, PhenomenonAbilityGrantDefinition> AbilityGrantEffects = new(StringComparer.OrdinalIgnoreCase)
    {
        [WaterspoutAbilityKey] = new(GrantedTraits: Array.Empty<string>(), GrantedKeywords: new List<KeywordType>{Keywords.Amphibious, Keywords.Reach}.AsReadOnly(), RequiredTrait: Traits.Aquatic)
    };

    public static bool TryGetAbilityGrantEffect(string abilityKey, out PhenomenonAbilityGrantDefinition? definition)
    {
        if (string.IsNullOrWhiteSpace(abilityKey))
        {
            definition = null;
            return false;
        }
        return AbilityGrantEffects.TryGetValue(abilityKey, out definition);
    }
}
