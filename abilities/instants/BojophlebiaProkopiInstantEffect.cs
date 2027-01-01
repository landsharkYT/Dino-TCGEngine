public sealed class BojophlebiaProkopiInstantEffect : TargetedInstantEffect
{
    public BojophlebiaProkopiInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target)
    {
    }
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out PlayerState? targetController) && targetController == Controller;
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        if (!game.CardEffects.HealCard(target, 2))
        {
            return false;
        }

        bool drawsCard = target.HasTrait(Traits.Aquatic) || target.HasKeyword(Keywords.Amphibious.Name);
        return !drawsCard || game.ResolveEffectDraw(Controller);
    }
}
