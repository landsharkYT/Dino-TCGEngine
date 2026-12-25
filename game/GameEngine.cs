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
        if (!ResolveOpeningMulligans(game, playerOne, playerTwo))
        {
            Console.WriteLine("Opening mulligan was not completed.");
            return;
        }
        RunMatchLoop(game, playerOne, playerTwo);
    }

    private void RunMatchLoop(GameInstance game, PlayerState playerOne, PlayerState playerTwo)
    {
        while (game.GetCurrentGameStatus == GameInstance.GameStatus.active)
        {
            PlayerState? activePlayer = game.GetActivePlayer();
            if (activePlayer == null)
            {
                Console.WriteLine("Game has no active player.");
                return;
            }
            if (game.IsResponseWindowOpen())
            {
                PlayerState? priorityPlayer = game.GetPriorityPlayer();

                if (priorityPlayer == null)
                {
                    Console.WriteLine("Response window has no priority player.");
                    return;
                }
                Console.WriteLine($"Turn {game.GetTurnCount}, response priority: {GetPlayerName(priorityPlayer, playerOne, playerTwo)}. Type pass or quit.");
                string? responseCommand = Console.ReadLine();
                if (responseCommand == null ||
                    responseCommand.Equals("quit", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                if (responseCommand.Equals("pass", StringComparison.OrdinalIgnoreCase))
                {
                    if (!game.PassPriority(priorityPlayer))
                    {
                        Console.WriteLine("Priority pass was rejected.");
                    }
                    continue;
                }
                Console.WriteLine("Unknown response command.");
                continue;
            }
            Console.WriteLine($"Turn {game.GetTurnCount}, {GetPlayerName(activePlayer, playerOne, playerTwo)}, {game.GetCurrentPhase}. Type advance or quit.");
            string? command = Console.ReadLine();
            if (command == null ||
                command.Equals("quit", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            if (command.Equals("advance", StringComparison.OrdinalIgnoreCase))
            {
                if (!game.AdvancePhase())
                {
                    Console.WriteLine("Phase advance was rejected. The phase may require an action or resolution.");
                }
                continue;
            }
            Console.WriteLine("Unknown command.");
        }
        PrintGameResult(game, playerOne, playerTwo);
    }

    private string GetPlayerName(PlayerState player, PlayerState playerOne, PlayerState playerTwo)
    {
        if (player == playerOne)
        {
            return "Player 1";
        }
        if (player == playerTwo)
        {
            return "Player 2";
        }

        return "Unknown player";
    }

    private static Guid CreateSampleCardID(int number)
    {
        return Guid.Parse($"00000000-0000-0000-0000-{number:D12}");
    }
}