public sealed class EvasiveManeuverInstantEffect : TargetedInstantEffect
{
    public BiomeType DestinationBiome { get; }

    public EvasiveManeuverInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target, BiomeType destinationBiome) : base(instantCard, controller, target)
    {
        DestinationBiome = destinationBiome;
    }

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (!TryGetLegalLivingDinosaurController(game, target, out _))
        {
            return false;
        }
        if (!game.IsTopPendingEffectTargeting(target))
        {
            return false;
        }
        if (!Biome.IsPlayableBiome(DestinationBiome))
        {
            return false;
        }
        return Biome.AreAdjacent(target.GetCurrentBiome(), DestinationBiome);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        // The Instant should resolve even if a migration restriction prevents the move.
        game.Board.MigrateCardByEffect(target, DestinationBiome);
        return true;
    }
}