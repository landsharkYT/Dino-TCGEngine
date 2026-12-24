public sealed class ScentOnTheWindInstantEffect : InstantEffect, ICardChoicePendingEffect
{
    private List<CardInstance>? _lookedAtCards;
    private CardInstance? _chosenCarnivore;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }

    public ScentOnTheWindInstantEffect(CardInstance instantCard, PlayerState controller) : base(instantCard, controller){}

    protected override bool ResolveInstant(GameInstance game)
    {
        if (_lookedAtCards == null)
        {
            IReadOnlyList<CardInstance> deckCards = Controller.Deck.GetCards();
            int firstIndex = Math.Max(0, deckCards.Count - 4);
            // Deck stores the top card last, so keep the looked-at cards top first.
            _lookedAtCards = deckCards.Skip(firstIndex).Reverse().ToList();
            List<CardInstance> carnivores = _lookedAtCards.Where(IsCarnivore).ToList();
            if (carnivores.Count > 0)
            {
                PendingChoice = new PendingCardChoice("Choose a Carnivore to reveal and put into your hand, or choose none.", Controller, _lookedAtCards, carnivores, allowsNoSelection: true);
                return false;
            }
            // There is no choice to make; all looked-at cards go to the Tarpits.
            _choiceSubmitted = true;
        }
        if (!_choiceSubmitted)
        {
            return false;
        }
        return MoveLookedAtCards();
    }

    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null || _lookedAtCards == null)
        {
            return false;
        }
        if (!AreLookedAtCardsStillOnTop())
        {
            return false;
        }
        if (selectedCard == null && !PendingChoice.AllowsNoSelection)
        {
            return false;
        }
        if (selectedCard != null &&
            !PendingChoice.SelectableCards.Contains(selectedCard))
        {
            return false;
        }
        _chosenCarnivore = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }

    private bool IsCarnivore(CardInstance card)
    {
        return card.GetCurrentTraits().Any(trait => trait.Equals(Traits.Carnivore, StringComparison.OrdinalIgnoreCase));
    }

    private bool AreLookedAtCardsStillOnTop()
    {
        if (_lookedAtCards == null)
        {
            return false;
        }
        IReadOnlyList<CardInstance> currentDeck = Controller.Deck.GetCards();
        if (currentDeck.Count < _lookedAtCards.Count)
        {
            return false;
        }
        for (int index = 0; index < _lookedAtCards.Count; index++)
        {
            int deckIndex = currentDeck.Count - 1 - index;
            if (currentDeck[deckIndex] != _lookedAtCards[index])
            {
                return false;
            }
        }
        return true;
    }

    private bool MoveLookedAtCards()
    {
        if (_lookedAtCards == null || !AreLookedAtCardsStillOnTop())
        {
            return false;
        }
        foreach (CardInstance card in _lookedAtCards)
        {
            if (card.GetCurrentZoneName() != CardZones.Deck || card.IsHatchling())
            {
                return false;
            }
        }

        foreach (CardInstance card in _lookedAtCards)
        {
            if (!Controller.Deck.Remove(card))
            {
                return false;
            }
        }
        foreach (CardInstance card in _lookedAtCards)
        {
            if (card == _chosenCarnivore)
            {
                if (!card.SendToHand())
                {
                    return false;
                }
                if (!Controller.Hand.Push(card))
                {
                    return false;
                }
            }
            else
            {
                if (!card.SendToTarpits())
                {
                    return false;
                }
                if (!Controller.AddCardToTarpits(card))
                {
                    return false;
                }
            }
        }
        return true;
    }
}