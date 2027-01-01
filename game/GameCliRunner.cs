using System.Text;
using System.Threading;
using System.Threading.Tasks;

public sealed class GameCliRunner
{
    private const string InstantCommandSyntax = "instant <instanceID> [target <targetID>] [selected <cardID>] [biome <biome>] [move <dinosaurID>:<biome>] [move <dinosaurID>:<biome>] [moves none]";
    private const string AttackCommandSyntax = "attack <attackerID> [attackerID ...] [devastate <attackerID> <phenomenonID>] [grappler <attackerID> <enemyDinoID>] [hunter <attackerID> <enemyDinoID>] or attack none";
    private const string BlockCommandSyntax = "block <attackerID> <blockerID> [grappler <targetID>] [tenontosaurus <sourceID> ...] [trilobite <blockerID>]";
    private readonly GameStatePrinter _statePrinter = new GameStatePrinter();
    private readonly IPlayerCommandSource _playerOneCommandSource;
    private readonly IPlayerCommandSource _playerTwoCommandSource;

    private sealed record CommandReadResult(MatchRunResult? Stop, string Command);

    public GameCliRunner(IPlayerCommandSource playerOneCommandSource, IPlayerCommandSource playerTwoCommandSource)
    {
        ArgumentNullException.ThrowIfNull(playerOneCommandSource);
        ArgumentNullException.ThrowIfNull(playerTwoCommandSource);
        _playerOneCommandSource = playerOneCommandSource;
        _playerTwoCommandSource = playerTwoCommandSource;
    }
    public async Task<MatchRunResult> RunAsync(GameInstance game, PlayerState playerOne, PlayerState playerTwo, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(playerOne);
        ArgumentNullException.ThrowIfNull(playerTwo);
        try
        {
            if (game.GetCurrentGameStatus == GameInstance.GameStatus.mulligan)
            {
                MatchRunResult? stop = await ResolveOpeningMulligansAsync(game, playerOne, playerTwo, cancellationToken);
                if (stop != null)
                {
                    return stop;
                }
            }
            return await RunMatchLoopAsync(game, playerOne, playerTwo, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new MatchRunResult(MatchRunOutcome.Interrupted, "Match was cancelled.");
        }
    }
    private IPlayerCommandSource GetCommandSource(PlayerState player, PlayerState playerOne, PlayerState playerTwo)
    {
        if (player == playerOne)
        {
            return _playerOneCommandSource;
        }
        if (player == playerTwo)
        {
            return _playerTwoCommandSource;
        }
        throw new InvalidOperationException("The decision maker is not part of this game.");
    }
    private static async Task<CommandReadResult> ReadCommandAsync(IPlayerCommandSource source, string observation, string prompt, string decision, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CommandSourceResult result = await source.GetCommandAsync(observation, prompt, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        string command = string.Empty;
        if (result.Command != null)
        {
            command = result.Command;
        }
        if (result.Status == CommandSourceStatus.Command)
        {
            if (!string.IsNullOrWhiteSpace(command))
            {
                return new CommandReadResult(null, command);
            }
            return new CommandReadResult(new MatchRunResult(MatchRunOutcome.Failed, $"Command source returned an empty command during {decision}."), command);
        }
        if (result.Status == CommandSourceStatus.EndOfInput)
        {
            return new CommandReadResult(new MatchRunResult(MatchRunOutcome.Interrupted, $"Input ended during {decision}."), command);
        }
        if (result.Status == CommandSourceStatus.Quit)
        {
            return new CommandReadResult(new MatchRunResult(MatchRunOutcome.Interrupted, $"Player quit during {decision}."), command);
        }
        if (result.Status == CommandSourceStatus.Disconnected)
        {
            return new CommandReadResult(new MatchRunResult(MatchRunOutcome.Disconnected, result.Detail), command);
        }
        if (result.Status == CommandSourceStatus.Failed)
        {
            return new CommandReadResult(new MatchRunResult(MatchRunOutcome.Failed, result.Detail), command);
        }
        return new CommandReadResult(new MatchRunResult(MatchRunOutcome.Failed, $"Command source returned an unknown status during {decision}: {result.Status}."), command);
    }
    private async Task<MatchRunResult> RunMatchLoopAsync(GameInstance game, PlayerState playerOne, PlayerState playerTwo, CancellationToken cancellationToken)
    {
        while (game.GetCurrentGameStatus == GameInstance.GameStatus.active)
        {
            PlayerState? activePlayer = game.GetActivePlayer();
            if (activePlayer == null)
            {
                return new MatchRunResult(MatchRunOutcome.Failed, "Game has no active player.");
            }
            PendingCardChoice? pendingChoice = game.GetPendingCardChoice(playerOne);
            if (pendingChoice == null)
            {
                pendingChoice = game.GetPendingCardChoice(playerTwo);
            }
            if (pendingChoice != null)
            {
                MatchRunResult? choiceStop = await HandlePendingCardChoiceAsync(game, pendingChoice, playerOne, playerTwo, cancellationToken);
                if (choiceStop != null)
                {
                    return choiceStop;
                }
                continue;
            }
            PendingBiomeChoice? biomeChoice = game.GetPendingBiomeChoice(playerOne) ?? game.GetPendingBiomeChoice(playerTwo);
            if (biomeChoice != null)
            {
                MatchRunResult? choiceStop = await HandlePendingBiomeChoiceAsync(game, biomeChoice, playerOne, playerTwo, cancellationToken);
                if (choiceStop != null)
                {
                    return choiceStop;
                }
                continue;
            }
            if (game.IsResponseWindowOpen())
            {
                PlayerState? priorityPlayer = game.GetPriorityPlayer();

                if (priorityPlayer == null)
                {
                    return new MatchRunResult(MatchRunOutcome.Failed, "Response window has no priority player.");
                }
                IPlayerCommandSource priorityCommandSource = GetCommandSource(priorityPlayer, playerOne, playerTwo);
                string responseObservation = _statePrinter.RenderPlayerView(game, priorityPlayer, playerOne, playerTwo);
                string responsePrompt = $"Turn {game.GetTurnCount}, response priority: {_statePrinter.GetPlayerName(priorityPlayer, playerOne, playerTwo)}. Type pass, tap <instanceID>, play <instanceID> <biome> [targetID], play-biomass <instanceID> <biome> [targetID], {InstantCommandSyntax}, use repair <sourceID> <targetID>, use runner <sourceID> <biome>, or quit.";
                CommandReadResult responseRead = await ReadCommandAsync(priorityCommandSource, responseObservation, responsePrompt, "response priority", cancellationToken);
                if (responseRead.Stop != null)
                {
                    return responseRead.Stop;
                }
                string responseCommand = responseRead.Command;
                if (responseCommand.Equals("pass", StringComparison.OrdinalIgnoreCase))
                {
                    if (!game.PassPriority(priorityPlayer))
                    {
                        priorityCommandSource.ReceiveFeedback("Priority pass was rejected.");
                    }
                    continue;
                }
                string[] responseParts = responseCommand.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (responseParts.Length > 0 && responseParts[0].Equals("tap", StringComparison.OrdinalIgnoreCase))
                {
                    HandleTapBiomassCommand(game, priorityPlayer, responseParts, priorityCommandSource);
                    continue;
                }
                if (responseParts.Length > 0 && (responseParts[0].Equals("play", StringComparison.OrdinalIgnoreCase) || responseParts[0].Equals("play-biomass", StringComparison.OrdinalIgnoreCase)))
                {
                    HandlePlayCardCommand(game, priorityPlayer, responseParts, priorityCommandSource);
                    continue;
                }
                if (responseParts.Length > 0 && responseParts[0].Equals("instant", StringComparison.OrdinalIgnoreCase))
                {
                    HandleInstantCommand(game, priorityPlayer, responseParts, priorityCommandSource);
                    continue;
                }
                if (responseParts.Length > 0 && responseParts[0].Equals("use", StringComparison.OrdinalIgnoreCase))
                {
                    HandleActivatedAbilityCommand(game, priorityPlayer, responseParts, priorityCommandSource);
                    continue;
                }
                priorityCommandSource.ReceiveFeedback("Unknown response command.");
                continue;
            }
            if (game.GetCurrentPhase == GameInstance.GamePhases.Combat && game.CombatState.Step == GameInstance.CombatStep.DeclareBlockers)
            {
                PlayerState? defender = game.GetNonActivePlayer();
                if (defender == null)
                {
                    return new MatchRunResult(MatchRunOutcome.Failed, "Combat has no defending player.");
                }
                MatchRunResult? blockerStop = await HandleBlockerDeclarationAsync(game, activePlayer, defender, playerOne, playerTwo, cancellationToken);
                if (blockerStop != null)
                {
                    return blockerStop;
                }
                continue;
            }
            IPlayerCommandSource commandSource = GetCommandSource(activePlayer, playerOne, playerTwo);
            string observation = _statePrinter.RenderPlayerView(game, activePlayer, playerOne, playerTwo);
            bool mustDiscard = game.GetCurrentPhase == GameInstance.GamePhases.Cleanup && activePlayer.Hand.Size() > 9;
            string respondSyntax = string.Empty;
            if (game.GetCurrentPhase == GameInstance.GamePhases.Main)
            {
                respondSyntax = "respond, ";
            }
            string commandPrompt = $"Type advance, {respondSyntax}biomass <instanceID>, tap <instanceID>, phenomenon <instanceID>, adapt <adaptationID> <hostID>, play <instanceID> <biome> [targetID], play-biomass <instanceID> <biome> [targetID], unearthed <instanceID> <biome> [targetID], migrate <instanceID> <biome>, use archelon <sourceID>, use dilophosaurus <sourceID> <targetID>, use corythosaurus <sourceID> <herbivoreID> <biome>, use maiasaura <sourceID> <keen-eyes|defense>, use majungasaurus <sourceID> <tarpitsDinosaurID>, use oviraptor <sourceID> <targetID>, use repair <sourceID> <targetID>, use runner <sourceID> <biome>, use scavenge <sourceID> <tarpitsCardID>, {AttackCommandSyntax}, resolve, or quit.";
            if (mustDiscard)
            {
                commandPrompt = "Use discard <instanceID> until you have nine cards, then advance to end the turn. Type quit to exit.";
            }
            string prompt = $"Turn {game.GetTurnCount}, {_statePrinter.GetPlayerName(activePlayer, playerOne, playerTwo)}, {game.GetCurrentPhase}. {commandPrompt}";
            CommandReadResult turnRead = await ReadCommandAsync(commandSource, observation, prompt, "the turn", cancellationToken);
            if (turnRead.Stop != null)
            {
                return turnRead.Stop;
            }
            string command = turnRead.Command;
            if (command.Equals("respond", StringComparison.OrdinalIgnoreCase))
            {
                if (!game.RequestMainPhaseResponseWindow(activePlayer))
                {
                    commandSource.ReceiveFeedback("A response window cannot be opened now.");
                }
                continue;
            }
            if (command.Equals("advance", StringComparison.OrdinalIgnoreCase))
            {
                if (!game.AdvancePhase())
                {
                    if (mustDiscard)
                    {
                        commandSource.ReceiveFeedback("Discard down to nine cards before advancing.");
                    }
                    else
                    {
                        commandSource.ReceiveFeedback("Phase advance was rejected. The phase may require an action or resolution.");
                    }
                }
                continue;
            }
            if (command.Equals("resolve", StringComparison.OrdinalIgnoreCase))
            {
                if (!game.ResolveCombat())
                {
                    commandSource.ReceiveFeedback("Combat is not ready to resolve.");
                }
                continue;
            }
            string[] commandParts = command.Split(' ',StringSplitOptions.RemoveEmptyEntries);
            if (commandParts.Length > 0 && commandParts[0].Equals("use", StringComparison.OrdinalIgnoreCase))
            {
                HandleActivatedAbilityCommand(game, activePlayer, commandParts, commandSource);
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("discard", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 2)
                {
                    commandSource.ReceiveFeedback("Usage: discard <instanceID>");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    commandSource.ReceiveFeedback("Enter a valid instance ID to discard.");
                    continue;
                }
                CardInstance? card = activePlayer.Hand.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (card == null)
                {
                    commandSource.ReceiveFeedback("That instance ID is not in your hand.");
                    continue;
                }
                if (!game.DiscardCard(activePlayer, card))
                {
                    commandSource.ReceiveFeedback("You can discard only during Cleanup while you have more than nine cards and no effects are pending.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("phenomenon", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 2)
                {
                    commandSource.ReceiveFeedback("Usage: phenomenon <instanceID>");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    commandSource.ReceiveFeedback("Usage: phenomenon <instanceID>");
                    continue;
                }
                CardInstance? phenomenon = activePlayer.Hand.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (phenomenon == null || phenomenon.GetCardType() != CardType.Phenomenon)
                {
                    commandSource.ReceiveFeedback("That ID is not a Phenomenon in your hand.");
                    continue;
                }
                if (!game.PlayCard(activePlayer, phenomenon, BiomeType.None))
                {
                    commandSource.ReceiveFeedback("Phenomenon play was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("adapt", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 3)
                {
                    commandSource.ReceiveFeedback("Usage: adapt <adaptationID> <hostID>");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long adaptationID) || !long.TryParse(commandParts[2], out long hostID))
                {
                    commandSource.ReceiveFeedback("Usage: adapt <adaptationID> <hostID>");
                    continue;
                }
                CardInstance? adaptation = activePlayer.Hand.SearchCard(candidate => candidate.GetInstanceID() == adaptationID);
                if (adaptation == null || adaptation.GetCardType() != CardType.Adaptation)
                {
                    commandSource.ReceiveFeedback("That ID is not an Adaptation in your hand.");
                    continue;
                }
                CardInstance? host = FindCardInPlayByID(game, hostID);
                if (host == null || host.GetCardType() != CardType.Dino)
                {
                    commandSource.ReceiveFeedback("The host ID must be a dinosaur in play.");
                    continue;
                }
                if (!game.PlayAdaptation(activePlayer, adaptation, host))
                {
                    commandSource.ReceiveFeedback("Adaptation play was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("biomass", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 2)
                {
                    commandSource.ReceiveFeedback("Usage: biomass <instanceID>");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    commandSource.ReceiveFeedback("Usage: biomass <instanceID>");
                    continue;
                }
                CardInstance? card = activePlayer.Hand.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (card == null)
                {
                    commandSource.ReceiveFeedback("That instance ID is not in your hand.");
                    continue;
                }
                if (!game.BiomassCard(activePlayer, card))
                {
                    commandSource.ReceiveFeedback("Biomass placement was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("tap", StringComparison.OrdinalIgnoreCase))
            {
                HandleTapBiomassCommand(game, activePlayer, commandParts, commandSource);
                continue;
            }
            if (commandParts.Length > 0 && (commandParts[0].Equals("play", StringComparison.OrdinalIgnoreCase) || commandParts[0].Equals("play-biomass", StringComparison.OrdinalIgnoreCase)))
            {
                HandlePlayCardCommand(game, activePlayer, commandParts, commandSource);
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("unearthed", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 3 && commandParts.Length != 4)
                {
                    commandSource.ReceiveFeedback("Usage: unearthed <instanceID> <biome> [targetID]");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    commandSource.ReceiveFeedback("Usage: unearthed <instanceID> <biome> [targetID]");
                    continue;
                }
                if (!TryParsePlayableBiome(commandParts[2], out BiomeType biome))
                {
                    commandSource.ReceiveFeedback("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                    continue;
                }
                CardInstance? card = activePlayer.Tarpits.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
                if (card == null)
                {
                    commandSource.ReceiveFeedback("That ID is not in your Tarpits.");
                    continue;
                }
                bool chooseAfterEntry = EntryTargetDeclarationEffect.AppliesTo(card);
                if (chooseAfterEntry && commandParts.Length == 4)
                {
                    commandSource.ReceiveFeedback("Swallow Whole and Intimidate targets are chosen after play. Omit targetID.");
                    continue;
                }
                if (!TryFindEntryTarget(game, commandParts, commandSource, out CardInstance? target))
                {
                    continue;
                }
                if (!game.PlayUnearthed(activePlayer, card, biome, target))
                {
                    commandSource.ReceiveFeedback("Unearthed play was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("migrate", StringComparison.OrdinalIgnoreCase))
            {
                if (commandParts.Length != 3)
                {
                    commandSource.ReceiveFeedback("Usage: migrate <instanceID> <biome>");
                    continue;
                }
                if (!long.TryParse(commandParts[1], out long instanceID))
                {
                    commandSource.ReceiveFeedback("Usage: migrate <instanceID> <biome>");
                    continue;
                }
                if (!TryParsePlayableBiome(commandParts[2], out BiomeType destination))
                {
                    commandSource.ReceiveFeedback("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                    continue;
                }
                CardInstance? card = FindCardControlledBy(game, activePlayer, instanceID);
                if (card == null || card.GetCardType() != CardType.Dino)
                {
                    commandSource.ReceiveFeedback("That ID is not one of your dinosaurs in play.");
                    continue;
                }
                if (!game.MigrateCard(activePlayer, card, destination))
                {
                    commandSource.ReceiveFeedback("Migration was rejected.");
                }
                continue;
            }
            if (commandParts.Length > 0 && commandParts[0].Equals("attack", StringComparison.OrdinalIgnoreCase))
            {
                HandleAttackCommand(game, activePlayer, commandParts, commandSource);
                continue;
            }
            commandSource.ReceiveFeedback("Unknown command.");
        }
        return GetResultFromGame(game, playerOne, playerTwo);
    }
    private MatchRunResult GetResultFromGame(GameInstance game, PlayerState playerOne, PlayerState playerTwo)
    {
        if (game.GetCurrentGameStatus == GameInstance.GameStatus.draw)
        {
            return new MatchRunResult(MatchRunOutcome.Draw);
        }
        if (game.GetCurrentGameStatus == GameInstance.GameStatus.won)
        {
            PlayerState? winner = game.GetWinningPlayer();
            if (winner == playerOne)
            {
                return new MatchRunResult(MatchRunOutcome.PlayerOneWon);
            }
            if (winner == playerTwo)
            {
                return new MatchRunResult(MatchRunOutcome.PlayerTwoWon);
            }
            return new MatchRunResult(MatchRunOutcome.Failed, "Game status is won, but the winner is not either match player.");
        }
        return new MatchRunResult(MatchRunOutcome.Failed, $"Match runner stopped with game status {game.GetCurrentGameStatus}.");
    }
    private void HandleActivatedAbilityCommand(GameInstance game, PlayerState player, string[] commandParts, IPlayerCommandSource commandSource)
    {
        if (commandParts.Length < 2)
        {
            commandSource.ReceiveFeedback("Usage: use archelon <sourceID>, use dilophosaurus <sourceID> <targetID>, use corythosaurus <sourceID> <herbivoreID> <biome>, use maiasaura <sourceID> <keen-eyes|defense>, use majungasaurus <sourceID> <tarpitsDinosaurID>, use oviraptor <sourceID> <targetID>, use repair <sourceID> <targetID>, use runner <sourceID> <biome>, or use scavenge <sourceID> <tarpitsCardID>");
            return;
        }
        if (commandParts[1].Equals("archelon", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 3 || !long.TryParse(commandParts[2], out long archelonSourceID))
            {
                commandSource.ReceiveFeedback("Usage: use archelon <sourceID>");
                return;
            }
            CardInstance? archelonSource = FindCardControlledBy(game, player, archelonSourceID);
            if (archelonSource == null || archelonSource.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Archelon requires one of your Dinosaurs in play.");
                return;
            }
            if (!game.UseArchelon(player, archelonSource))
            {
                commandSource.ReceiveFeedback("Archelon was rejected.");
            }
            return;
        }
        if (commandParts[1].Equals("dilophosaurus", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 4 || !long.TryParse(commandParts[2], out long dilophosaurusSourceID) || !long.TryParse(commandParts[3], out long dilophosaurusTargetID))
            {
                commandSource.ReceiveFeedback("Usage: use dilophosaurus <sourceID> <targetID>");
                return;
            }
            CardInstance? dilophosaurusSource = FindCardControlledBy(game, player, dilophosaurusSourceID);
            CardInstance? dilophosaurusTarget = FindCardInPlayByID(game, dilophosaurusTargetID);
            if (dilophosaurusSource == null || dilophosaurusSource.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Dilophosaurus requires one of your Dinosaurs in play.");
                return;
            }
            if (dilophosaurusTarget == null || dilophosaurusTarget.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("The target ID must be a Dinosaur in play.");
                return;
            }
            if (!game.UseDilophosaurus(player, dilophosaurusSource, dilophosaurusTarget))
            {
                commandSource.ReceiveFeedback("Dilophosaurus was rejected.");
            }
            return;
        }
        if (commandParts[1].Equals("corythosaurus", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 5 || !long.TryParse(commandParts[2], out long sourceID) || !long.TryParse(commandParts[3], out long targetID))
            {
                commandSource.ReceiveFeedback("Usage: use corythosaurus <sourceID> <herbivoreID> <biome>");
                return;
            }
            if (!TryParsePlayableBiome(commandParts[4], out BiomeType destination))
            {
                commandSource.ReceiveFeedback("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                return;
            }
            CardInstance? source = FindCardControlledBy(game, player, sourceID);
            CardInstance? target = FindCardInPlayByID(game, targetID);
            if (source == null || target == null)
            {
                commandSource.ReceiveFeedback("Corythosaurus needs your Dinosaur source and an in-play Dinosaur target.");
                return;
            }
            if (!game.UseCorythosaurus(player, source, target, destination))
            {
                commandSource.ReceiveFeedback("Corythosaurus was rejected.");
            }
            return;
        }
        if (commandParts[1].Equals("maiasaura", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 4 || !long.TryParse(commandParts[2], out long sourceID))
            {
                commandSource.ReceiveFeedback("Usage: use maiasaura <sourceID> <keen-eyes|defense>");
                return;
            }
            MaiasauraBenefit benefit;
            if (commandParts[3].Equals("keen-eyes", StringComparison.OrdinalIgnoreCase))
            {
                benefit = MaiasauraBenefit.KeenEyes;
            }
            else if (commandParts[3].Equals("defense", StringComparison.OrdinalIgnoreCase))
            {
                benefit = MaiasauraBenefit.Defense;
            }
            else
            {
                commandSource.ReceiveFeedback("Choose either keen-eyes or defense.");
                return;
            }
            CardInstance? source = FindCardControlledBy(game, player, sourceID);
            if (source == null || source.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Maiasaura requires one of your Dinosaurs in play.");
                return;
            }
            if (!game.UseMaiasaura(player, source, benefit))
            {
                commandSource.ReceiveFeedback("Maiasaura was rejected.");
            }
            return;
        }
        if (commandParts[1].Equals("majungasaurus", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 4 || !long.TryParse(commandParts[2], out long sourceID) || !long.TryParse(commandParts[3], out long tarpitsCardID))
            {
                commandSource.ReceiveFeedback("Usage: use majungasaurus <sourceID> <tarpitsDinosaurID>");
                return;
            }
            CardInstance? source = FindCardControlledBy(game, player, sourceID);
            if (source == null || source.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Majungasaurus requires one of your Dinosaurs in play.");
                return;
            }
            CardInstance? selectedCard = player.Tarpits.SearchCard(card => card.GetInstanceID() == tarpitsCardID);
            PlayerState? opponent = game.GetNonActivePlayer();
            if (selectedCard == null && opponent != null)
            {
                selectedCard = opponent.Tarpits.SearchCard(card => card.GetInstanceID() == tarpitsCardID);
            }
            if (selectedCard == null)
            {
                commandSource.ReceiveFeedback("That ID is not in either player's Tarpits.");
                return;
            }
            if (!game.UseMajungasaurus(player, source, selectedCard))
            {
                commandSource.ReceiveFeedback("Majungasaurus was rejected.");
            }
            return;
        }
        if (commandParts[1].Equals("repair", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 4 || !long.TryParse(commandParts[2], out long repairSourceID) || !long.TryParse(commandParts[3], out long repairTargetID))
            {
                commandSource.ReceiveFeedback("Usage: use repair <sourceID> <targetID>");
                return;
            }
            CardInstance? repairSource = FindCardControlledBy(game, player, repairSourceID);
            CardInstance? repairTarget = FindCardControlledBy(game, player, repairTargetID);
            if (repairSource == null || repairSource.GetCardType() != CardType.Dino || repairTarget == null || repairTarget.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Repair requires your Dinosaur source and your Dinosaur target to be in play.");
                return;
            }
            if (!game.UseRepair(player, repairSource, repairTarget))
            {
                commandSource.ReceiveFeedback("Repair was rejected.");
            }
            return;
        }
        if (commandParts[1].Equals("runner", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 4 || !long.TryParse(commandParts[2], out long runnerSourceID))
            {
                commandSource.ReceiveFeedback("Usage: use runner <sourceID> <biome>");
                return;
            }
            if (!TryParsePlayableBiome(commandParts[3], out BiomeType destination))
            {
                commandSource.ReceiveFeedback("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                return;
            }
            CardInstance? runnerSource = FindCardControlledBy(game, player, runnerSourceID);
            if (runnerSource == null || runnerSource.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Runner requires one of your Dinosaurs in play.");
                return;
            }
            if (!game.UseRunner(player, runnerSource, destination))
            {
                commandSource.ReceiveFeedback("Runner migration was rejected.");
            }
            return;
        }
        if (commandParts[1].Equals("scavenge", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 4 || !long.TryParse(commandParts[2], out long scavengeSourceID) || !long.TryParse(commandParts[3], out long scavengeTargetID))
            {
                commandSource.ReceiveFeedback("Usage: use scavenge <sourceID> <tarpitsCardID>");
                return;
            }
            CardInstance? scavengeSource = FindCardControlledBy(game, player, scavengeSourceID);
            CardInstance? scavengeTarget = player.Tarpits.SearchCard(card => card.GetInstanceID() == scavengeTargetID);
            if (scavengeSource == null || scavengeSource.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Scavenge requires one of your Dinosaurs in play.");
                return;
            }
            if (scavengeTarget == null)
            {
                commandSource.ReceiveFeedback("That target ID is not in your Tarpits.");
                return;
            }
            if (!game.UseScavenge(player, scavengeSource, scavengeTarget))
            {
                commandSource.ReceiveFeedback("Scavenge was rejected.");
            }
            return;
        }
        if (commandParts[1].Equals("oviraptor", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 4 || !long.TryParse(commandParts[2], out long oviraptorSourceID) || !long.TryParse(commandParts[3], out long oviraptorTargetID))
            {
                commandSource.ReceiveFeedback("Usage: use oviraptor <sourceID> <targetID>");
                return;
            }
            CardInstance? oviraptorSource = FindCardControlledBy(game, player, oviraptorSourceID);
            CardInstance? oviraptorTarget = FindCardControlledBy(game, player, oviraptorTargetID);
            if (oviraptorSource == null || oviraptorSource.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Oviraptor requires one of your Dinosaurs in play as the source.");
                return;
            }
            if (oviraptorTarget == null || oviraptorTarget.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Oviraptor requires another one of your Dinosaurs in play as the target.");
                return;
            }
            if (!game.UseOviraptor(player, oviraptorSource, oviraptorTarget))
            {
                commandSource.ReceiveFeedback("Oviraptor was rejected.");
            }
            return;
        }
        commandSource.ReceiveFeedback("Use archelon, dilophosaurus, corythosaurus, maiasaura, majungasaurus, oviraptor, repair, runner, or scavenge.");
    }
    private void HandleAttackCommand(GameInstance game, PlayerState player, string[] commandParts, IPlayerCommandSource commandSource)
    {
        if (commandParts.Length < 2)
        {
            commandSource.ReceiveFeedback($"Usage: {AttackCommandSyntax}");
            return;
        }
        if (game.GetCurrentPhase != GameInstance.GamePhases.Combat || game.CombatState.Step != GameInstance.CombatStep.DeclareAttackers)
        {
            commandSource.ReceiveFeedback("You can declare attackers only at the start of Combat.");
            return;
        }
        if (commandParts[1].Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            if (commandParts.Length != 2)
            {
                commandSource.ReceiveFeedback("Use attack none by itself.");
                return;
            }
            if (!game.DeclareAttackers(player, new List<CardInstance>()))
            {
                commandSource.ReceiveFeedback("Attacker declaration was rejected.");
            }
            return;
        }
        List<CardInstance> attackers = new List<CardInstance>();
        Dictionary<CardInstance, CardInstance> devastateTargets = new Dictionary<CardInstance, CardInstance>();
        Dictionary<CardInstance, CardInstance> grapplerTargets = new Dictionary<CardInstance, CardInstance>();
        Dictionary<CardInstance, CardInstance> hunterTargets = new Dictionary<CardInstance, CardInstance>();
        bool choicesStarted = false;
        bool invalidCommand = false;
        int index = 1;
        while (index < commandParts.Length)
        {
            string option = commandParts[index];
            bool isDevastate = option.Equals("devastate", StringComparison.OrdinalIgnoreCase);
            bool isGrappler = option.Equals("grappler", StringComparison.OrdinalIgnoreCase);
            bool isHunter = option.Equals("hunter", StringComparison.OrdinalIgnoreCase);
            if (isDevastate || isGrappler || isHunter)
            {
                choicesStarted = true;
                if (index + 2 >= commandParts.Length || !long.TryParse(commandParts[index + 1], out long sourceID) || !long.TryParse(commandParts[index + 2], out long targetID))
                {
                    invalidCommand = true;
                    break;
                }
                CardInstance? source = attackers.FirstOrDefault(attacker => attacker.GetInstanceID() == sourceID);
                CardInstance? target = FindCardInPlayByID(game, targetID);
                if (source == null || target == null)
                {
                    invalidCommand = true;
                    break;
                }
                if (isDevastate)
                {
                    if (!source.HasKeyword(Keywords.Devastate.Name) || !game.Board.IsCurrentPhenomenon(target) || !devastateTargets.TryAdd(source, target))
                    {
                        invalidCommand = true;
                        break;
                    }
                }
                else if (isGrappler)
                {
                    if (!IsValidGrapplerTarget(game, source, target) || !grapplerTargets.TryAdd(source, target))
                    {
                        invalidCommand = true;
                        break;
                    }
                }
                else
                {
                    PlayerState? defender = game.GetNonActivePlayer();
                    if (!source.HasKeyword(Keywords.Hunter.Name) || target.GetCardType() != CardType.Dino || defender == null || game.Board.GetController(target) != defender || !hunterTargets.TryAdd(source, target))
                    {
                        invalidCommand = true;
                        break;
                    }
                }
                index += 3;
                continue;
            }
            if (choicesStarted)
            {
                invalidCommand = true;
                break;
            }
            if (!long.TryParse(option, out long attackerID))
            {
                commandSource.ReceiveFeedback("Every attacker ID must be one of your dinosaurs in play.");
                return;
            }
            CardInstance? attackerCard = FindCardControlledBy(game, player, attackerID);
            if (attackerCard == null || attackerCard.GetCardType() != CardType.Dino)
            {
                commandSource.ReceiveFeedback("Every attacker ID must be one of your dinosaurs in play.");
                return;
            }
            attackers.Add(attackerCard);
            index++;
        }
        if (invalidCommand || attackers.Count == 0)
        {
            commandSource.ReceiveFeedback("Use your Dinosaur IDs first, followed by valid optional ability choices.");
            return;
        }
        if (!game.DeclareAttackers(player, attackers, devastateTargets, grapplerTargets, hunterTargets))
        {
            commandSource.ReceiveFeedback("Attacker declaration or an ability target was rejected.");
        }
    }
    private bool IsValidGrapplerTarget(GameInstance game, CardInstance source, CardInstance target)
    {
        return game.Board.CanGrapple(source, target);
    }
    private void HandleTapBiomassCommand(GameInstance game, PlayerState player, string[] parts, IPlayerCommandSource commandSource)
    {
        if (parts.Length != 2 || !long.TryParse(parts[1], out long instanceID))
        {
            commandSource.ReceiveFeedback("Usage: tap <instanceID>");
            return;
        }
        CardInstance? card = player.Biomass.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
        if (card == null)
        {
            commandSource.ReceiveFeedback("That ID is not in your Biomass row.");
            return;
        }
        if (!game.TapBiomassCard(player, card, usePhenomenonBiomassBonus: false))
        {
            commandSource.ReceiveFeedback("Tapping that Biomass card was rejected.");
        }
    }
    private void HandlePlayCardCommand(GameInstance game, PlayerState player, string[] parts, IPlayerCommandSource commandSource)
    {
        bool fromBiomass = parts[0].Equals("play-biomass", StringComparison.OrdinalIgnoreCase);
        string usage = "Usage: play <instanceID> <biome> [targetID]";
        string missingCard = "That instance ID is not in your hand.";
        if (fromBiomass)
        {
            usage = "Usage: play-biomass <instanceID> <biome> [targetID]";
            missingCard = "That ID is not in your Biomass row.";
        }
        if ((parts.Length != 3 && parts.Length != 4) || !long.TryParse(parts[1], out long instanceID))
        {
            commandSource.ReceiveFeedback(usage);
            return;
        }
        if (!TryParsePlayableBiome(parts[2], out BiomeType biome))
        {
            commandSource.ReceiveFeedback("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
            return;
        }
        CardInstance? card;
        if (fromBiomass)
        {
            card = player.Biomass.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
        }
        else
        {
            card = player.Hand.SearchCard(candidate => candidate.GetInstanceID() == instanceID);
        }
        if (card == null)
        {
            commandSource.ReceiveFeedback(missingCard);
            return;
        }
        if (!fromBiomass && card.GetCardType() != CardType.Dino)
        {
            commandSource.ReceiveFeedback("This command currently plays dinosaurs only.");
            return;
        }
        bool chooseAfterEntry = EntryTargetDeclarationEffect.AppliesTo(card);
        if (chooseAfterEntry && parts.Length == 4)
        {
            commandSource.ReceiveFeedback("Swallow Whole and Intimidate targets are chosen after play. Omit targetID.");
            return;
        }
        if (!TryFindEntryTarget(game, parts, commandSource, out CardInstance? target))
        {
            return;
        }
        bool played;
        if (fromBiomass)
        {
            played = game.PlayBiomassCard(player, card, biome, target);
        }
        else
        {
            played = game.PlayCard(player, card, biome, target);
        }
        if (!played)
        {
            commandSource.ReceiveFeedback("Card play was rejected.");
        }
    }
    private void HandleInstantCommand(GameInstance game, PlayerState player, string[] commandParts, IPlayerCommandSource commandSource)
    {
        if (commandParts.Length < 2 || (commandParts.Length - 2) % 2 != 0)
        {
            commandSource.ReceiveFeedback($"Usage: {InstantCommandSyntax}");
            return;
        }
        if (!long.TryParse(commandParts[1], out long instantID))
        {
            commandSource.ReceiveFeedback("Enter a valid Instant instance ID.");
            return;
        }
        CardInstance? instant = player.Hand.SearchCard(card => card.GetInstanceID() == instantID);
        if (instant == null || instant.GetCardType() != CardType.Instant)
        {
            commandSource.ReceiveFeedback("That ID is not an Instant in your hand.");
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
                    commandSource.ReceiveFeedback("Specify only one biome.");
                    return;
                }
                if (!TryParsePlayableBiome(value, out BiomeType biome))
                {
                    commandSource.ReceiveFeedback("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.");
                    return;
                }
                selectedBiome = biome;
                continue;
            }
            if (option.Equals("moves", StringComparison.OrdinalIgnoreCase))
            {
                if (!value.Equals("none", StringComparison.OrdinalIgnoreCase) || migrationChoices != null)
                {
                    commandSource.ReceiveFeedback("Use moves none by itself, or specify one or two move choices.");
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
                    commandSource.ReceiveFeedback("Do not combine moves none with move choices.");
                    return;
                }
                if (migrationChoices == null)
                {
                    migrationChoices = new List<DinosaurMigrationChoice>();
                }
                if (migrationChoices.Count >= 2)
                {
                    commandSource.ReceiveFeedback("Desperate Migration accepts at most two move choices.");
                    return;
                }
                string[] moveParts = value.Split(':');
                if (moveParts.Length != 2 || !long.TryParse(moveParts[0], out long dinosaurID) || !TryParsePlayableBiome(moveParts[1], out BiomeType destination))
                {
                    commandSource.ReceiveFeedback("Use move <dinosaurID>:<biome>.");
                    return;
                }
                CardInstance? dinosaur = FindCardControlledBy(game, player, dinosaurID);
                if (dinosaur == null || dinosaur.GetCardType() != CardType.Dino)
                {
                    commandSource.ReceiveFeedback("Each move choice must name one of your dinosaurs in play.");
                    return;
                }
                migrationChoices.Add(new DinosaurMigrationChoice(dinosaur, destination));
                continue;
            }
            if (!long.TryParse(value, out long choiceID))
            {
                commandSource.ReceiveFeedback("Enter a valid card instance ID for each choice.");
                return;
            }
            if (option.Equals("target", StringComparison.OrdinalIgnoreCase))
            {
                if (target != null)
                {
                    commandSource.ReceiveFeedback("Specify only one target.");
                    return;
                }
                target = FindCardInPlayByID(game, choiceID);
                if (target == null)
                {
                    commandSource.ReceiveFeedback("That target ID is not a card in play.");
                    return;
                }
                continue;
            }
            if (option.Equals("selected", StringComparison.OrdinalIgnoreCase))
            {
                if (selectedCard != null)
                {
                    commandSource.ReceiveFeedback("Specify only one selected card.");
                    return;
                }
                selectedCard = FindCardForInstantSelection(game, player, choiceID);
                if (selectedCard == null)
                {
                    commandSource.ReceiveFeedback("That ID is not in your Hand, your Tarpits, or in play.");
                    return;
                }
                continue;
            }
            commandSource.ReceiveFeedback($"Usage: {InstantCommandSyntax}");
            return;
        }
        if (!game.PlayMappedInstant(player, instant, target, selectedCard, selectedBiome, migrationChoices))
        {
            commandSource.ReceiveFeedback("Instant play was rejected.");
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
    private async Task<MatchRunResult?> HandlePendingCardChoiceAsync(GameInstance game, PendingCardChoice choice, PlayerState playerOne, PlayerState playerTwo, CancellationToken cancellationToken)
    {
        PlayerState chooser = choice.Controller;
        IPlayerCommandSource commandSource = GetCommandSource(chooser, playerOne, playerTwo);
        string observation = _statePrinter.RenderPlayerView(game, chooser, playerOne, playerTwo);
        StringBuilder prompt = new StringBuilder();
        prompt.AppendLine(choice.Prompt);
        prompt.AppendLine("Available cards:");
        foreach (CardInstance card in choice.VisibleCards)
        {
            string selectionStatus = "visible only";
            if (choice.SelectableCards.Contains(card))
            {
                selectionStatus = "selectable";
            }
            prompt.AppendLine($"  ID {card.GetInstanceID()} | {card.GetCardName()} | {selectionStatus}");
        }
        if (choice.AllowsNoSelection)
        {
            prompt.Append("Type choose <instanceID> or choose none.");
        }
        else
        {
            prompt.Append("Type choose <instanceID>.");
        }
        CommandReadResult read = await ReadCommandAsync(commandSource, observation, prompt.ToString(), "a pending card choice", cancellationToken);
        if (read.Stop != null)
        {
            return read.Stop;
        }
        string command = read.Command;
        string[] commandParts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (commandParts.Length != 2 || !commandParts[0].Equals("choose", StringComparison.OrdinalIgnoreCase))
        {
            commandSource.ReceiveFeedback("Usage: choose <instanceID>");
            return null;
        }
        if (commandParts[1].Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            if (!choice.AllowsNoSelection)
            {
                commandSource.ReceiveFeedback("This choice requires selecting a card.");
                return null;
            }
            if (!game.SubmitPendingCardChoice(chooser, null))
            {
                commandSource.ReceiveFeedback("The no-card choice was rejected.");
            }
            return null;
        }
        if (!long.TryParse(commandParts[1], out long selectedInstanceID))
        {
            commandSource.ReceiveFeedback("Enter a valid selectable card ID.");
            return null;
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
            commandSource.ReceiveFeedback("That card is not selectable for this choice.");
            return null;
        }
        if (!game.SubmitPendingCardChoice(chooser, selectedCard))
        {
            commandSource.ReceiveFeedback("Card choice was rejected.");
        }
        return null;
    }
    private async Task<MatchRunResult?> HandlePendingBiomeChoiceAsync(GameInstance game, PendingBiomeChoice choice, PlayerState playerOne, PlayerState playerTwo, CancellationToken cancellationToken)
    {
        PlayerState chooser = choice.Controller;
        IPlayerCommandSource commandSource = GetCommandSource(chooser, playerOne, playerTwo);
        string observation = _statePrinter.RenderPlayerView(game, chooser, playerOne, playerTwo);

        StringBuilder prompt = new StringBuilder();
        prompt.AppendLine(choice.Prompt);
        prompt.AppendLine("Available biomes:");
        foreach (BiomeType biome in choice.SelectableBiomes)
        {
            prompt.AppendLine($"  {biome}");
        }
        if (choice.AllowsNoSelection)
        {
            prompt.Append("Type choose-biome <biome> or choose-biome none.");
        }
        else
        {
            prompt.Append("Type choose-biome <biome>.");
        }

        CommandReadResult read = await ReadCommandAsync(commandSource, observation, prompt.ToString(), "a pending biome choice", cancellationToken);
        if (read.Stop != null)
        {
            return read.Stop;
        }

        string[] parts = read.Command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !parts[0].Equals("choose-biome", StringComparison.OrdinalIgnoreCase))
        {
            commandSource.ReceiveFeedback("Usage: choose-biome <biome|none>");
            return null;
        }

        if (parts[1].Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            if (!choice.AllowsNoSelection || !game.SubmitPendingBiomeChoice(chooser, null))
            {
                commandSource.ReceiveFeedback("That choice was rejected.");
            }
            return null;
        }

        if (!TryParsePlayableBiome(parts[1], out BiomeType destination) || !choice.SelectableBiomes.Contains(destination))
        {
            commandSource.ReceiveFeedback("Choose one of the listed biomes.");
            return null;
        }

        if (!game.SubmitPendingBiomeChoice(chooser, destination))
        {
            commandSource.ReceiveFeedback("Biome choice was rejected.");
        }
        return null;
    }
    private async Task<MatchRunResult?> HandleBlockerDeclarationAsync(GameInstance game, PlayerState attackerPlayer, PlayerState defender, PlayerState playerOne, PlayerState playerTwo, CancellationToken cancellationToken)
    {
        IPlayerCommandSource commandSource = GetCommandSource(defender, playerOne, playerTwo);
        string observation = _statePrinter.RenderPlayerView(game, defender, playerOne, playerTwo);
        string prompt = $"{_statePrinter.GetPlayerName(defender, playerOne, playerTwo)}: type {BlockCommandSyntax}, block-clear, block-done, or quit.";
        CommandReadResult read = await ReadCommandAsync(commandSource, observation, prompt, "blocker declaration", cancellationToken);
        if (read.Stop != null)
        {
            return read.Stop;
        }
        string command = read.Command;
        string[] commandParts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (commandParts.Length == 1 && commandParts[0].Equals("block-clear", StringComparison.OrdinalIgnoreCase))
        {
            if (!game.ClearProposedBlocks(defender))
            {
                commandSource.ReceiveFeedback("Block choices could not be cleared.");
            }
            return null;
        }
        if (commandParts.Length == 1 && commandParts[0].Equals("block-done", StringComparison.OrdinalIgnoreCase))
        {
            if (!game.CommitProposedBlocks(defender))
            {
                if (game.CombatState.Blockers.Values.All(blockers => blockers.Count == 0))
                {
                    commandSource.ReceiveFeedback("Block choices were not committed. Fearsome needs zero or at least " +
                        "two blockers unless a card permits one. Type block-clear to choose again.");
                }
                else
                {
                    commandSource.ReceiveFeedback("Blocker declaration could not finish after applying some block choices.");
                }
            }
            return null;
        }
        if (commandParts.Length < 3 || !commandParts[0].Equals("block", StringComparison.OrdinalIgnoreCase) || (commandParts.Length - 3) % 2 != 0)
        {
            commandSource.ReceiveFeedback($"Usage: {BlockCommandSyntax}");
            return null;
        }
        if (!long.TryParse(commandParts[1], out long attackerID) || !long.TryParse(commandParts[2], out long blockerID))
        {
            commandSource.ReceiveFeedback("Both IDs must be valid instance IDs.");
            return null;
        }
        CardInstance? attacker = FindCardControlledBy(game, attackerPlayer, attackerID);
        CardInstance? blocker = FindCardControlledBy(game, defender, blockerID);
        if (attacker == null || attacker.GetCardType() != CardType.Dino)
        {
            commandSource.ReceiveFeedback("That attacker ID is not an opposing dinosaur in play.");
            return null;
        }
        if (blocker == null || blocker.GetCardType() != CardType.Dino)
        {
            commandSource.ReceiveFeedback("That blocker ID is not one of your dinosaurs in play.");
            return null;
        }
        CardInstance? grapplerTarget = null;
        List<CardInstance> tenontosaurusSources = new List<CardInstance>();
        bool payForTrilobite = false;
        for (int optionIndex = 3; optionIndex < commandParts.Length; optionIndex += 2)
        {
            string optionName = commandParts[optionIndex];
            if (!long.TryParse(commandParts[optionIndex + 1], out long optionCardID))
            {
                commandSource.ReceiveFeedback("Optional ability choices require valid instance IDs.");
                return null;
            }
            if (optionName.Equals("grappler", StringComparison.OrdinalIgnoreCase))
            {
                if (grapplerTarget != null || !blocker.HasKeyword(Keywords.Grappler.Name))
                {
                    commandSource.ReceiveFeedback($"Usage: {BlockCommandSyntax}");
                    return null;
                }
                grapplerTarget = FindCardControlledBy(game, attackerPlayer, optionCardID);
                if (grapplerTarget == null || !IsValidGrapplerTarget(game, blocker, grapplerTarget))
                {
                    commandSource.ReceiveFeedback("Grappler requires an opposing Dinosaur in the same biome within the source's Size limit. The target must be vulnerable to Grappler.");
                    return null;
                }
                continue;
            }
            if (optionName.Equals("tenontosaurus", StringComparison.OrdinalIgnoreCase))
            {
                CardInstance? tenontosaurus = FindCardControlledBy(game, defender, optionCardID);
                if (tenontosaurus == null || tenontosaurus.GetCardType() != CardType.Dino || tenontosaurusSources.Contains(tenontosaurus))
                {
                    commandSource.ReceiveFeedback("That Tenontosaurus ID must identify one of your distinct Dinosaurs in play.");
                    return null;
                }
                tenontosaurusSources.Add(tenontosaurus);
                continue;
            }
            if (optionName.Equals("trilobite", StringComparison.OrdinalIgnoreCase))
            {
                if (payForTrilobite || optionCardID != blockerID)
                {
                    commandSource.ReceiveFeedback($"Usage: {BlockCommandSyntax}");
                    return null;
                }
                payForTrilobite = true;
                continue;
            }
            commandSource.ReceiveFeedback($"Usage: {BlockCommandSyntax}");
            return null;
        }
        if (!game.ProposeBlock(defender, attacker, blocker, grapplerTarget, tenontosaurusSources, payForTrilobite))
        {
            commandSource.ReceiveFeedback("That block or optional ability choice was rejected.");
        }
        return null;
    }
    private async Task<MatchRunResult?> ResolveOpeningMulligansAsync(GameInstance game, PlayerState playerOne, PlayerState playerTwo, CancellationToken cancellationToken)
    {
        MatchRunResult? firstStop = await ResolveOpeningMulliganForPlayerAsync(game, playerOne, playerOne, playerTwo, cancellationToken);
        if (firstStop != null)
        {
            return firstStop;
        }
        return await ResolveOpeningMulliganForPlayerAsync(game, playerTwo, playerOne, playerTwo, cancellationToken);
    }
    private async Task<MatchRunResult?> ResolveOpeningMulliganForPlayerAsync(GameInstance game, PlayerState player, PlayerState playerOne, PlayerState playerTwo, CancellationToken cancellationToken)
    {
        IPlayerCommandSource commandSource = GetCommandSource(player, playerOne, playerTwo);
        string playerName = _statePrinter.GetPlayerName(player, playerOne, playerTwo);
        string handHeading = $"{playerName}'s opening hand:";
        string observation = _statePrinter.RenderPlayerView(game, player, playerOne, playerTwo, handHeading);
        while (true)
        {
            CommandReadResult read = await ReadCommandAsync(commandSource, observation, $"{playerName}: type keep or redraw.", "the opening mulligan", cancellationToken);
            if (read.Stop != null)
            {
                return read.Stop;
            }
            string decision = read.Command;
            if (decision.Equals("keep", StringComparison.OrdinalIgnoreCase))
            {
                if (!game.KeepOpeningHand(player))
                {
                    const string message = "Keeping your opening hand was rejected.";
                    commandSource.ReceiveFeedback(message);
                    return new MatchRunResult(MatchRunOutcome.Failed, message);
                }
                return null;
            }
            if (decision.Equals("redraw", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }
            commandSource.ReceiveFeedback("Enter keep or redraw.");
        }
        if (!game.RedrawOpeningHand(player))
        {
            const string message = "Redrawing your opening hand was rejected.";
            commandSource.ReceiveFeedback(message);
            return new MatchRunResult(MatchRunOutcome.Failed, message);
        }
        while (true)
        {
            observation = _statePrinter.RenderPlayerView(game, player, playerOne, playerTwo, handHeading);
            string prompt = $"{playerName}: enter the instance ID of the card to put on the bottom.";
            CommandReadResult read = await ReadCommandAsync(commandSource, observation, prompt, "opening bottom-card selection", cancellationToken);
            if (read.Stop != null)
            {
                return read.Stop;
            }
            string input = read.Command;
            if (!long.TryParse(input, out long selectedInstanceID))
            {
                commandSource.ReceiveFeedback("Enter a valid instance ID.");
                continue;
            }
            CardInstance? selectedCard = player.Hand.SearchCard(card => card.GetInstanceID() == selectedInstanceID);
            if (selectedCard == null)
            {
                commandSource.ReceiveFeedback("That card is not in this hand.");
                continue;
            }
            if (!game.PutOpeningCardOnBottom(player, selectedCard))
            {
                const string message = "Putting that card on the bottom of your deck was rejected.";
                commandSource.ReceiveFeedback(message);
                return new MatchRunResult(MatchRunOutcome.Failed, message);
            }
            return null;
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
    private bool TryFindEntryTarget(GameInstance game, string[] commandParts, IPlayerCommandSource commandSource, out CardInstance? target)
    {
        target = null;
        if (commandParts.Length == 3)
        {
            return true;
        }
        if (!long.TryParse(commandParts[3], out long targetID))
        {
            commandSource.ReceiveFeedback("The target ID must be a valid instance ID.");
            return false;
        }
        target = FindCardInPlayByID(game, targetID);
        if (target == null)
        {
            commandSource.ReceiveFeedback("That target ID is not a card in play.");
            return false;
        }
        return true;
    }
    private CardInstance? FindCardInPlayByID(GameInstance game, long instanceID)
    {
        CardInstance phenomenon = game.Board.CurrentPhenomenon;
        if (phenomenon.GetInstanceID() == instanceID && game.Board.IsCurrentPhenomenon(phenomenon))
        {
            return phenomenon;
        }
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
