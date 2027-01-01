public sealed class HoldTheLineInstantEffect : TargetedInstantEffect
{
    public HoldTheLineInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target)
    {
    }
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (game.GetCurrentPhase != GameInstance.GamePhases.Combat || game.CombatState.Step != GameInstance.CombatStep.Damage)
        {
            return false;
        }

        if (!TryGetLegalLivingDinosaurController(game, target, out PlayerState? targetController))
        {
            return false;
        }

        if (targetController != Controller || game.CombatState.IsRemovedFromCombat(target))
        {
            return false;
        }

        return game.CombatState.Blockers.Values.Any(blockers => blockers.Contains(target));
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        if (!target.AddTemporaryStatModifier(TemporaryStat.Attack, 1, game.GetTurnCount, TemporaryStatModifierDuration.EndOfCombatPhase, null))
        {
            return false;
        }

        return game.CombatState.AddCombatDamagePrevention(target, 2);
    }
}
