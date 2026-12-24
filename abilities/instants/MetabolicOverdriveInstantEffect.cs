public sealed class MetabolicOverdriveInstantEffect : TargetedInstantEffect
{
    public MetabolicOverdriveInstantEffect(
        CardInstance instantCard,
        PlayerState controller,
        CardInstance target)
        : base(instantCard, controller, target)
    {
    }

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        int healingAmount = target.GetMaxHealth() - target.GetCurrentHealth();

        if (healingAmount > 0 && !game.CardEffects.HealCard(target, healingAmount))
        {
            return false;
        }

        return target.ExtendCannotAttackUntilTurn(game.GetTurnCount);
    }
}