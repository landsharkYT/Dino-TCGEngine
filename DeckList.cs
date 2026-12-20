public sealed class DeckList
{
    private readonly Dictionary<Guid, int> _quantities = new Dictionary<Guid, int>();
    public bool AddCard(Guid cardID, int quantity)
    {
        if(cardID == Guid.Empty|| quantity <= 0)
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

    public int GetQuantity(Guid cardID)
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
    public IReadOnlyDictionary<Guid, int> GetEntries()
    {
        return _quantities;
    }
}