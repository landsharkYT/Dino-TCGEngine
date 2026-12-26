public sealed record MatchInputFiles(CardCatalog Catalog, DeckListFile PlayerOneDeckFile, DeckListFile PlayerTwoDeckFile);

public static class MatchInputLoader
{
    public static MatchInputFiles Load(string catalogFilePath, string playerOneDeckFilePath, string playerTwoDeckFilePath, string? mappingsFilePath = null)
    {
        DatabaseCardReader cardReader = new DatabaseCardReader();
        IReadOnlyList<DatabaseCardDefinition> definitions = cardReader.LoadFromFile(catalogFilePath);
        CardAbilityRegistry? abilityRegistry = null;
        if (mappingsFilePath != null)
        {
            CardAbilityMappingReader mappingReader = new CardAbilityMappingReader();
            IReadOnlyList<CardAbilityMapping> mappings = mappingReader.LoadFromFile(mappingsFilePath);
            abilityRegistry = new CardAbilityRegistry(mappings);
        }
        CardCatalog catalog = new CardCatalog(definitions, abilityRegistry);
        DeckListFileReader deckReader = new DeckListFileReader();
        DeckListFile playerOneDeckFile = deckReader.LoadFromFile(playerOneDeckFilePath);
        DeckListFile playerTwoDeckFile = deckReader.LoadFromFile(playerTwoDeckFilePath);
        return new MatchInputFiles(catalog, playerOneDeckFile, playerTwoDeckFile);
    }
}
