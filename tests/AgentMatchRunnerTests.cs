using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

public sealed class AgentMatchRunnerTests
{
    [Fact]
    public async Task TypedRunnerRoutesOpeningAndTurnDecisions()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        List<AgentDecisionKind> firstDecisions = new List<AgentDecisionKind>();
        List<AgentDecisionKind> secondDecisions = new List<AgentDecisionKind>();

        DelegateAgentActionSource first = new DelegateAgentActionSource(observation =>
        {
            firstDecisions.Add(observation.Decision);
            if (observation.Decision == AgentDecisionKind.OpeningHand)
            {
                return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.KeepOpeningHand });
            }
            return AgentActionSourceResult.EndOfInput();
        }, message => { });

        DelegateAgentActionSource second = new DelegateAgentActionSource(observation =>
        {
            secondDecisions.Add(observation.Decision);
            if (observation.Decision == AgentDecisionKind.OpeningHand)
            {
                return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.KeepOpeningHand });
            }
            return AgentActionSourceResult.EndOfInput();
        }, message => { });

        AgentMatchRunner runner = new AgentMatchRunner(first, second);
        MatchRunResult result = await runner.RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        if (fixture.Active == fixture.First)
        {
            Assert.Equal(new[] { AgentDecisionKind.OpeningHand, AgentDecisionKind.TurnAction }, firstDecisions);
            Assert.Equal(AgentDecisionKind.OpeningHand, Assert.Single(secondDecisions));
        }
        else
        {
            Assert.Equal(AgentDecisionKind.OpeningHand, Assert.Single(firstDecisions));
            Assert.Equal(new[] { AgentDecisionKind.OpeningHand, AgentDecisionKind.TurnAction }, secondDecisions);
        }
    }
    [Fact]
    public async Task RestartSkipsKeptHandAndResumesPendingBottomCard()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        GameInstance game = fixture.Game;
        Action<string> rejectFeedback = message => Assert.Fail($"Unexpected feedback: {message}");
        DelegateAgentActionSource keep = new DelegateAgentActionSource(observation =>
        {
            Assert.Equal(AgentDecisionKind.OpeningHand, observation.Decision);
            return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.KeepOpeningHand });
        }, rejectFeedback);
        DelegateAgentActionSource redraw = new DelegateAgentActionSource(observation =>
        {
            if (observation.Decision == AgentDecisionKind.OpeningHand)
            {
                return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.RedrawOpeningHand });
            }
            Assert.Equal(AgentDecisionKind.OpeningBottomCard, observation.Decision);
            return AgentActionSourceResult.Disconnected("Test disconnect.");
        }, rejectFeedback);

        MatchRunResult disconnected = await new AgentMatchRunner(keep, redraw).RunAsync(game, fixture.First, fixture.Second);
        Assert.Equal(MatchRunOutcome.Disconnected, disconnected.Outcome);
        Assert.Equal(GameInstance.GameStatus.mulligan, game.GetCurrentGameStatus);

        CardInstance bottomCard = fixture.Second.Hand.GetCards()[0];
        DelegateAgentActionSource kept = new DelegateAgentActionSource(observation =>
        {
            Assert.Equal(AgentDecisionKind.TurnAction, observation.Decision);
            return AgentActionSourceResult.EndOfInput();
        }, rejectFeedback);
        DelegateAgentActionSource chooseBottom = new DelegateAgentActionSource(observation =>
        {
            if (observation.Decision == AgentDecisionKind.TurnAction)
            {
                return AgentActionSourceResult.EndOfInput();
            }
            Assert.Equal(AgentDecisionKind.OpeningBottomCard, observation.Decision);
            return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.PutOpeningCardOnBottom, CardInstanceId = bottomCard.GetInstanceID() });
        }, rejectFeedback);

        MatchRunResult resumed = await new AgentMatchRunner(kept, chooseBottom).RunAsync(game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Interrupted, resumed.Outcome);
        Assert.Equal(GameInstance.GameStatus.active, game.GetCurrentGameStatus);
        Assert.Same(bottomCard, fixture.Second.Deck.GetCards()[0]);
        Assert.Equal(7, fixture.First.Hand.Size());
        Assert.Equal(6, fixture.Second.Hand.Size());
    }
    [Fact]
    public async Task EmptyMainResponseWindowRoutesToBothAgents()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        List<AgentDecisionKind> activeDecisions = new List<AgentDecisionKind>();
        List<AgentDecisionKind> opponentDecisions = new List<AgentDecisionKind>();

        DelegateAgentActionSource active = new DelegateAgentActionSource(observation =>
        {
            activeDecisions.Add(observation.Decision);
            if (activeDecisions.Count == 1)
            {
                return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.OpenResponseWindow });
            }
            if (activeDecisions.Count == 2)
            {
                return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.PassPriority });
            }
            return AgentActionSourceResult.EndOfInput();
        }, _ => { });
        DelegateAgentActionSource opponent = new DelegateAgentActionSource(observation =>
        {
            opponentDecisions.Add(observation.Decision);
            return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.PassPriority });
        }, _ => { });
        IAgentActionSource first = active;
        IAgentActionSource second = opponent;
        if (fixture.Active == fixture.Second)
        {
            (first, second) = (second, first);
        }

        MatchRunResult result = await new AgentMatchRunner(first, second).RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.Equal(new[] { AgentDecisionKind.TurnAction, AgentDecisionKind.ResponsePriority, AgentDecisionKind.TurnAction }, activeDecisions);
        Assert.Equal(new[] { AgentDecisionKind.ResponsePriority }, opponentDecisions);
        Assert.False(fixture.Game.IsResponseWindowOpen());
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
    }
    [Fact]
    public async Task RejectedActionGivesFeedbackBeforeRetry()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        List<GameInstance.GamePhases> phases = new List<GameInstance.GamePhases>();
        List<string> feedback = new List<string>();
        AgentAction invalidDiscard = new AgentAction { Type = AgentActionKind.DiscardCard, CardInstanceId = fixture.Active.Hand.GetCards()[0].GetInstanceID() };
        Queue<AgentActionSourceResult> answers = new Queue<AgentActionSourceResult>(new[]
        {
            AgentActionSourceResult.FromAction(invalidDiscard),
            AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.AdvancePhase }),
            AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.PassPriority }),
            AgentActionSourceResult.EndOfInput()
        });
        DelegateAgentActionSource active = new DelegateAgentActionSource(observation =>
        {
            phases.Add(observation.Phase);
            if (phases.Count == 2)
            {
                Assert.Equal("Action was rejected.", Assert.Single(feedback));
            }
            return answers.Dequeue();
        }, feedback.Add);
        List<AgentDecisionKind> opponentDecisions = new List<AgentDecisionKind>();
        DelegateAgentActionSource opponent = new DelegateAgentActionSource(observation =>
        {
            opponentDecisions.Add(observation.Decision);
            Assert.Equal(GameInstance.GamePhases.Main, observation.Phase);
            Assert.Equal(2, phases.Count);
            return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.PassPriority });
        }, message => Assert.Fail($"Unexpected opponent feedback: {message}"));
        DelegateAgentActionSource first = active;
        DelegateAgentActionSource second = opponent;
        if (fixture.Active == fixture.Second)
        {
            (first, second) = (second, first);
        }

        MatchRunResult result = await new AgentMatchRunner(first, second).RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.Equal(new[] { GameInstance.GamePhases.Main, GameInstance.GamePhases.Main, GameInstance.GamePhases.Main, GameInstance.GamePhases.Combat }, phases);
        Assert.Equal(AgentDecisionKind.ResponsePriority, Assert.Single(opponentDecisions));
        Assert.Equal("Action was rejected.", Assert.Single(feedback));
        Assert.Empty(answers);
    }
    [Fact]
    public async Task DefenderClearsRejectedBlockerSetAndCommitsAgain()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        GameInstance game = fixture.Game;
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Fearsome });
        CardInstance blocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(game.DeclareAttackers(fixture.Active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        AgentAction block = new AgentAction { Type = AgentActionKind.DeclareBlocker, AttackerInstanceId = attacker.GetInstanceID(), BlockerInstanceId = blocker.GetInstanceID() };
        AgentAction finish = new AgentAction { Type = AgentActionKind.FinishBlockerDeclaration };
        AgentAction clear = new AgentAction { Type = AgentActionKind.ClearProposedBlocks };
        Assert.False(game.SubmitAgentAction(fixture.Active, clear));
        Queue<AgentAction> actions = new Queue<AgentAction>(new[] { block, finish, clear, finish });
        List<AgentAttackerObservation> attackerViews = new List<AgentAttackerObservation>();
        List<string> feedback = new List<string>();
        DelegateAgentActionSource defender = new DelegateAgentActionSource(observation =>
        {
            Assert.Equal(AgentDecisionKind.BlockerDeclaration, observation.Decision);
            Assert.False(blocker.IsTapped());
            attackerViews.Add(Assert.Single(observation.Combat!.Attackers));
            return AgentActionSourceResult.FromAction(actions.Dequeue());
        }, feedback.Add);
        DelegateAgentActionSource active = new DelegateAgentActionSource(observation =>
        {
            Assert.Equal(AgentDecisionKind.ResponsePriority, observation.Decision);
            Assert.Equal(GameInstance.CombatStep.Damage, observation.Combat!.Step);
            return AgentActionSourceResult.EndOfInput();
        }, message => Assert.Fail($"Unexpected attacker feedback: {message}"));
        IAgentActionSource first = active;
        IAgentActionSource second = defender;
        if (fixture.Active == fixture.Second)
        {
            (first, second) = (second, first);
        }

        MatchRunResult result = await new AgentMatchRunner(first, second).RunAsync(game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.Empty(actions);
        Assert.Contains("Use clearProposedBlocks to choose again.", Assert.Single(feedback));
        Assert.All(attackerViews, view => Assert.Empty(view.AssignedBlockerInstanceIds));
        Assert.Empty(attackerViews[0].ProposedBlockerInstanceIds);
        Assert.Equal(blocker.GetInstanceID(), Assert.Single(attackerViews[1].ProposedBlockerInstanceIds));
        Assert.Equal(blocker.GetInstanceID(), Assert.Single(attackerViews[2].ProposedBlockerInstanceIds));
        Assert.Empty(attackerViews[3].ProposedBlockerInstanceIds);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CancellationWhileAwaitingActionInterruptsWithoutAdvancing(bool sourceObservesCancellation)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        TaskCompletionSource<AgentActionSourceResult> answer = new TaskCompletionSource<AgentActionSourceResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        int requests = 0;
        DelegateAgentActionSource source = new DelegateAgentActionSource((observation, token) =>
        {
            requests++;
            Assert.Equal(cancellation.Token, token);
            if (sourceObservesCancellation)
            {
                return answer.Task.WaitAsync(token);
            }
            return answer.Task;
        }, message => Assert.Fail($"Unexpected feedback: {message}"));

        Task<MatchRunResult> run = new AgentMatchRunner(source, source).RunAsync(fixture.Game, fixture.First, fixture.Second, cancellation.Token);
        Assert.False(run.IsCompleted);
        cancellation.Cancel();
        if (!sourceObservesCancellation)
        {
            answer.SetResult(AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.AdvancePhase }));
        }

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Interrupted, "Match was cancelled."), await run.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
        Assert.Equal(1, requests);
    }
}
