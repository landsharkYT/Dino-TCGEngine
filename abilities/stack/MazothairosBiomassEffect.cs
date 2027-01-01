public sealed class MazothairosBiomassEffect : PendingEffect
{
    public MazothairosBiomassEffect(CardInstance adaptation, PlayerState adaptationOwner) : base(adaptation, adaptationOwner)
    {
        ArgumentNullException.ThrowIfNull(adaptation);
        ArgumentNullException.ThrowIfNull(adaptationOwner);
    }
    public override string GetDisplaySummary()
    {
        return "Mazothairos: its owner gains 1 Biomass because the host attacked or migrated.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return Controller.AddBiomass(1);
    }
}
