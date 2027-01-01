public sealed class BackToTheWaterInstantEffect : TargetedInstantEffect
{
    public BackToTheWaterInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target)
    {
    }
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (!TryGetLegalLivingDinosaurController(game, target, out PlayerState? targetController))
        {
            return false;
        }

        return targetController == Controller && game.Board.IsBeached(target);
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        // Movement restrictions can change while the Instant is pending.
        if (!game.CardEffects.MoveBeachedAquaticToWetlands(target))
        {
            return true;
        }

        return target.IsTapped() || target.TapCard();
    }
}
