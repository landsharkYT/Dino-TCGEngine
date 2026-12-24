public sealed record AdaptationStatBonus(TemporaryStat Stat, int Amount);

public sealed record AdaptationPassiveDefinition(IReadOnlyList<AdaptationStatBonus> StatBonuses, IReadOnlyList<string> GrantedTraits, IReadOnlyList<KeywordType> GrantedKeywords);

public static class BuiltInAdaptationEffectRegistry
{
    private static readonly Dictionary<string, AdaptationPassiveDefinition> PassiveEffects = new(StringComparer.OrdinalIgnoreCase)
        {
            ["alpha-effect"] = new(
                StatBonuses: [new(TemporaryStat.Attack, 2)],
                GrantedTraits: [],
                GrantedKeywords: [Keywords.Apex]),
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
}