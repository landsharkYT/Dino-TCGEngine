public sealed class GameEngine
{
    private const string InstantCommandSyntax = "instant <instanceID> [target <targetID>] [selected <cardID>] [biome <biome>] [move <dinosaurID>:<biome>] [move <dinosaurID>:<biome>] [moves none]";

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
                PendingCardChoice? pendingChoice = game.GetPendingCardChoice(playerOne);
                if (pendingChoice == null)
                {
                    pendingChoice = game.GetPendingCardChoice(playerTwo);
                }
                if (pendingChoice != null)
                {
                    if (!HandlePendingCardChoice(game, pendingChoice, playerOne, playerTwo))
                    {
                        return;
                    }
                    continue;
                }
                PlayerState? priorityPlayer = game.GetPriorityPlayer();

                if (priorityPlayer == null)
                {
                    Console.WriteLine("Response window has no priority player.");
                    return;
                }
                PrintPlayerView(game, priorityPlayer, playerOne, playerTwo);
                Console.WriteLine($"Turn {game.GetTurnCount}, response priority: {GetPlayerName(priorityPlayer, playerOne, playerTwo)}. Type pass, {InstantCommandSyntax}, or quit.");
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
                string[] responseParts = responseCommand.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (responseParts.Length > 0 && responseParts[0].Equals("instant", StringComparison.OrdinalIgnoreCase))
                {
                    HandleInstantCommand(game, priorityPlayer, responseParts);
                    continue;
                }
                Console.WriteLine("Unknown response command.");
                continue;
            }
            if (game.GetCurrentPhase == GameInstance.GamePhases.Combat && game.CombatState.Step == GameInstance.CombatStep.DeclareBlockers)
            {
                PlayerState? defender = game.GetNonActivePlayer();
                if (defender == null)
                {
                    Console.WriteLine("Combat has no defending player.");
                    return;
                }
                if (!HandleBlockerDeclaration(game, activePlayer, defender, playerOne, playerTwo))
                {
                    return;
                }
                continue;
            }
            PrintPlayerView(game, activePlayer, playerOne, playerTwo);
            bool mustDiscard = game.GetCurrentPhase == GameInstance.GamePhases.Cleanup && activePlayer.Hand.Size() > 9;
            string commandPrompt = "Type advance, biomass <instanceID>, tap <instanceID>, phenomenon <instanceID>, adapt <adaptationID> <hostID>, play <instanceID> <biome> [targetID], play-biomass <instanceID> <biome> [targetID], unearthed <instanceID> <biome> [targetID], migrate <instanceID> <biome>, attack <ID> [ID ...] or attack none, resolve, or quit.";
            if (mustDiscard)
            {
                commandPrompt = "Use discard <instanceID> until you have nine cards, then advance to end the turn. Type quit to exit.";
            }
            Console.WriteLine($"Turn {game.GetTurnCount}, {GetPlayerName(activePlayer, playerOne, playerTwo)}, {game.GetCurrentPhase}. {commandPrompt}");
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
                    if (mustDiscard)
                    {
                        Console.WriteLine("Discard down to nine cards before advancing.");
                    }
                    else
                    {
                        Console.WriteLine("Phase advance was rejected. The phase may require an action or resolution.");
                    }
                }
                continue;
            }
            if (command.Equals("resolve", StringComparison.OrdinalIgnoreCase))
            {
                if (!game.ResolveCombat())
                {
                    Console.WriteLine("Combat is not ready to resolve.");
                }
                continue;
            }
            string[] commandParts = command.Split(' ',StringSplitOptions.RemoveEmptyEntries);
            if (commandParts.Length > 0 && commandParts[0].Equals("discard", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 2)
                {
                    Console.WriteLine("Usage: discard <instanceID>");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    Console.WriteLine("Enter a valid instance ID to discard.");
                    continue;
                }
                CardInstance? card = activePlayer.Hand.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (card == null)
                {
                    Console.WriteLine("That instance ID is not in your hand.");
                    continue;
                }
                if (!game.DiscardCard(activePlayer, card))
                {
                    Console.WriteLine("You can discard only during Cleanup while you have more than nine cards and no effects are pending.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("phenomenon", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 2)
                {
                    Console.WriteLine("Usage: phenomenon <instanceID>");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    Console.WriteLine("Usage: phenomenon <instanceID>");
                    continue;
                }
                CardInstance? phenomenon = activePlayer.Hand.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (phenomenon == null || phenomenon.GetCardType() != CardType.Phenomenon)
                {
                    Console.WriteLine("That ID is not a Phenomenon in your hand.");
                    continue;
                }
                if (!game.PlayCard(activePlayer, phenomenon, BiomeType.None))
                {
                    Console.WriteLine("Phenomenon play was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("adapt", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 3)
                {
                    Console.WriteLine("Usage: adapt <adaptationID> <hostID>");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long adaptationID) || !long.TryParse(commandParts[2], out long hostID))
                {
                    Console.WriteLine("Usage: adapt <adaptationID> <hostID>");
                    continue;
                }
                CardInstance? adaptation = activePlayer.Hand.SearchCard(candidate => candidate.GetInstanceID() == adaptationID);
                if (adaptation == null || adaptation.GetCardType() != CardType.Adaptation)
                {
                    Console.WriteLine("That ID is not an Adaptation in your hand.");
                    continue;
                }
                CardInstance? host = FindCardControlledBy(game, activePlayer, hostID);
                if (host == null || host.GetCardType() != CardType.Dino)
                {
                    Console.WriteLine("The host ID must be one of your dinosaurs in play.");
                    continue;
                }
                if (!game.PlayAdaptation(activePlayer, adaptation, host))
                {
                    Console.WriteLine("Adaptation play was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("biomass", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 2)
                {
                    Console.WriteLine("Usage: biomass <instanceID>");
                    continue;
                }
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
            if (commandParts.Length > 0 && commandParts[0].Equals("tap", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 2)
                {
                    Console.WriteLine("Usage: tap <instanceID>");
                    continue;
                }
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
            if (commandParts.Length > 0 && commandParts[0].Equals("play", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 3 && commandParts.Length != 4)
                {
                    Console.WriteLine("Usage: play <instanceID> <biome> [targetID]");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    Console.WriteLine("Usage: play <instanceID> <biome> [targetID]");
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
                if (!TryFindEntryTarget(game, commandParts, out CardInstance? target))
                {
                    continue;
                }
                if (!game.PlayCard(activePlayer, card, biome, target))
                {
                    Console.WriteLine("Dinosaur play was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("play-biomass", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 3 && commandParts.Length != 4)
                {
                    Console.WriteLine("Usage: play-biomass <instanceID> <biome> [targetID]");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    Console.WriteLine("Usage: play-biomass <instanceID> <biome> [targetID]");
                    continue;
                }
                if (!TryParsePlayableBiome(commandParts[2], out BiomeType biome))
                {
                    Console.WriteLine("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                    continue;
                }
                CardInstance? card = activePlayer.Biomass.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (card == null)
                {
                    Console.WriteLine("That ID is not in your Biomass row.");
                    continue;
                }
                if (!TryFindEntryTarget(game, commandParts, out CardInstance? target))
                {
                    continue;
                }
                if (!game.PlayBiomassCard(activePlayer, card, biome, target))
                {
                    Console.WriteLine("Playing that Biomass card was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("unearthed", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 3 && commandParts.Length != 4)
                {
                    Console.WriteLine("Usage: unearthed <instanceID> <biome> [targetID]");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    Console.WriteLine("Usage: unearthed <instanceID> <biome> [targetID]");
                    continue;
                }
                if (!TryParsePlayableBiome(commandParts[2], out BiomeType biome))
                {
                    Console.WriteLine("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                    continue;
                }
                CardInstance? card = activePlayer.Tarpits.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (card == null)
                {
                    Console.WriteLine("That ID is not in your Tarpits.");
                    continue;
                }
                if (!TryFindEntryTarget(game, commandParts, out CardInstance? target))
                {
                    continue;
                }
                if (!game.PlayUnearthed(activePlayer, card, biome, target))
                {
                    Console.WriteLine("Unearthed play was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("migrate", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 3)
                {
                    Console.WriteLine("Usage: migrate <instanceID> <biome>");
                    continue;
                }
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
            if (commandParts.Length > 0 && commandParts[0].Equals("attack", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length < 2)
                {
                    Console.WriteLine("Usage: attack <instanceID> [instanceID ...] or attack none");
                    continue;
                }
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
    private void HandleInstantCommand(GameInstance game, PlayerState player, string[] commandParts)
    {
        if (commandParts.Length < 2 || (commandParts.Length - 2) % 2 != 0)
        {
            Console.WriteLine($"Usage: {InstantCommandSyntax}");
            return;
        }
        if (!long.TryParse(commandParts[1], out long instantID))
        {
            Console.WriteLine("Enter a valid Instant instance ID.");
            return;
        }
        CardInstance? instant = player.Hand.SearchCard(card => card.GetInstanceID() == instantID);
        if (instant == null || instant.GetCardType() != CardType.Instant)
        {
            Console.WriteLine("That ID is not an Instant in your hand.");
            return;
        }
        CardInstance? target = null;
        CardInstance? selectedCard = null;
        BiomeType? selectedBiome = null;
        List<DinosaurMigrationChoice>? migrationChoices = null;
        bool noMigrationChoicesSpecified = false;
        for (int index = 2; index < commandParts.Length; index += 2)
        {
            string option = commandParts[index];
            string value = commandParts[index + 1];
            if (option.Equals("biome", StringComparison.OrdinalIgnoreCase))
            {
                if (selectedBiome.HasValue)
                {
                    Console.WriteLine("Specify only one biome.");
                    return;
                }
                if (!TryParsePlayableBiome(value, out BiomeType biome))
                {
                    Console.WriteLine("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                    return;
                }
                selectedBiome = biome;
                continue;
            }
            if (option.Equals("moves", StringComparison.OrdinalIgnoreCase))
            {
                if (!value.Equals("none", StringComparison.OrdinalIgnoreCase) || migrationChoices != null)
                {
                    Console.WriteLine("Use moves none by itself, or specify one or two move choices.");
                    return;
                }
                migrationChoices = new List<DinosaurMigrationChoice>();
                noMigrationChoicesSpecified = true;
                continue;
            }
            if (option.Equals("move", StringComparison.OrdinalIgnoreCase))
            {
                if (noMigrationChoicesSpecified)
                {
                    Console.WriteLine("Do not combine moves none with move choices.");
                    return;
                }
                if (migrationChoices == null)
                {
                    migrationChoices = new List<DinosaurMigrationChoice>();
                }
                if (migrationChoices.Count >= 2)
                {
                    Console.WriteLine("Desperate Migration accepts at most two move choices.");
                    return;
                }
                string[] moveParts = value.Split(':');
                if (moveParts.Length != 2 || !long.TryParse(moveParts[0], out long dinosaurID) || !TryParsePlayableBiome(moveParts[1], out BiomeType destination))
                {
                    Console.WriteLine("Use move <dinosaurID>:<biome>.");
                    return;
                }
                CardInstance? dinosaur = FindCardControlledBy(game, player, dinosaurID);
                if (dinosaur == null || dinosaur.GetCardType() != CardType.Dino)
                {
                    Console.WriteLine("Each move choice must name one of your dinosaurs in play.");
                    return;
                }
                migrationChoices.Add(new DinosaurMigrationChoice(dinosaur, destination));
                continue;
            }
            if (!long.TryParse(value, out long choiceID))
            {
                Console.WriteLine("Enter a valid card instance ID for each choice.");
                return;
            }
            if (option.Equals("target", StringComparison.OrdinalIgnoreCase))
            {
                if (target != null)
                {
                    Console.WriteLine("Specify only one target.");
                    return;
                }
                target = FindCardInPlayByID(game, choiceID);
                if (target == null)
                {
                    Console.WriteLine("That target ID is not a card in play.");
                    return;
                }
                continue;
            }
            if (option.Equals("selected", StringComparison.OrdinalIgnoreCase))
            {
                if (selectedCard != null)
                {
                    Console.WriteLine("Specify only one selected card.");
                    return;
                }
                selectedCard = FindCardForInstantSelection(game, player, choiceID);
                if (selectedCard == null)
                {
                    Console.WriteLine("That ID is not in your Hand, your Tarpits, or in play.");
                    return;
                }
                continue;
            }
            Console.WriteLine($"Usage: {InstantCommandSyntax}");
            return;
        }
        if (!game.PlayMappedInstant(player, instant, target, selectedCard, selectedBiome, migrationChoices))
        {
            Console.WriteLine("Instant play was rejected.");
        }
    }
    private CardInstance? FindCardForInstantSelection(GameInstance game, PlayerState player, long instanceID)
    {
        CardInstance? card = FindCardInPlayByID(game, instanceID);
        if (card != null)
        {
            return card;
        }
        card = player.Hand.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
        if (card != null)
        {
            return card;
        }
        return player.Tarpits.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
    }
    private bool HandlePendingCardChoice(GameInstance game, PendingCardChoice choice, PlayerState playerOne, PlayerState playerTwo)
    {
        PlayerState chooser = choice.Controller;
        PrintPlayerView(game, chooser, playerOne, playerTwo);
        Console.WriteLine(choice.Prompt);
        Console.WriteLine("Available cards:");
        foreach (CardInstance card in choice.VisibleCards)
        {
            string selectionStatus = "visible only";
            if (choice.SelectableCards.Contains(card))
            {
                selectionStatus = "selectable";
            }
            Console.WriteLine($"  ID {card.GetInstanceID()} | {card.GetCardName()} | {selectionStatus}");
        }
        if (choice.AllowsNoSelection)
        {
            Console.WriteLine("Type choose <instanceID> or choose none.");
        }
        else
        {
            Console.WriteLine("Type choose <instanceID>.");
        }
        string? command = Console.ReadLine();
        if (command == null || command.Equals("quit", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        string[] commandParts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (commandParts.Length != 2 || !commandParts[0].Equals("choose", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Usage: choose <instanceID>");
            return true;
        }
        if (commandParts[1].Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            if (!choice.AllowsNoSelection)
            {
                Console.WriteLine("This choice requires selecting a card.");
                return true;
            }
            if (!game.SubmitPendingCardChoice(chooser, null))
            {
                Console.WriteLine("The no-card choice was rejected.");
            }
            return true;
        }
        if (!long.TryParse(commandParts[1], out long selectedInstanceID))
        {
            Console.WriteLine("Enter a valid selectable card ID.");
            return true;
        }
        CardInstance? selectedCard = null;
        foreach (CardInstance card in choice.SelectableCards)
        {
            if (card.GetInstanceID() == selectedInstanceID)
            {
                selectedCard = card;
                break;
            }
        }
        if (selectedCard == null)
        {
            Console.WriteLine("That card is not selectable for this choice.");
            return true;
        }
        if (!game.SubmitPendingCardChoice(chooser, selectedCard))
        {
            Console.WriteLine("Card choice was rejected.");
        }
        return true;
    }
    private bool HandleBlockerDeclaration(GameInstance game, PlayerState attackerPlayer, PlayerState defender, PlayerState playerOne, PlayerState playerTwo)
    {
        PrintPlayerView(game, defender, playerOne, playerTwo);
        Console.WriteLine($"{GetPlayerName(defender, playerOne, playerTwo)}: " + "type block <attackerID> <blockerID>, block-done, or quit.");
        string? command = Console.ReadLine();
        if (command == null || command.Equals("quit", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        string[] commandParts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (commandParts.Length == 1 && commandParts[0].Equals("block-done", StringComparison.OrdinalIgnoreCase))
        {
            if (!game.FinishBlockerDeclaration())
            {
                Console.WriteLine("Blocker declaration cannot finish yet.");
            }
            return true;
        }
        if (commandParts.Length != 3 || !commandParts[0].Equals("block", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Usage: block <attackerID> <blockerID>");
            return true;
        }
        if (!long.TryParse(commandParts[1], out long attackerID) || !long.TryParse(commandParts[2], out long blockerID))
        {
            Console.WriteLine("Both IDs must be valid instance IDs.");
            return true;
        }
        CardInstance? attacker = FindCardControlledBy(game, attackerPlayer, attackerID);
        CardInstance? blocker = FindCardControlledBy(game, defender, blockerID);
        if (attacker == null || attacker.GetCardType() != CardType.Dino)
        {
            Console.WriteLine("That attacker ID is not an opposing dinosaur in play.");
            return true;
        }
        if (blocker == null || blocker.GetCardType() != CardType.Dino)
        {
            Console.WriteLine("That blocker ID is not one of your dinosaurs in play.");
            return true;
        }
        if (!game.DeclareBlocker(defender, attacker, blocker))
        {
            Console.WriteLine("That block was rejected.");
        }
        return true;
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
        Console.WriteLine("Your Tarpits:");
        if (viewingPlayer.Tarpits.Size() == 0)
        {
            Console.WriteLine("  (empty)");
        }
        foreach (CardInstance card in viewingPlayer.Tarpits.GetCards())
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
    private bool TryFindEntryTarget(GameInstance game, string[] commandParts, out CardInstance? target)
    {
        target = null;
        if (commandParts.Length == 3)
        {
            return true;
        }
        if (!long.TryParse(commandParts[3], out long targetID))
        {
            Console.WriteLine("The target ID must be a valid instance ID.");
            return false;
        }
        target = FindCardInPlayByID(game, targetID);
        if (target == null)
        {
            Console.WriteLine("That target ID is not a card in play.");
            return false;
        }
        return true;
    }
    private CardInstance? FindCardInPlayByID(GameInstance game, long instanceID)
    {
        foreach (CardInstance card in game.Board.CardsInPlay)
        {
            if (card.GetInstanceID() == instanceID)
            {
                return card;
            }
        }
        return null;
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
