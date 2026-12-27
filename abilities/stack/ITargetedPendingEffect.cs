public interface ITargetedPendingEffect
{
    CardInstance Target { get; }
    // Some triggers affect a specific card without declaring a target.
    bool HasDeclaredTarget => true;
}
