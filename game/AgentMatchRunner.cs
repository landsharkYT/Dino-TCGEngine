using System.Threading;
using System.Threading.Tasks;

public sealed class AgentMatchRunner
{
    private readonly IAgentActionSource _playerOneSource;
    private readonly IAgentActionSource _playerTwoSource;

    public AgentMatchRunner(IAgentActionSource playerOneSource, IAgentActionSource playerTwoSource)
    {
        ArgumentNullException.ThrowIfNull(playerOneSource);
        ArgumentNullException.ThrowIfNull(playerTwoSource);
        _playerOneSource = playerOneSource;
        _playerTwoSource = playerTwoSource;
    }
    public async Task<MatchRunResult> RunAsync(GameInstance game, PlayerState playerOne, PlayerState playerTwo, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(playerOne);
        ArgumentNullException.ThrowIfNull(playerTwo);
        try
        {
            if (game.IsOpeningDecisionPending(playerOne))
            {
                MatchRunResult? stop = await RunOpeningAsync(game, playerOne, _playerOneSource, cancellationToken);
                if (stop != null)
                {
                    return stop;
                }
            }
            if (game.IsOpeningDecisionPending(playerTwo))
            {
                MatchRunResult? stop = await RunOpeningAsync(game, playerTwo, _playerTwoSource, cancellationToken);
                if (stop != null)
                {
                    return stop;
                }
            }
            int consecutiveRejections = 0;
            while (game.GetCurrentGameStatus == GameInstance.GameStatus.active)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!TryGetDecision(game, playerOne, playerTwo, out PlayerState? actor, out AgentDecisionKind decision) || actor == null)
                {
                    return new MatchRunResult(MatchRunOutcome.Failed, "The game has no player for its current decision.");
                }
                IAgentActionSource source = GetSource(actor, playerOne, playerTwo);
                AgentObservation observation = game.GetAgentObservationFor(actor, decision);
                cancellationToken.ThrowIfCancellationRequested();
                AgentActionSourceResult answer = await source.GetActionAsync(observation, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                MatchRunResult? stop = GetStopResult(answer, decision);
                if (stop != null)
                {
                    return stop;
                }
                if (answer.Action == null || !game.SubmitAgentAction(actor, answer.Action))
                {
                    if (answer.Action?.Type == AgentActionKind.FinishBlockerDeclaration &&
                        decision == AgentDecisionKind.BlockerDeclaration &&
                        game.CombatState.Blockers.Values.All(blockers => blockers.Count == 0))
                    {
                        source.ReceiveFeedback("Blocker set rejected without committing it. " +
                            "A Fearsome attacker needs zero or at least two blockers, " +
                            "unless a card permits a lone blocker. " +
                            "Use clearProposedBlocks to choose again.");
                    }
                    else
                    {
                        source.ReceiveFeedback("Action was rejected.");
                    }
                    consecutiveRejections++;
                    if (consecutiveRejections >= 32)
                    {
                        return new MatchRunResult(MatchRunOutcome.Failed, "Too many consecutive rejected agent actions.");
                    }
                    continue;
                }
                consecutiveRejections = 0;
            }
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
            }
            return new MatchRunResult(MatchRunOutcome.Failed, $"Match stopped with status {game.GetCurrentGameStatus}.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new MatchRunResult(MatchRunOutcome.Interrupted, "Match was cancelled.");
        }
    }
    private async Task<MatchRunResult?> RunOpeningAsync(GameInstance game, PlayerState player, IAgentActionSource source, CancellationToken cancellationToken)
    {
        bool needsBottomCard = game.IsOpeningBottomCardPending(player);
        int rejectedActions = 0;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AgentDecisionKind decision = AgentDecisionKind.OpeningHand;
            if (needsBottomCard)
            {
                decision = AgentDecisionKind.OpeningBottomCard;
            }
            AgentObservation observation = game.GetAgentObservationFor(player, decision);
            cancellationToken.ThrowIfCancellationRequested();
            AgentActionSourceResult answer = await source.GetActionAsync(observation, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            MatchRunResult? stop = GetStopResult(answer, decision);
            if (stop != null)
            {
                return stop;
            }
            AgentAction? action = answer.Action;
            bool permittedType = false;
            if (action != null)
            {
                if (needsBottomCard)
                {
                    permittedType = action.Type == AgentActionKind.PutOpeningCardOnBottom;
                }
                else
                {
                    permittedType = action.Type == AgentActionKind.KeepOpeningHand || action.Type == AgentActionKind.RedrawOpeningHand;
                }
            }
            if (!permittedType || action == null || !game.SubmitAgentAction(player, action))
            {
                source.ReceiveFeedback("Opening decision was rejected.");
                rejectedActions++;
                if (rejectedActions >= 32)
                {
                    return new MatchRunResult(MatchRunOutcome.Failed, "Too many rejected opening decisions.");
                }
                continue;
            }
            rejectedActions = 0;
            if (action.Type == AgentActionKind.RedrawOpeningHand)
            {
                needsBottomCard = true;
                continue;
            }
            return null;
        }
    }
    private static bool TryGetDecision(GameInstance game, PlayerState playerOne, PlayerState playerTwo, out PlayerState? actor, out AgentDecisionKind decision)
    {
        decision = AgentDecisionKind.TurnAction;
        if (game.GetPendingCardChoice(playerOne) != null)
        {
            actor = playerOne;
            decision = AgentDecisionKind.PendingCardChoice;
            return true;
        }
        if (game.GetPendingCardChoice(playerTwo) != null)
        {
            actor = playerTwo;
            decision = AgentDecisionKind.PendingCardChoice;
            return true;
        }
        if (game.GetPendingBiomeChoice(playerOne) != null)
        {
            actor = playerOne;
            decision = AgentDecisionKind.PendingBiomeChoice;
            return true;
        }
        if (game.GetPendingBiomeChoice(playerTwo) != null)
        {
            actor = playerTwo;
            decision = AgentDecisionKind.PendingBiomeChoice;
            return true;
        }
        if (game.IsResponseWindowOpen())
        {
            actor = game.GetPriorityPlayer();
            decision = AgentDecisionKind.ResponsePriority;
            return actor != null;
        }
        if (game.GetCurrentPhase == GameInstance.GamePhases.Combat)
        {
            if (game.CombatState.Step == GameInstance.CombatStep.DeclareBlockers)
            {
                actor = game.GetNonActivePlayer();
                decision = AgentDecisionKind.BlockerDeclaration;
                return actor != null;
            }
            if (game.CombatState.Step == GameInstance.CombatStep.DeclareAttackers)
            {
                actor = game.GetActivePlayer();
                decision = AgentDecisionKind.AttackerDeclaration;
                return actor != null;
            }
        }
        actor = game.GetActivePlayer();
        return actor != null;
    }
    private IAgentActionSource GetSource(PlayerState actor, PlayerState playerOne, PlayerState playerTwo)
    {
        if (actor == playerOne)
        {
            return _playerOneSource;
        }
        if (actor == playerTwo)
        {
            return _playerTwoSource;
        }
        throw new InvalidOperationException("The decision maker is not in this match.");
    }
    private static MatchRunResult? GetStopResult(AgentActionSourceResult answer, AgentDecisionKind decision)
    {
        if (answer.Status == AgentActionSourceStatus.Action)
        {
            return null;
        }
        if (answer.Status == AgentActionSourceStatus.Disconnected)
        {
            return new MatchRunResult(MatchRunOutcome.Disconnected, answer.Detail);
        }
        if (answer.Status == AgentActionSourceStatus.Failed)
        {
            return new MatchRunResult(MatchRunOutcome.Failed, answer.Detail);
        }
        return new MatchRunResult(MatchRunOutcome.Interrupted, $"Agent input ended during {decision}.");
    }
}
