

public class PlayerState
{
    public Deck tarpits = new Deck();
    public Deck deck = new Deck();
    public Deck hand = new Deck();
    public Deck exile = new Deck();
    public Deck biomass = new Deck();
    private int currBiomass = 0;
    private int health = 40;
    private bool placedBiomassThisTurn = false;
    public bool setHealth(int newHealth)
    {
        health = newHealth;
        return true;
    }

    public int getHealth()
    {
        return health;
    }

    public int GetCurrentBiomass()
    {
        return currBiomass;
    }

    public PlayerState(Deck startingDeck)
    {
        deck = startingDeck;
    }

    public bool DrawCard()
    {
        if(deck.size() == 0)
        {
            return false;
        }
        CardInstance card = deck.pop();
        card.SendToHand();
        hand.push(card);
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

    public bool addCardToBiomass(CardInstance card)
    {
        if (!CanPlaceBiomass())
        {
            return false;
        }
        if(card == null)
        {
            return false;
        }
        if (!hand.remove(card))
        {
            return false;
        }
        if (!card.SendToBiomass())
        {
            hand.push(card);
            return false;
        }
        biomass.push(card);
        placedBiomassThisTurn = true;
        return true;
    }

    public bool addBiomass(int amount)
    {
        if(amount < 0)
        {
            return false;
        }
        currBiomass += amount;
        return true;
    }

    public bool spendBiomass(int amount)
    {
        if (amount < 0 || amount > currBiomass)
        {
            return false;
        }

        currBiomass -= amount;
        return true;
    }

    public bool CanPlaceBiomass()
    {
        return !placedBiomassThisTurn;
    }

    public bool ResetTurnState()
    {
        placedBiomassThisTurn = false;
        currBiomass = 0;
        return true;
    }

    public bool AddCardToTarpits(CardInstance card)
    {
        if(card == null)
        {
            return false;
        }
        if(card.GetCurrentZoneName() != "tarpits")
        {
            return false;
        }
        tarpits.push(card);
        return true;
    }

    public bool TakeDamage(int amount)
    {
        if(amount < 0)
        {
            return false;
        }
        health -= amount;
        return true;
    }

}