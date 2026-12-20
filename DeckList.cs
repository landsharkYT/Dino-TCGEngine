public sealed class DeckList
{
    private readonly Dictionary<int, int> _quantities = new Dictionary<int, int>();
    public bool AddCard(int cardID, int quantity)
    {
        if(cardID < 0|| quantity <= 0)
        {
            return false;
        }
        if (_quantities.ContainsKey(cardID))
        {
            _quantities[cardID] += quantity;
        }
        else
        {
            _quantities.Add(cardID, quantity);
        }
        return true;
    }

    public int GetQuantity(int cardID)
    {
        if (!_quantities.ContainsKey(cardID))
        {
            return 0;
        }
        return _quantities[cardID];
    }

    public int GetTotalCards()
    {
        int total = 0;
        foreach(int quantity in _quantities.Values)
        {
            total += quantity;
        }
        return total;
    }
    public IReadOnlyDictionary<int, int> GetEntries()
    {
        return _quantities;
    }
}