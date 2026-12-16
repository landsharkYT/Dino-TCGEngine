

public record Biome(BiomeType Type)
{
    public static bool isPlayableBiome(BiomeType biome)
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
};
public enum BiomeType
{
    None, Tundra, Wetlands, Plains, Scorched_Earth
}
