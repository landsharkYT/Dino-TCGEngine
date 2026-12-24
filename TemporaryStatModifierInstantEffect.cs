public sealed class TemporaryStatModifierInstantEffect : TargetedInstantEffect
{
    private readonly TemporaryStat _stat;
    private readonly int _amount;
    public TemporaryStatModifierInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target, TemporaryStat stat, int amount) : base(instantCard, controller, target)
    {
        if (amount == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }
        _stat = stat;
        _amount = amount;
    }

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController( game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        int currentTurn = game.GetTurnCount;
        return target.AddTemporaryStatModifier(_stat, _amount, currentTurn, currentTurn);
    }
}