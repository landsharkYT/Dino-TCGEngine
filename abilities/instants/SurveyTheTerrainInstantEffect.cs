public sealed class SurveyTheTerrainInstantEffect : InstantEffect, ICardChoicePendingEffect
{
    private CardInstance? _selectedCard;
    private bool _choiceSubmitted;
    private bool _searchFinished;

    public PendingCardChoice? PendingChoice { get; private set; }

    public SurveyTheTerrainInstantEffect(CardInstance instantCard, PlayerState controller) : base(instantCard, controller)
    {
    }
    public override string GetDisplaySummary()
    {
        return "Survey the Terrain: search for an Instant, Adaptation, or Phenomenon, reveal it, then shuffle.";
    }
    protected override bool ResolveInstant(GameInstance game)
    {
        if (_searchFinished)
        {
            return true;
        }

        if (!_choiceSubmitted)
        {
            List<CardInstance> eligibleCards = Controller.Deck.GetCards().Where(IsEligibleDeckCard).ToList();
            if (eligibleCards.Count == 0)
            {
                return FinishSearch(game);
            }

            PendingChoice = new PendingCardChoice("Choose an Instant, Adaptation, or Phenomenon to reveal and put into your hand, or choose none.", Controller, eligibleCards, eligibleCards, allowsNoSelection: true);
            return false;
        }

        if (_selectedCard != null && Controller.Deck.Contains(_selectedCard) && IsEligibleDeckCard(_selectedCard))
        {
            if (!Controller.Deck.Remove(_selectedCard))
            {
                return false;
            }
            if (!_selectedCard.SendToHand())
            {
                Controller.Deck.Push(_selectedCard);
                return false;
            }
            if (!Controller.Hand.Push(_selectedCard))
            {
                return false;
            }

            game.RecordPublicCardReveal(Controller, _selectedCard);
        }

        return FinishSearch(game);
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null)
        {
            return false;
        }
        if (selectedCard != null && !PendingChoice.SelectableCards.Contains(selectedCard))
        {
            return false;
        }

        _selectedCard = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
    private bool IsEligibleDeckCard(CardInstance card)
    {
        if (card.GetCurrentZoneName() != CardZones.Deck || card.IsHatchling())
        {
            return false;
        }

        CardType type = card.GetCardType();
        return type == CardType.Instant || type == CardType.Adaptation || type == CardType.Phenomenon;
    }
    private bool FinishSearch(GameInstance game)
    {
        if (!game.ShuffleDeck(Controller))
        {
            return false;
        }

        _searchFinished = true;
        return true;
    }
}
