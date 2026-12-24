public sealed class CrushingWeightInstantEffect : TargetedInstantEffect
{
    public CrushingWeightInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target)
    {
    }

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        int attackBonus = target.GetCurrentSize();
        int currentTurn = game.GetTurnCount;
        return target.AddTemporaryStatModifier(TemporaryStat.Attack, attackBonus, currentTurn, TemporaryStatModifierDuration.EndOfCombatPhase, null);
    }
}