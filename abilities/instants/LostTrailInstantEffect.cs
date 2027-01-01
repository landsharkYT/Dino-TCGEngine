public sealed class LostTrailInstantEffect : TargetedInstantEffect
{
    public LostTrailInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target)
    {
    }
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (game.GetCurrentPhase != GameInstance.GamePhases.Combat)
        {
            return false;
        }

        if (!TryGetLegalLivingDinosaurController(game, target, out PlayerState? targetController))
        {
            return false;
        }

        if (targetController == Controller ||
            !game.CombatState.Attackers.Contains(target) ||
            game.CombatState.IsRemovedFromCombat(target))
        {
            return false;
        }

        return game.CombatState.Blockers.TryGetValue(target, out List<CardInstance>? blockers) && blockers.Count > 0;
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        PlayerState? targetController = game.Board.GetController(target);
        if (targetController == null)
        {
            return false;
        }

        if (!target.AddTemporaryStatModifier(TemporaryStat.Attack, -2, game.GetTurnCount, TemporaryStatModifierDuration.EndOfCombatPhase, null))
        {
            return false;
        }

        return targetController.TryMillTopCardsToTarpits(3, out _);
    }
}
