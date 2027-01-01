public sealed class ArchimylacrisBiomassEffect : PendingEffect
{
    public ArchimylacrisBiomassEffect(CardInstance adaptation, PlayerState owner) : base(adaptation, owner)
    {
    }
    public override string GetDisplaySummary()
    {
        return "Archimylacris: its owner gains 1 Biomass after another dinosaur dies in its biome.";
    }
    public override bool Resolve(GameInstance game)
    {
        return Controller.AddBiomass(1);
    }
}
