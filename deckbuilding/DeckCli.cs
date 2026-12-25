public sealed class DeckCli
{
    public int Run(string[] args)
    {
        if (args.Length != 3)
        {
            PrintUsage();
            return 2;
        }
        if (!args[0].Equals("validate", StringComparison.OrdinalIgnoreCase))
        {
            PrintUsage();
            return 2;
        }
        try
        {
            DatabaseCardReader cardReader = new DatabaseCardReader();
            IReadOnlyList<DatabaseCardDefinition> definitions = cardReader.LoadFromFile(args[1]);
            CardCatalog catalog = new CardCatalog(definitions);
            DeckListFileReader deckReader = new DeckListFileReader();
            DeckListFile deckFile = deckReader.LoadFromFile(args[2]);
            DeckList deckList = deckFile.ToDeckList();
            PrintDeck(deckFile, deckList, catalog);
            DeckValidationResult result = DeckValidation.Validate(deckList, catalog);
            if (!result.IsValid)
            {
                Console.WriteLine("Deck is invalid.");
                foreach (string error in result.Errors)
                {
                    Console.WriteLine($"- {error}");
                }
                return 1;
            }
            Console.WriteLine("Deck is valid.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Deck validation could not run: {exception.Message}");
            return 2;
        }
    }
    private static void PrintDeck(DeckListFile deckFile, DeckList deckList, CardCatalog catalog)
    {
        Console.WriteLine($"Deck: {deckFile.Name}");
        Console.WriteLine($"Cards: {deckList.GetTotalCards()}");
        foreach (KeyValuePair<Guid, int> entry in deckList.GetEntries())
        {
            if (catalog.TryGetDefinition(entry.Key, out DatabaseCardDefinition? definition) && definition != null)
            {
                Console.WriteLine($"- {entry.Value} x {definition.Name}");
            }
            else
            {
                Console.WriteLine($"- {entry.Value} x Unknown card ({entry.Key})");
            }
        }
    }
    private static void PrintUsage()
    {
        Console.WriteLine("Usage: DinoTCG Engine deck validate <catalog-v3.json> <deck.json>");
    }
}
