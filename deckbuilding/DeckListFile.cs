using System.Text.Json.Serialization;

public sealed record DeckListFile
{
    public int FormatVersion { get; init; }
    public string Name { get; init; } = "";

    [JsonRequired]
    public List<DeckListFileEntry> Cards { get; init; } = new();
    public DeckList ToDeckList()
    {
        DeckList deckList = new DeckList();
        foreach (DeckListFileEntry entry in Cards)
        {
            if (entry == null)
            {
                throw new InvalidDataException("The deck file contains a null card entry.");
            }
            if (!deckList.AddCard(entry.CardGuid, entry.Quantity))
            {
                throw new InvalidDataException($"Invalid card entry: {entry.CardGuid}, quantity {entry.Quantity}.");
            }
        }
        return deckList;
    }
}

public sealed record DeckListFileEntry
{
    public Guid CardGuid { get; init; }
    public int Quantity { get; init; }
}
