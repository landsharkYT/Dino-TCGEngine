public sealed class SheddingInstantEffect : TargetedInstantEffect
{
    public SheddingInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        if (!game.Board.DestroyAttachedAdaptations(target))
        {
            return false;
        }
        // No Poison counter is a valid state. RemoveCounter returns false if none exists.
        target.RemoveCounter(Counters.Poison);
        return true;
    }
}