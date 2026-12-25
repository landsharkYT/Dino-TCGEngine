public sealed class GameEngine
{
    private readonly GameCliRunner _cliRunner;

    public GameEngine() : this(new ConsolePlayerCommandSource(), new ConsolePlayerCommandSource())
    {
    }
    public GameEngine(IPlayerCommandSource playerOneCommandSource, IPlayerCommandSource playerTwoCommandSource)
    {
        _cliRunner = new GameCliRunner(playerOneCommandSource, playerTwoCommandSource);
    }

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

    private DeckList CreateSampleDeckList(CardCatalog catalog, bool includeEffectCards)
    {
        IReadOnlyList<DatabaseCardDefinition> definitions = catalog.GetAllDefinitions();
        List<DatabaseCardDefinition> dinosaurs = definitions.Where(definition => definition.CardType.Equals("dinosaur", StringComparison.OrdinalIgnoreCase)).Take(15).ToList();
        if (dinosaurs.Count != 15)
        {
            throw new InvalidDataException("The catalog does not contain 15 dinosaurs for the sample deck.");
        }
        DeckList deckList = new DeckList();
        if (includeEffectCards)
        {
            IEnumerable<DatabaseCardDefinition> phenomena = definitions.Where(definition => definition.CardType.Equals("phenomenon", StringComparison.OrdinalIgnoreCase)).Take(2);
            IEnumerable<DatabaseCardDefinition> adaptations = definitions.Where(definition => definition.CardType.Equals("adaptation", StringComparison.OrdinalIgnoreCase)).Take(2);
            IEnumerable<DatabaseCardDefinition> instants = definitions.Where(definition => definition.CardType.Equals("instant", StringComparison.OrdinalIgnoreCase) && catalog.TryGetAbilities(definition.CardID, out _)).Take(2);
            foreach (DatabaseCardDefinition effect in phenomena.Concat(adaptations).Concat(instants))
            {
                deckList.AddCard(effect.CardID, 1);
            }
        }
        foreach (DatabaseCardDefinition dinosaur in dinosaurs)
        {
            int quantity = Math.Min(4, 60 - deckList.GetTotalCards());
            if (quantity == 0)
            {
                break;
            }
            deckList.AddCard(dinosaur.CardID, quantity);
        }
        return deckList;
    }
    public void Run(string[] args)
    {
        RunInternal(args, false);
    }

    public void RunInteractive(string[] args)
    {
        RunInternal(args, true);
    }

    private void RunInternal(string[] args, bool interactive)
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
        DeckList deckList = CreateSampleDeckList(catalog, includeEffectCards: interactive);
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
        if (!interactive)
        {
            return;
        }
        RunInteractiveMatch(game, playerOne, playerTwo);
    }
    internal void RunInteractiveMatch(GameInstance game, PlayerState playerOne, PlayerState playerTwo)
    {
        _cliRunner.Run(game, playerOne, playerTwo);
        if (game.GetCurrentGameStatus == GameInstance.GameStatus.mulligan)
        {
            Console.WriteLine("Opening mulligan was not completed.");
            return;
        }
        if (game.GetCurrentGameStatus is GameInstance.GameStatus.won or GameInstance.GameStatus.draw or GameInstance.GameStatus.lost)
        {
            PrintGameResult(game, playerOne, playerTwo);
        }
    }
    private void PrintGameResult(GameInstance game, PlayerState playerOne, PlayerState playerTwo)
    {
        if (game.GetCurrentGameStatus == GameInstance.GameStatus.draw)
        {
            Console.WriteLine("The game ended in a draw.");
            return;
        }
        PlayerState? winner = game.GetWinningPlayer();
        if (winner == playerOne)
        {
            Console.WriteLine("Player 1 wins.");
            return;
        }
        if (winner == playerTwo)
        {
            Console.WriteLine("Player 2 wins.");
            return;
        }
        Console.WriteLine($"Game ended with status: {game.GetCurrentGameStatus}.");
    }
    private static Guid CreateSampleCardID(int number)
    {
        return Guid.Parse($"00000000-0000-0000-0000-{number:D12}");
    }
}
