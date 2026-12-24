public sealed class PrimalInstinctInstantEffect : InstantEffect, ICardChoicePendingEffect
{
    private List<CardInstance>? _lookedAtCards;
    private CardInstance? _chosenForHand;
    private CardInstance? _chosenForBiomass;

    public PendingCardChoice? PendingChoice { get; private set; }

    public PrimalInstinctInstantEffect(CardInstance instantCard, PlayerState controller) : base(instantCard, controller){}
    private bool _handChoiceMoved;

    protected override bool ResolveInstant(GameInstance game)
    {
        if (_lookedAtCards == null)
        {
            LookAtTopCards();
        }
        if (_lookedAtCards == null || !AreLookedAtCardsStillOnTop())
        {
            return false;
        }
        if (_lookedAtCards.Count == 0)
        {
            return true;
        }
        if (_chosenForHand == null)
        {
            PendingChoice = new PendingCardChoice("Choose one card to put into your hand.", Controller, _lookedAtCards, _lookedAtCards, allowsNoSelection: false);
            return false;
        }
        if (!_handChoiceMoved)
        {
            if (_chosenForHand.GetCurrentZoneName() != CardZones.Deck || _chosenForHand.IsHatchling())
            {
                return false;
            }
            if (!MoveCardToHand(_chosenForHand))
            {
                return false;
            }
            _handChoiceMoved = true;
        }
        if (_lookedAtCards.Count > 1 && _chosenForBiomass == null)
        {
            List<CardInstance> remainingCards = _lookedAtCards.Where(card => card != _chosenForHand).ToList();
            PendingChoice = new PendingCardChoice("Choose one of the remaining cards to put face-down into your Biomass row.", Controller, _lookedAtCards, remainingCards, allowsNoSelection: false);
            return false;
        }
        return MoveSelectedCards(game);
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
        if (selectedCard == null ||
            !PendingChoice.SelectableCards.Contains(selectedCard))
        {
            return false;
        }
        if (_chosenForHand == null)
        {
            _chosenForHand = selectedCard;
        }
        else if (_chosenForBiomass == null && _lookedAtCards.Count > 1)
        {
            _chosenForBiomass = selectedCard;
        }
        else
        {
            return false;
        }
        PendingChoice = null;
        return true;
    }

    private void LookAtTopCards()
    {
        IReadOnlyList<CardInstance> deckCards = Controller.Deck.GetCards();
        int firstIndex = Math.Max(0, deckCards.Count - 3);
        // Deck stores its top card last, so keep these choices in top-first order.
        _lookedAtCards = deckCards.Skip(firstIndex).Reverse().ToList();
    }

    private bool AreLookedAtCardsStillOnTop()
    {
        if (_lookedAtCards == null)
        {
            return false;
        }
        List<CardInstance> expectedCardsOnTop = _lookedAtCards;
        if (_handChoiceMoved)
        {
            if (_chosenForHand == null ||
                !Controller.Hand.Contains(_chosenForHand) ||
                _chosenForHand.GetCurrentZoneName() != CardZones.Hand)
            {
                return false;
            }
            expectedCardsOnTop = _lookedAtCards
                .Where(card => card != _chosenForHand)
                .ToList();
        }
        IReadOnlyList<CardInstance> currentDeck = Controller.Deck.GetCards();
        if (currentDeck.Count < expectedCardsOnTop.Count)
        {
            return false;
        }
        for (int index = 0; index < expectedCardsOnTop.Count; index++)
        {
            int deckIndex = currentDeck.Count - 1 - index;
            if (currentDeck[deckIndex] != expectedCardsOnTop[index])
            {
                return false;
            }
        }
        return true;
    }

    private bool MoveSelectedCards(GameInstance game)
    {
        if (_lookedAtCards == null || _chosenForHand == null || !AreLookedAtCardsStillOnTop())
        {
            return false;
        }
        if (_lookedAtCards.Count > 1 && _chosenForBiomass == null)
        {
            return false;
        }
        if (!_handChoiceMoved || !Controller.Hand.Contains(_chosenForHand) || _chosenForHand.GetCurrentZoneName() != CardZones.Hand)
        {
            return false;
        }

        foreach (CardInstance remainingCard in _lookedAtCards.Where(card => card != _chosenForHand))
        {
            if (remainingCard.GetCurrentZoneName() != CardZones.Deck ||  remainingCard.IsHatchling())
            {
                return false;
            }
        }
        CardInstance? tarpitsCard = GetTarpitsCard(game);
        if (_chosenForBiomass != null &&
            !Controller.AddCardToBiomassFromDeck(_chosenForBiomass))
        {
            return false;
        }
        if (tarpitsCard != null && !MoveCardToTarpits(tarpitsCard))
        {
            return false;
        }
        return true;
    }

    private CardInstance? GetTarpitsCard(GameInstance game)
    {
        if (_lookedAtCards == null || _lookedAtCards.Count < 3 || !ControlsDinosaur(game))
        {
            return null;
        }
        return _lookedAtCards.FirstOrDefault(card => card != _chosenForHand && card != _chosenForBiomass);
    }

    private bool ControlsDinosaur(GameInstance game)
    {
        foreach (CardInstance card in game.Board.GetCardsInPlay())
        {
            if (!card.IsInPlay() || card.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (game.Board.GetController(card) == Controller)
            {
                return true;
            }
        }
        return false;
    }

    private bool MoveCardToHand(CardInstance card)
    {
        if (!Controller.Deck.Remove(card))
        {
            return false;
        }
        if (!card.SendToHand())
        {
            Controller.Deck.Push(card);
            return false;
        }
        return Controller.Hand.Push(card);
    }

    private bool MoveCardToTarpits(CardInstance card)
    {
        if (!Controller.Deck.Remove(card))
        {
            return false;
        }
        if (!card.SendToTarpits())
        {
            Controller.Deck.Push(card);
            return false;
        }
        return Controller.AddCardToTarpits(card);
    }
}