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
        if (!interactive)
        {
            return;
        }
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
                PrintPlayerView(game, priorityPlayer, playerOne, playerTwo);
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
            PrintPlayerView(game, activePlayer, playerOne, playerTwo);
            Console.WriteLine($"Turn {game.GetTurnCount}, {GetPlayerName(activePlayer, playerOne, playerTwo)}, {game.GetCurrentPhase}. " + "Type advance, biomass <instanceID>, or quit.");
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
            string[] commandParts = command.Split(' ',StringSplitOptions.RemoveEmptyEntries);
            if (commandParts.Length == 2 &&commandParts[0].Equals("biomass", StringComparison.OrdinalIgnoreCase))
            {
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    Console.WriteLine("Usage: biomass <instanceID>");
                    continue;
                }
                CardInstance? card = activePlayer.Hand.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (card == null)
                {
                    Console.WriteLine("That instance ID is not in your hand.");
                    continue;
                }
                if (!game.BiomassCard(activePlayer, card))
                {
                    Console.WriteLine("Biomass placement was rejected.");
                }
                continue;
            }
            if (commandParts.Length == 2 && commandParts[0].Equals("tap", StringComparison.OrdinalIgnoreCase))
            {
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    Console.WriteLine("Usage: tap <instanceID>");
                    continue;
                }
                CardInstance? card = activePlayer.Biomass.SearchCard( candidate => candidate.GetInstanceID() == instanceID);
                if (card == null)
                {
                    Console.WriteLine("That ID is not in your Biomass row.");
                    continue;
                }
                if (!game.TapBiomassCard(activePlayer, card, usePhenomenonBiomassBonus: false))
                {
                    Console.WriteLine("Tapping that Biomass card was rejected.");
                }
                continue;
            }
            if (commandParts.Length == 3 && commandParts[0].Equals("play", StringComparison.OrdinalIgnoreCase))
            {
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    Console.WriteLine("Usage: play <instanceID> <biome>");
                    continue;
                }
                if (!TryParsePlayableBiome(commandParts[2], out BiomeType biome))
                {
                    Console.WriteLine("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                    continue;
                }
                CardInstance? card = activePlayer.Hand.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (card == null)
                {
                    Console.WriteLine("That instance ID is not in your hand.");
                    continue;
                }
                if (card.GetCardType() != CardType.Dino)
                {
                    Console.WriteLine("This command currently plays dinosaurs only.");
                    continue;
                }
                bool needsEntryTarget = card.HasKeyword(Keywords.SwallowWhole.Name) || card.HasKeyword(Keywords.Intimidate.Name) || card.HasKeyword(Keywords.Symbiosis.Name);
                if (needsEntryTarget)
                {
                    Console.WriteLine("This dinosaur needs an entry-target command, which is not wired yet.");
                    continue;
                }

                if (!game.PlayCard(activePlayer, card, biome))
                {
                    Console.WriteLine("Dinosaur play was rejected.");
                }
                continue;
            }
            if (commandParts.Length == 3 && commandParts[0].Equals("migrate", StringComparison.OrdinalIgnoreCase))
            {
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    Console.WriteLine("Usage: migrate <instanceID> <biome>");
                    continue;
                }
                if (!TryParsePlayableBiome(commandParts[2], out BiomeType destination))
                {
                    Console.WriteLine("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                    continue;
                }
                CardInstance? card = FindCardControlledBy(game, activePlayer, instanceID);
                if (card == null || card.GetCardType() != CardType.Dino)
                {
                    Console.WriteLine("That ID is not one of your dinosaurs in play.");
                    continue;
                }
                if (!game.MigrateCard(activePlayer, card, destination))
                {
                    Console.WriteLine("Migration was rejected.");
                }
                continue;
            }
            if (commandParts.Length >= 2 && commandParts[0].Equals("attack", StringComparison.OrdinalIgnoreCase))
            {
                if (game.GetCurrentPhase != GameInstance.GamePhases.Combat || game.CombatState.Step != GameInstance.CombatStep.DeclareAttackers)
                {
                    Console.WriteLine("You can declare attackers only at the start of Combat.");
                    continue;
                }
                List<CardInstance> attackers = new List<CardInstance>();
                bool declaredNoAttackers = commandParts.Length == 2 && commandParts[1].Equals("none", StringComparison.OrdinalIgnoreCase);
                if (!declaredNoAttackers)
                {
                    bool invalidAttacker = false;
                    for (int index = 1; index < commandParts.Length; index++)
                    {
                        if (!long.TryParse(commandParts[index], out long instanceID))
                        {
                            invalidAttacker = true;
                            break;
                        }
                        CardInstance? attacker = FindCardControlledBy(game, activePlayer, instanceID);
                        if (attacker == null || attacker.GetCardType() != CardType.Dino)
                        {
                            invalidAttacker = true;
                            break;
                        }
                        attackers.Add(attacker);
                    }
                    if (invalidAttacker)
                    {
                        Console.WriteLine("Every attacker ID must be one of your dinosaurs in play.");
                        continue;
                    }
                }
                if (!game.DeclareAttackers(activePlayer, attackers))
                {
                    Console.WriteLine("Attacker declaration was rejected.");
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

        private bool ResolveOpeningMulligans(GameInstance game, PlayerState playerOne, PlayerState playerTwo)
    {
        if (!ResolveOpeningMulliganForPlayer(game, "Player 1", playerOne))
        {
            return false;
        }
        if (!ResolveOpeningMulliganForPlayer(game, "Player 2", playerTwo))
        {
            return false;
        }
        return game.GetCurrentGameStatus == GameInstance.GameStatus.active;
    }

    private bool ResolveOpeningMulliganForPlayer(GameInstance game,string playerName,PlayerState player)
    {
        PrintOpeningHand(playerName, player);
        Console.WriteLine($"{playerName}: type keep or redraw.");
        string? decision = Console.ReadLine();
        if (decision == null)
        {
            return false;
        }
        if (decision.Equals("keep", StringComparison.OrdinalIgnoreCase))
        {
            return game.KeepOpeningHand(player);
        }
        if (!decision.Equals("redraw", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Enter keep or redraw.");
            return ResolveOpeningMulliganForPlayer(game, playerName, player);
        }
        if (!game.RedrawOpeningHand(player))
        {
            return false;
        }
        while (true)
        {
            PrintOpeningHand(playerName, player);
            Console.WriteLine($"{playerName}: enter the instance ID of the card to put on the bottom.");
            string? input = Console.ReadLine();
            if (!long.TryParse(input, out long selectedInstanceID))
            {
                Console.WriteLine("Enter a valid instance ID.");
                continue;
            }
            CardInstance? selectedCard = player.Hand.SearchCard(card => card.GetInstanceID() == selectedInstanceID);
            if (selectedCard == null)
            {
                Console.WriteLine("That card is not in this hand.");
                continue;
            }
            return game.PutOpeningCardOnBottom(player, selectedCard);
        }
    }

    private void PrintOpeningHand(string playerName, PlayerState player)
    {
        Console.WriteLine($"{playerName}'s opening hand:");
        foreach (CardInstance card in player.Hand.GetCards())
        {
            Console.WriteLine($"{card.GetInstanceID()}: {card.GetCardName()}");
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

    private void PrintPlayerView(GameInstance game, PlayerState viewingPlayer, PlayerState playerOne, PlayerState playerTwo)
    {
        Console.WriteLine();
        Console.WriteLine($"Turn {game.GetTurnCount} | {GetPlayerName(viewingPlayer, playerOne, playerTwo)} | {game.GetCurrentPhase}");
        Console.WriteLine($"Your health: {viewingPlayer.GetHealth()}");
        Console.WriteLine($"Your Biomass: {viewingPlayer.GetCurrentBiomass()}");
        Console.WriteLine($"Your Biomass cards: {viewingPlayer.Biomass.Size()}");
        Console.WriteLine("Your Biomass row:");
        foreach (CardInstance card in viewingPlayer.Biomass.GetCards())
        {
            string tapStatus = "untapped";
            if (card.IsTapped())
            {
                tapStatus = "tapped";
            }
            string faceStatus = "face-down";
            if (card.IsFaceUp())
            {
                faceStatus = "face-up";
            }
            Console.WriteLine($"  ID {card.GetInstanceID()} | production {card.GetBiomassProduction()} | {tapStatus} | {faceStatus}");
        }
        Console.WriteLine("Cards in play:");
        if (game.Board.CardsInPlay.Count == 0)
        {
            Console.WriteLine("  (none)");
        }
        foreach (CardInstance card in game.Board.CardsInPlay)
        {
            PlayerState? controller = game.Board.GetController(card);
            if (controller == null)
            {
                continue;
            }
            Console.WriteLine($"  {GetPlayerName(controller, playerOne, playerTwo)} | " + $"ID {card.GetInstanceID()} | {card.GetCardName()} | " + $"{card.GetCurrentBiome()}");
            if (card.GetCardType() == CardType.Dino)
            {
                Console.WriteLine($"    HP {card.GetCurrentHealth()}/{card.GetMaxHealth()} | " + $"ATK {card.GetCurrentAttack()} | DEF {card.GetCurrentDefense()} | " + $"Tapped: {card.IsTapped()}");
            }
        }
        Console.WriteLine("Your hand:");
        foreach (CardInstance card in viewingPlayer.Hand.GetCards())
        {
            Console.WriteLine($"  ID {card.GetInstanceID()} | {card.GetCardName()}");
        }
    }

    private bool TryParsePlayableBiome(string text, out BiomeType biome)
    {
        if (!Enum.TryParse<BiomeType>(text, true, out biome))
        {
            return false;
        }
        if (!Enum.IsDefined(typeof(BiomeType), biome))
        {
            return false;
        }
        return Biome.IsPlayableBiome(biome);
    }

    private CardInstance? FindCardControlledBy(GameInstance game, PlayerState player, long instanceID)
    {
        foreach (CardInstance card in game.Board.GetCardsControlledBy(player))
        {
            if (card.GetInstanceID() == instanceID)
            {
                return card;
            }
        }
        return null;
    }
}