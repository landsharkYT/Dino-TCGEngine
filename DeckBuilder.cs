public static class DeckBuilder
{
    public static DeckBuildResult Build(DeckList deckList, CardCatalog catalog, CardInstanceIDGenerator idGenerator)
    {
        ArgumentNullException.ThrowIfNull(deckList);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(idGenerator);
        DeckValidationResult validation = DeckValidation.Validate(deckList, catalog);
        if (!validation.IsValid)
        {
            return new DeckBuildResult(false, null, new List<string>(validation.Errors));
        }
        Deck deck = new Deck();
        foreach (KeyValuePair<Guid, int> entry in deckList.GetEntries())
        {
            if (!catalog.TryGetDefinition(entry.Key, out DatabaseCardDefinition? definition) || definition == null)
            {
                return new DeckBuildResult(false, null, new List<string>
                    {
                        $"CardID {entry.Key} disappeared from the catalog."
                    }
                );
            }
            for (int copyNumber = 0; copyNumber < entry.Value; copyNumber++)
            {
                CardInstance card = CardFactory.Create(definition, idGenerator.GetNextID(), definition.CardID);
                deck.Push(card);
            }
        }
        return new DeckBuildResult(true, deck, new List<string>());
    }
}

public sealed record DeckBuildResult(bool IsSuccess, Deck? Deck, List<string> Errors);
