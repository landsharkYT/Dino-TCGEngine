// Top of deck is count/size - 1
public class Deck
{
    List<CardInstance> deck = new List<CardInstance>();
    public Deck(CardInstance card)
    {
        deck.Add(card);
    }

    public Deck(){}

    public bool push(CardInstance card)
    {
        if(card == null)
        {
            return false;
        }
        deck.Add(card);
        return true;
    }

    public CardInstance pop()
    {
        if(deck.Count == 0)
        {
            throw new InvalidOperationException("Cannot pop from empty deck");
        }
        int topIndex = deck.Count - 1;
        CardInstance card = deck[topIndex];
        deck.RemoveAt(topIndex);
        return card;
    }

    public CardInstance Peek()
    {
        if(deck.Count == 0)
        {
            throw new InvalidOperationException("Cannot peek from empty deck");
        }
        return deck[deck.Count - 1];
    }

    public int size()
    {
        return deck.Count;
    }
    //Fisher Yates

    public bool Shuffle(Random random)
    {
        for(int i = deck.Count - 1; i > 0; i--)
        {
            int randomIndex = random.Next(i + 1);
            CardInstance temp = deck[i];
            deck[i] = deck[randomIndex];
            deck[randomIndex] = temp;
        }
        return true;
    }
    
    public CardInstance drawFromBottom()
    {
        if(deck.Count == 0)
        {
            throw new InvalidOperationException("Cannot draw from empty deck");
        }
        CardInstance card = deck[0];
        deck.RemoveAt(0);
        return card;
    }

    public CardInstance drawFromRandom( Random random)
    {
        if(deck.Count == 0)
        {
            throw new InvalidOperationException("Cannot draw from empty deck");
        }
        int randomIndex = random.Next(deck.Count);
        CardInstance card = deck[randomIndex];
        deck.RemoveAt(randomIndex);
        return card;
    }

    public void FlipDeck()
    {
        deck.Reverse();
    }

    public CardInstance? SearchCard(Predicate<CardInstance> matches)
    {
        return deck.Find(matches);
    }

    public CardInstance? SearchAndRemove(
    Predicate<CardInstance> matches)
    {
    int index = deck.FindIndex(matches);

    if (index == -1)
    {
        return null;
    }

    CardInstance card = deck[index];
    deck.RemoveAt(index);
    return card;
    }

    public bool remove(CardInstance card)
    {
        return deck.Remove(card);
    }

}