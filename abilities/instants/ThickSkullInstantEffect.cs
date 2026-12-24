public sealed class ThickSkullInstantEffect : TargetedInstantEffect
{
    public ThickSkullInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        return target.NullifyNegativeTemporaryStatModifiersAppliedOnTurn(game.GetTurnCount);
    }
}