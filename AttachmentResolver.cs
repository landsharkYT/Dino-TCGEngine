public class AttachmentResolver
{
    private readonly BoardState _board;

    public AttachmentResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }

    public bool AttachAdaptation(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        if (owner == null || host == null || adaptation == null)
        {
            return false;
        }
        if (!_board.IsCardInPlay(host))
        {
            return false;
        }
        if (_board.GetController(host) != owner)
        {
            return false;
        }
        if (adaptation.GetCardType() != CardType.Adaptation)
        {
            return false;
        }
        if (!owner.Hand.Contains(adaptation))
        {
            return false;
        }
        if (!owner.Hand.Remove(adaptation))
        {
            return false;
        }
        if (!adaptation.SendToAttached())
        {
            owner.Hand.Push(adaptation);
            return false;
        }
        if (!host.AttachCard(adaptation))
        {
            adaptation.SendToHand();
            return false;
        }
        _board.SetController(adaptation, owner);
        return true;
    }

    public bool DestroyAttachedAdaptations(CardInstance host)
    {
        if (host == null || !_board.IsCardInPlay(host))
        {
            return false;
        }
        List<CardInstance> adaptations = host.GetAttachedCards().Where(card => card.GetCardType() == CardType.Adaptation).ToList();
        foreach (CardInstance adaptation in adaptations)
        {
            if (_board.GetController(adaptation) == null)
            {
                return false;
            }
        }
        foreach (CardInstance adaptation in adaptations)
        {
            PlayerState? owner = _board.GetController(adaptation);
            if (owner == null)
            {
                return false;
            }
            CardInstance? detached = host.DetachSpecificCard(adaptation.GetInstanceID());
            if (detached == null)
            {
                return false;
            }
            if (!detached.SendToTarpits())
            {
                return false;
            }
            if (!owner.AddCardToTarpits(detached))
            {
                return false;
            }
            _board.RemoveController(detached);
        }
        return true;
    }
}