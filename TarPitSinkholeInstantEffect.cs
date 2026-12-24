public sealed class TarPitSinkholeInstantEffect : TargetedInstantEffect
{
    public TarPitSinkholeInstantEffect( CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target) {}
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (!TryGetLegalLivingDinosaurController(game, target, out _))
        {
            return false;
        }
        return target.IsTapped();
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        return game.Board.SendCardToTarpits(target);
    }
}