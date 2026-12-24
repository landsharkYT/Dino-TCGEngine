public sealed class GameEngine
{
    private void PrintDeckErrors(string playerName, DeckBuildResult result)
    {
        Console.WriteLine($"{playerName} deck failed validation.");
        foreach(string error in result.Errors)
        {
            Console.WriteLine($"- {error}");
        }
    }

    private CardCatalog CreateSampleCatalog()
    {
        List<DatabaseCardDefinition> catalog = new List<DatabaseCardDefinition>();
        for (int cardID = 1; cardID <= 15; cardID++)
        {
            catalog.Add(new DatabaseCardDefinition
                {
                    CardID = CreateSampleCardID(cardID),
                    Name = $"Testosaurus {cardID}",
                    CardType = "dinosaur",
                    BiomassCost = 2,
                    MaxHealth = 5,
                    Attack = 3,
                    Defense = 2,
                    Size = 2,
                    SpeciesName = $"testosaurus-{cardID}",
                    TribeName = "Tyrannosaurs"
                }
            );
        }
        return new CardCatalog(catalog);
    }

    private DeckList CreateSampleDeckList(CardCatalog catalog)
    {
        List<DatabaseCardDefinition> dinosaurs = catalog.GetAllDefinitions().Where(definition => definition.CardType.Equals("dinosaur",StringComparison.OrdinalIgnoreCase)).Take(15).ToList();
        if (dinosaurs.Count != 15)
        {
            throw new InvalidDataException("The catalog does not contain 15 dinosaurs for the sample deck.");
        }
        DeckList deckList = new DeckList();
        foreach (DatabaseCardDefinition dinosaur in dinosaurs)
        {
            deckList.AddCard(dinosaur.CardID, 4);
        }
        return deckList;
    }
    public void Run(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: DinoTCG Engine <path-to-catalog-v3.json> [path-to-mappings.json]");
            return;
        }
        CardCatalog catalog;
        try
        {
            DatabaseCardReader reader = new DatabaseCardReader();
            IReadOnlyList<DatabaseCardDefinition> definitions = reader.LoadFromFile(args[0]);
            CardAbilityRegistry? abilityRegistry = null;
            if (args.Length >= 2)
            {
                CardAbilityMappingReader mappingReader = new CardAbilityMappingReader();
                IReadOnlyList<CardAbilityMapping> mappings = mappingReader.LoadFromFile(args[1]);
                abilityRegistry = new CardAbilityRegistry(mappings);
            }
            catalog = new CardCatalog(definitions, abilityRegistry);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Catalog loading failed: {exception.Message}");
            return;
        }
        Console.WriteLine($"Loaded {catalog.Count()} card definitions.");
        DeckList deckList = CreateSampleDeckList(catalog);
        CardInstanceIDGenerator idGenerator = new CardInstanceIDGenerator();
        DeckBuildResult playerOneBuild = DeckBuilder.Build(deckList, catalog, idGenerator);
        DeckBuildResult playerTwoBuild = DeckBuilder.Build(deckList, catalog, idGenerator);
        if (!playerOneBuild.IsSuccess || playerOneBuild.Deck == null)
        {
            PrintDeckErrors("Player 1", playerOneBuild);
            return;
        }
        if (!playerTwoBuild.IsSuccess || playerTwoBuild.Deck == null)
        {
            PrintDeckErrors("Player 2", playerTwoBuild);
            return;
        }
        PlayerState playerOne = new PlayerState(playerOneBuild.Deck);
        PlayerState playerTwo = new PlayerState(playerTwoBuild.Deck);
        GameInstance game = new GameInstance(playerOne, playerTwo, idGenerator);
        if (!game.StartGame())
        {
            Console.WriteLine("Game failed to start.");
            return;
        }
        Console.WriteLine("Game started.");
    }

    private static Guid CreateSampleCardID(int number)
    {
        return Guid.Parse($"00000000-0000-0000-0000-{number:D12}");
    }
}