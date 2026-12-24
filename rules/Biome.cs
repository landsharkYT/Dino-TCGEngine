

public record Biome
{
    public Biome(BiomeType type)
    {
        Type = type;
    }

    public BiomeType Type { get; init; }

    public static bool IsPlayableBiome(BiomeType biome)
    {
        return biome != BiomeType.None;
    }
    // Map is: Tundra <-> Wetlands <-> Plains <-> Scorched. You have to move in order, you cannot skip

    public static bool AreAdjacent(BiomeType current, BiomeType destination)
    {
        return (current, destination) switch
        {
            (BiomeType.Tundra, BiomeType.Wetlands) => true,
            (BiomeType.Wetlands, BiomeType.Tundra) => true,

            (BiomeType.Wetlands, BiomeType.Plains) => true,
            (BiomeType.Plains, BiomeType.Wetlands) => true,

            (BiomeType.Plains, BiomeType.Scorched_Earth) => true,
            (BiomeType.Scorched_Earth, BiomeType.Plains) => true,

            _ => false // C# wildcard
        };
    }

    public static BiomeTemperature GetBiomeTemperature(BiomeType biome)
    {
        return biome switch
        {
            BiomeType.Tundra => BiomeTemperature.Cold,
            BiomeType.Scorched_Earth => BiomeTemperature.Hot,
            _ => BiomeTemperature.Neutral
        };
    }

    public static BiomeEnvironment GetBaseEnvironment(BiomeType biome)
    {
        return biome switch
        {
            BiomeType.Wetlands => new BiomeEnvironment(BiomeTemperature.Neutral, true, true, true),
            BiomeType.Tundra => new BiomeEnvironment(BiomeTemperature.Cold, false, false, true),
            BiomeType.Scorched_Earth => new BiomeEnvironment(BiomeTemperature.Hot, false, false, true),
            _ => new BiomeEnvironment(BiomeTemperature.Neutral, false, false, true)
        };
    }
};
public enum BiomeType
{
    None, Tundra, Wetlands, Plains, Scorched_Earth
}
public enum BiomeTemperature
{
    Cold, Neutral, Hot
}

public record BiomeEnvironment
{
    public BiomeEnvironment(BiomeTemperature temperature, bool allowsAquaticEntry, bool appliesAquaticCombatRestrictions, bool allowsFlyingEntry)
    {
        Temperature = temperature;
        AllowsAquaticEntry = allowsAquaticEntry;
        AppliesAquaticCombatRestrictions = appliesAquaticCombatRestrictions;
        AllowsFlyingEntry = allowsFlyingEntry;
    }

    public BiomeTemperature Temperature { get; init; }
    public bool AllowsAquaticEntry { get; init; }
    public bool AppliesAquaticCombatRestrictions { get; init; }
    public bool AllowsFlyingEntry { get; init; }
}
