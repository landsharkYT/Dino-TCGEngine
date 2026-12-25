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
        if(!IsValidAdaptationAttachment(owner, host, adaptation))
        {
            return false;
        }
        int previousMaxHealth = host.GetMaxHealth();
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
            owner.Hand.Push(adaptation);
            return false;
        }
        _board.SetController(adaptation, owner);
        ApplyMaxHealthIncrease(host, previousMaxHealth);
        return true;
    }

    public bool DestroyAttachedAdaptations(CardInstance host)
    {
        if (host == null || !_board.CardsInPlay.Contains(host))
        {
            return false;
        }
        List<CardInstance> adaptations = host.GetAttachedCards().Where(card => card.GetCardType() == CardType.Adaptation).ToList();
        if(adaptations.Count == 0)
        {
            return true;
        }
        foreach (CardInstance adaptation in adaptations)
        {
            if (_board.GetController(adaptation) == null)
            {
                return false;
            }
        }
        foreach (CardInstance adaptation in adaptations)
        {
            PlayerState owner = _board.GetController(adaptation)!;
            CardInstance? detached =  host.DetachSpecificCard(adaptation.GetInstanceID());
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

    private bool IsValidAdaptationAttachment(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        if(owner == null || host == null || adaptation == null)
        {
            return false;
        }
        if (!_board.IsCardInPlay(host))
        {
            return false;
        }
        if (host.GetCardType() != CardType.Dino)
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
        if (_board.GetController(host) != owner)
        {
            return false;
        }
        return true;
    }

    public bool AttachAdaptationFromStack(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        if (!IsValidAdaptationAttachmentFromStack(owner, host, adaptation))
        {
            return false;
        }
        int previousMaxHealth = host.GetMaxHealth();
        if (!host.AttachCard(adaptation))
        {
            return false;
        }
        if (!adaptation.SendToAttachedFromStack())
        {
            host.DetachSpecificCard(adaptation.GetInstanceID());
            return false;
        }
        _board.SetController(adaptation, owner);
        ApplyMaxHealthIncrease(host, previousMaxHealth);
        return true;
    }

    private bool IsValidAdaptationAttachmentFromStack(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        if (owner == null || host == null || adaptation == null)
        {
            return false;
        }
        if (!_board.IsCardInPlay(host) || host.GetCardType() != CardType.Dino || _board.GetController(host) != owner)
        {
            return false;
        }
        return adaptation.GetCardType() == CardType.Adaptation && adaptation.IsOnStack();
    }

    public bool CanAttachAdaptation(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        return IsValidAdaptationAttachment(owner, host, adaptation);
    }

    private void ApplyMaxHealthIncrease(CardInstance host, int previousMaxHealth)
    {
        int maxHealthIncrease = host.GetMaxHealth() - previousMaxHealth;
        if (maxHealthIncrease <= 0)
        {
            return;
        }
        host.ModifyCurrentHealth(maxHealthIncrease, allowExceedingMax: false);
    }
}