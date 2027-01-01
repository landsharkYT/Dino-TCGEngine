

public class PlayerState
{
    public Deck Tarpits = new Deck();
    public Deck Deck = new Deck();
    public Deck Hand = new Deck();
    public Deck Exile = new Deck();
    public Deck Biomass = new Deck();
    private int _currBiomass = 0;
    private int _health = 40;
    private bool _placedBiomassThisTurn = false;
    private CardInstance? _biomassCardPlacedThisTurn;
    private bool _phenomenonBiomassBonusUsedThisTurn = false;
    private readonly object _stateLock = new object();
    public bool SetHealth(int newHealth)
    {
        _health = newHealth;
        return true;
    }
    public int GetHealth()
    {
        return _health;
    }
    public int GetCurrentBiomass()
    {
        return _currBiomass;
    }
    public bool HasUsedPhenomenonBiomassBonusThisTurn()
    {
        lock (_stateLock)
        {
            return _phenomenonBiomassBonusUsedThisTurn;
        }
    }
    public PlayerState(Deck startingDeck)
    {
        Deck = startingDeck;
    }
    public bool DrawCard()
    {
        lock (_stateLock)
        {
            if(Deck.Size() == 0)
            {
                return false;
            }
            CardInstance card = Deck.Pop();
            card.SendToHand();
            Hand.Push(card);
            return true;
        }
    }
    public bool DrawCards(int numCards)
    {
        for(int i = 0; i < numCards; i++)
        {
            if (!DrawCard())
            {
                return false;
            }
        }
        return true;
    }
    public bool TryMillTopCardsToTarpits(int count, out IReadOnlyList<CardInstance> milledCards)
    {
        milledCards = Array.Empty<CardInstance>();
        if (count < 0)
        {
            return false;
        }

        lock (_stateLock)
        {
            IReadOnlyList<CardInstance> deckCards = Deck.GetCards();
            int cardsToMill = Math.Min(count, deckCards.Count);

            for (int index = 0; index < cardsToMill; index++)
            {
                CardInstance card = deckCards[deckCards.Count - 1 - index];
                if (card.GetCurrentZoneName() != CardZones.Deck || card.IsHatchling())
                {
                    return false;
                }
            }

            List<CardInstance> movedCards = new List<CardInstance>();
            for (int index = 0; index < cardsToMill; index++)
            {
                CardInstance card = Deck.Pop();
                if (!card.SendToTarpits() || !Tarpits.Push(card))
                {
                    return false;
                }
                movedCards.Add(card);
            }

            milledCards = movedCards.AsReadOnly();
            return true;
        }
    }
    public bool AddCardToBiomassFromDeck(CardInstance card)
    {
        lock (_stateLock)
        {
            if (card == null)
            {
                return false;
            }
            if (!Deck.Contains(card))
            {
                return false;
            }
            if (card.GetCurrentZoneName() != CardZones.Deck || card.IsHatchling())
            {
                return false;
            }
            if (!Deck.Remove(card))
            {
                return false;
            }
            if (!card.SendToBiomassFromDeck())
            {
                Deck.Push(card);
                return false;
            }
            if (!Biomass.Push(card))
            {
                return false;
            }
            return true;
        }
    }
    public bool AddCardToBiomass(CardInstance card)
    {
        if (!CanPlaceBiomass())
        {
            return false;
        }
        if(card == null)
        {
            return false;
        }
        if (!Hand.Remove(card))
        {
            return false;
        }
        if (!card.SendToBiomass())
        {
            Hand.Push(card);
            return false;
        }
        Biomass.Push(card);
        _biomassCardPlacedThisTurn = card;
        _placedBiomassThisTurn = true;
        return true;
    }
    public bool AddBiomass(int amount)
    {
        lock (_stateLock)
        {
            return AddBiomassInternal(amount);
        }
    }
    private bool AddBiomassInternal(int amount)
    {
        if (amount < 0)
        {
            return false;
        }
        _currBiomass += amount;
        return true;
    }
    public bool SpendBiomass(int amount)
    {
        lock (_stateLock)
        {
            if (amount < 0 || amount > _currBiomass)
            {
                return false;
            }
            _currBiomass -= amount;
            return true;
        }
    }
    public bool CanPlaceBiomass()
    {
        return !_placedBiomassThisTurn;
    }
    public bool ResetTurnState()
    {
        _placedBiomassThisTurn = false;
        _biomassCardPlacedThisTurn = null;
        _phenomenonBiomassBonusUsedThisTurn = false;
        _currBiomass = 0;
        return true;
    }
    public bool UntapBiomassCards()
    {
        foreach(CardInstance card in Biomass.GetCards())
        {
            card.UntapCard();
        }
        return true;
    }
    public bool AddCardToTarpits(CardInstance card)
    {
        if(card == null)
        {
            return false;
        }
        if(!card.IsInTarpits())
        {
            return false;
        }
        Tarpits.Push(card);
        return true;
    }
    public bool TakeDamage(int amount)
    {
        if(amount < 0)
        {
            return false;
        }
        _health -= amount;
        return true;
    }
    public bool TapBiomassCard(CardInstance card)
    {
        return TapBiomassCard(card, usePhenomenonBiomassBonus: false);
    }
    internal bool TapBiomassCard(CardInstance card, bool usePhenomenonBiomassBonus)
    {
        lock (_stateLock)
        {
            if (card == null)
            {
                return false;
            }
            if (usePhenomenonBiomassBonus && _phenomenonBiomassBonusUsedThisTurn)
            {
                return false;
            }
            if (!Biomass.Contains(card) || !card.IsInBiomass() || card.IsTapped())
            {
                return false;
            }
            int production = card.GetBiomassProduction();
            if (production <= 0)
            {
                return false;
            }
            if (usePhenomenonBiomassBonus)
            {
                production += 1;
            }
            if (!card.TapCard())
            {
                return false;
            }
            if (!AddBiomassInternal(production))
            {
                card.UntapCard();
                return false;
            }
            if (usePhenomenonBiomassBonus)
            {
                _phenomenonBiomassBonusUsedThisTurn = true;
            }
            return true;
        }
    }
    public bool CanPlayFromBiomass(CardInstance card)
    {
        if(card == null)
        {
            return false;
        }
        // A Double Biomass card can be replayed only if it remains in this player's
        // Biomass Row, is face-up and untapped, and was not placed this turn.
        return Biomass.Contains(card) && card.IsInBiomass() && card.HasKeyword(Keywords.DoubleBiomass.Name) && card.IsFaceUp() && !card.IsTapped() && card != _biomassCardPlacedThisTurn;
    }
}
