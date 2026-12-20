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
                    CardID = cardID,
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
        DeckList deckList = new DeckList();
        foreach (DatabaseCardDefinition definition in catalog.GetAllDefinitions())
        {
            deckList.AddCard(definition.CardID, 4);
        }
        return deckList;
    }
    public void Run(string[] args)
    {
        CardInstanceIDGenerator IDGenerator = new CardInstanceIDGenerator();
        CardCatalog catalog = CreateSampleCatalog();
        DeckList deckList = CreateSampleDeckList(catalog);
        DeckBuildResult playerOneBuild = DeckBuilder.Build(deckList, catalog, IDGenerator);
        Deck? playerOneDeck = playerOneBuild.Deck;
        if(!playerOneBuild.IsSuccess || playerOneDeck == null)
        {
            PrintDeckErrors("Player 1", playerOneBuild);
            return;
        }
        DeckBuildResult playerTwoBuild = DeckBuilder.Build(deckList, catalog, IDGenerator);
        Deck? playerTwoDeck = playerTwoBuild.Deck;
        if(!playerTwoBuild.IsSuccess || playerTwoDeck == null)
        {
            PrintDeckErrors("Player 2", playerTwoBuild);
            return;
        }
        PlayerState playerOne = new PlayerState(playerOneDeck);
        PlayerState playerTwo = new PlayerState(playerTwoDeck);
        GameInstance game = new GameInstance(playerOne, playerTwo, IDGenerator);
        if (!game.StartGame())
        {
            Console.WriteLine("Game failed to start.");
            return;
        }
        Console.WriteLine("Game started.");
    }
}