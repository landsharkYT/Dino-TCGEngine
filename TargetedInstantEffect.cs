public abstract class TargetedInstantEffect : InstantEffect
{
    public CardInstance Target{get;}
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

    public bool HasLegalTarget(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return IsTargetLegal(game, Target);
    }
}