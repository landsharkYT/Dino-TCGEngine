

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

    public PlayerState(Deck startingDeck)
    {
        Deck = startingDeck;
    }

    public bool DrawCard()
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
        _placedBiomassThisTurn = true;
        return true;
    }

    public bool AddBiomass(int amount)
    {
        if(amount < 0)
        {
            return false;
        }
        _currBiomass += amount;
        return true;
    }

    public bool SpendBiomass(int amount)
    {
        if (amount < 0 || amount > _currBiomass)
        {
            return false;
        }

        _currBiomass -= amount;
        return true;
    }

    public bool CanPlaceBiomass()
    {
        return !_placedBiomassThisTurn;
    }

    public bool ResetTurnState()
    {
        _placedBiomassThisTurn = false;
        _currBiomass = 0;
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

}