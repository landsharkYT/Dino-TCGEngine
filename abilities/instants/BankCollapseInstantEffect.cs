public sealed class BankCollapseInstantEffect : TargetedInstantEffect
{
    public BiomeType DestinationBiome { get; }

    public BankCollapseInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target, BiomeType destinationBiome) : base(instantCard, controller, target)
    {
        DestinationBiome = destinationBiome;
    }
    public override bool CanPlay(GameInstance game)
    {
        if (!base.CanPlay(game))
        {
            return false;
        }

        return game.GetCurrentPhase == GameInstance.GamePhases.Main &&
               game.GetActivePlayer() == Controller;
    }
    public override string GetDisplaySummary()
    {
        return $"Move the target Wetlands dinosaur to {DestinationBiome}.";
    }
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (!TryGetLegalLivingDinosaurController(game, target, out _))
        {
            return false;
        }

        return game.Board.CanMoveWetlandsDinosaurToLandByEffect(target, DestinationBiome);
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        // A response may prevent movement after Bank Collapse was played.
        game.CardEffects.MoveWetlandsDinosaurToLand(target, DestinationBiome);
        return true;
    }
}
