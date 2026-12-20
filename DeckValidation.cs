public static class DeckValidation
{
    public static DeckValidationResult Validate(DeckList deckList, CardCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(deckList);
        ArgumentNullException.ThrowIfNull(catalog);
        List<string> errors = new List<string>();
        if(deckList.GetTotalCards() != 60)
        {
            errors.Add("A deck must contain exactly 60 cards");
        }
        foreach(KeyValuePair<Guid, int> entry in deckList.GetEntries())
        {
            Guid cardID = entry.Key;
            int quantity = entry.Value;
            if(!catalog.TryGetDefinition(cardID, out DatabaseCardDefinition? definition) || definition == null)
            {
                errors.Add($"Deck references unknown CardID: {cardID}");
                continue;
            }
            int maximumCopies;
            if(definition.CardType.Equals("dinosaur", StringComparison.OrdinalIgnoreCase))
            {
                maximumCopies = 4;
            }
            else if(definition.CardType.Equals("instant", StringComparison.OrdinalIgnoreCase) || definition.CardType.Equals("adaptation", StringComparison.OrdinalIgnoreCase) || definition.CardType.Equals("phenomenon", StringComparison.OrdinalIgnoreCase))
            {
                maximumCopies = 1;
            }
            else
            {
                errors.Add( $"Card {definition.Name} has an unknown card type: {definition.CardType}");
                continue;
            }
            if(quantity > maximumCopies)
            {
                errors.Add($"{definition.Name} allows at most {maximumCopies} copy/copies.");
            }
        }
        return new DeckValidationResult(errors.Count == 0, errors);
    }
}
public sealed record DeckValidationResult(bool IsValid, List<string> Errors);
