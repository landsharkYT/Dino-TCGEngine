public sealed class MeganeuraInstantEffect : TargetedInstantEffect
{
    public MeganeuraInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target)
    {
    }
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out PlayerState? targetController) &&
               targetController != Controller &&
               target.HasTrait(Traits.Flying);
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        if (!target.ModifyCurrentHealthWithoutDeathResolution(-2, false))
        {
            return false;
        }

        return target.GetCurrentHealth() > 0 || game.Board.ResolveLethalCard(target);
    }
}
