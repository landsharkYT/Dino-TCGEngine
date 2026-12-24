public interface IRedirectablePendingEffect : ITargetedPendingEffect
{
    bool TryRedirectTarget(CardInstance newTarget);
}