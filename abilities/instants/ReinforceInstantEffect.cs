public sealed class ReinforceInstantEffect : TargetedInstantEffect
{
    public ReinforceInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        return game.CardEffects.RepairArmor(target, 2);
    }
}