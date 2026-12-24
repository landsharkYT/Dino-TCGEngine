public sealed class TemporaryStatModifierInstantEffect : TargetedInstantEffect
{
    private readonly TemporaryStat _stat;
    private readonly int _amount;
    private readonly TemporaryStatModifierOperation _operation;

    public TemporaryStatModifierInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target, TemporaryStat stat, int amount, TemporaryStatModifierOperation operation = TemporaryStatModifierOperation.Add) : base(instantCard, controller, target)
    {
        if (!Enum.IsDefined(typeof(TemporaryStat), stat))
        {
            throw new ArgumentOutOfRangeException(nameof(stat));
        }
        if (!Enum.IsDefined(typeof(TemporaryStatModifierOperation), operation))
        {
            throw new ArgumentOutOfRangeException(nameof(operation));
        }
        if (operation == TemporaryStatModifierOperation.Add && amount == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }
        _stat = stat;
        _amount = amount;
        _operation = operation;
    }

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        int currentTurn = game.GetTurnCount;
        return target.AddTemporaryStatModifier(_stat, _amount, currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn, _operation);
    }
}