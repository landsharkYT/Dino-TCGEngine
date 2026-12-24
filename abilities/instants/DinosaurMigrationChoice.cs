public sealed record DinosaurMigrationChoice
{
    public CardInstance Dinosaur { get; }
    public BiomeType DestinationBiome { get; }
    public DinosaurMigrationChoice(CardInstance dinosaur, BiomeType destinationBiome)
    {
        ArgumentNullException.ThrowIfNull(dinosaur);
        Dinosaur = dinosaur;
        DestinationBiome = destinationBiome;
    }
}