public sealed class PseudopulexBlockTransferEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _host;
    private readonly CardInstance _blocker;

    public CardInstance Target => _blocker;
    bool ITargetedPendingEffect.HasDeclaredTarget => false;
    public PseudopulexBlockTransferEffect(CardInstance adaptation, CardInstance host, CardInstance blocker, PlayerState owner) : base(adaptation, owner)
    {
        _host = host;
        _blocker = blocker;
    }
    public override string GetDisplaySummary()
    {
        return "Pseudopulex transfers to the blocker and resets its next damage to 1.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!game.Board.IsCardInPlay(_host) ||
            !game.Board.IsCardInPlay(_blocker) ||
            _blocker.HasKeyword(Keywords.ThickHide.Name) ||
            Source is not CardInstance adaptation ||
            !_host.GetAttachedCards().Contains(adaptation))
        {
            return true;
        }

        return game.Board.TransferPseudopulex(_host, _blocker, adaptation);
    }
}
