public static class DeckIdentity
{
    public static bool HaveSameCards(DeckList first, DeckList second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        IReadOnlyDictionary<Guid, int> firstCards = first.GetEntries();
        IReadOnlyDictionary<Guid, int> secondCards = second.GetEntries();
        if (firstCards.Count != secondCards.Count)
        {
            return false;
        }
        foreach (KeyValuePair<Guid, int> card in firstCards)
        {
            if (!secondCards.TryGetValue(card.Key, out int quantity))
            {
                return false;
            }
            if (quantity != card.Value)
            {
                return false;
            }
        }
        return true;
    }
}
