// Top of Deck is count/Size - 1
public class Deck
{
    private List<CardInstance> _cards = new List<CardInstance>();
    public Deck(CardInstance card)
    {
        _cards.Add(card);
    }

    public Deck(){}

    public bool Push(CardInstance card)
    {
        if(card == null)
        {
            return false;
        }
        _cards.Add(card);
        return true;
    }

    public CardInstance Pop()
    {
        if(_cards.Count == 0)
        {
            throw new InvalidOperationException("Cannot pop from empty deck");
        }
        int topIndex = _cards.Count - 1;
        CardInstance card = _cards[topIndex];
        _cards.RemoveAt(topIndex);
        return card;
    }

    public CardInstance Peek()
    {
        if(_cards.Count == 0)
        {
            throw new InvalidOperationException("Cannot peek from empty deck");
        }
        return _cards[_cards.Count - 1];
    }

    public int Size()
    {
        return _cards.Count;
    }
    //Fisher Yates

    public bool Shuffle(Random random)
    {
        for(int i = _cards.Count - 1; i > 0; i--)
        {
            int randomIndex = random.Next(i + 1);
            CardInstance temp = _cards[i];
            _cards[i] = _cards[randomIndex];
            _cards[randomIndex] = temp;
        }
        return true;
    }
    
    public CardInstance DrawFromBottom()
    {
        if(_cards.Count == 0)
        {
            throw new InvalidOperationException("Cannot draw from empty deck");
        }
        CardInstance card = _cards[0];
        _cards.RemoveAt(0);
        return card;
    }
    public bool PushToBottom(CardInstance card)
    {
        if (card == null)
        {
            return false;
        }
        _cards.Insert(0, card);
        return true;
    }

    public CardInstance DrawFromRandom( Random random)
    {
        if(_cards.Count == 0)
        {
            throw new InvalidOperationException("Cannot draw from empty deck");
        }
        int randomIndex = random.Next(_cards.Count);
        CardInstance card = _cards[randomIndex];
        _cards.RemoveAt(randomIndex);
        return card;
    }

    public void FlipDeck()
    {
        _cards.Reverse();
    }

    public CardInstance? SearchCard(Predicate<CardInstance> matches)
    {
        return _cards.Find(matches);
    }

    public CardInstance? SearchAndRemove(
    Predicate<CardInstance> matches)
    {
    int index = _cards.FindIndex(matches);

    if (index == -1)
    {
        return null;
    }

    CardInstance card = _cards[index];
    _cards.RemoveAt(index);
    return card;
    }

    public bool Remove(CardInstance card)
    {
        return _cards.Remove(card);
    }

    public IReadOnlyList<CardInstance> GetCards()
    {
        return _cards.ToList().AsReadOnly();
    }

    public bool Contains(CardInstance card)
    {
        return card != null && _cards.Contains(card);
    }

}
