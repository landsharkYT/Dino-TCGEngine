public sealed class RiverbankErosionUpkeepEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _adaptation;
    private Step _step;
    private CardInstance? _selectedReturnCard;

    private enum Step
    {
        OfferMill,
        Mill,
        OfferReturn,
        ReturnCard,
        Done
    }

    public PendingCardChoice? PendingChoice { get; private set; }

    public RiverbankErosionUpkeepEffect(CardInstance adaptation, PlayerState upkeepPlayer) : base(adaptation, upkeepPlayer)
    {
        _adaptation = adaptation;
    }
    public override string GetDisplaySummary()
    {
        return "Riverbank Erosion: the upkeep player may mill two cards, then return an Adaptation with printed cost 2 or less from their Tarpits.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (_step == Step.OfferMill)
        {
            if (Controller.Deck.Size() < 2)
            {
                return true;
            }

            PendingChoice = new PendingCardChoice("Choose Riverbank Erosion to put your top two deck cards into your Tarpits, or choose none.", Controller, new[] { _adaptation }, new[] { _adaptation }, allowsNoSelection: true);
            return false;
        }

        if (_step == Step.Mill)
        {
            if (Controller.Deck.Size() < 2)
            {
                return true;
            }
            if (!Controller.TryMillTopCardsToTarpits(2, out IReadOnlyList<CardInstance> milledCards) || milledCards.Count != 2)
            {
                return false;
            }

            List<CardInstance> eligibleCards = Controller.Tarpits.GetCards().Where(IsEligibleReturnCard).ToList();
            if (eligibleCards.Count == 0)
            {
                return true;
            }

            _step = Step.OfferReturn;
            PendingChoice = new PendingCardChoice("Choose an Adaptation with printed cost 2 or less to return to Hand, or choose none.", Controller, eligibleCards, eligibleCards, allowsNoSelection: true);
            return false;
        }

        if (_step == Step.ReturnCard)
        {
            if (_selectedReturnCard == null || !IsEligibleReturnCard(_selectedReturnCard))
            {
                return true;
            }

            CardInstance? removed = Controller.Tarpits.SearchAndRemove(card => card == _selectedReturnCard);
            if (removed == null)
            {
                return true;
            }
            if (!removed.SendToHand())
            {
                Controller.Tarpits.Push(removed);
                return false;
            }
            if (!Controller.Hand.Push(removed))
            {
                removed.SendToTarpits();
                Controller.Tarpits.Push(removed);
                return false;
            }
        }

        return true;
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null || (selectedCard != null && !PendingChoice.SelectableCards.Contains(selectedCard)))
        {
            return false;
        }

        if (_step == Step.OfferMill)
        {
            _step = selectedCard == _adaptation ? Step.Mill : Step.Done;
        }
        else if (_step == Step.OfferReturn)
        {
            _selectedReturnCard = selectedCard;
            _step = selectedCard == null ? Step.Done : Step.ReturnCard;
        }
        else
        {
            return false;
        }

        PendingChoice = null;
        return true;
    }
    private bool IsEligibleReturnCard(CardInstance card)
    {
        return card.GetCardType() == CardType.Adaptation &&
               card.IsInTarpits() &&
               Controller.Tarpits.Contains(card) &&
               card.GetPrintedBiomassCost() is >= 0 and <= 2;
    }
}
