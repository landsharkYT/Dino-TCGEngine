public sealed class StarvationInstantEffect : TargetedInstantEffect
{
    public StarvationInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if(!TryGetLegalLivingDinosaurController(game, target, out PlayerState? targetController))
        {
            return false;
        }
        return target.GetCurrentBiomassCost() > targetController!.Biomass.Size();
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        return game.Board.SendCardToTarpits(target);
    }
}