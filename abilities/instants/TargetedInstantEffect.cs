public abstract class TargetedInstantEffect : InstantEffect, IRedirectablePendingEffect
{
    public CardInstance Target { get; private set; }
    protected TargetedInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller)
    {
        ArgumentNullException.ThrowIfNull(target);
        Target = target;
    }
    protected sealed override bool ResolveInstant(GameInstance game)
    {
        // Targets are checked again when the Instant resolves.
        // If the target became illegal, the Instant still resolves,
        // but it has no effect.
        if(!IsTargetLegal(game, Target))
        {
            return true;
        }
        return ResolveAgainstTarget(game, Target);
    }

    protected abstract bool IsTargetLegal(GameInstance game, CardInstance target);
    protected abstract bool ResolveAgainstTarget(GameInstance game, CardInstance target);
    protected bool TryGetLegalLivingDinosaurController(GameInstance game, CardInstance target, out PlayerState? targetController)
    {
        targetController = null;
        if (target.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!game.Board.IsCardInPlay(target))
        {
            return false;
        }
        if (target.GetCurrentHealth() <= 0)
        {
            return false;
        }
        targetController = game.Board.GetController(target);
        if (targetController == null)
        {
            return false;
        }
        if (targetController != Controller && target.IsCamoActive())
        {
            targetController = null;
            return false;
        }
        return true;
    }
    public bool HasLegalTarget(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return IsTargetLegal(game, Target);
    }
    
    public bool TryRedirectTarget(CardInstance newTarget)
    {
        if (newTarget == null)
        {
            return false;
        }
        Target = newTarget;
        return true;
    }
}