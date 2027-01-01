using Xunit;

[Collection("Console output tests")]
public sealed class GameEngineAgentObservationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothPlayerViewsIdentifyTheResponseWindowBeforeCombat(bool enterCombat)
    {
        const string notice = "Main is ending. Combat begins when this response window closes.";
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        GameStatePrinter printer = new GameStatePrinter();
        PlayerState firstPriority = fixture.Active;
        PlayerState secondPriority = fixture.Opponent;
        GameInstance.GamePhases nextPhase = GameInstance.GamePhases.Main;
        if (enterCombat)
        {
            Assert.True(game.AdvancePhase());
            (firstPriority, secondPriority) = (secondPriority, firstPriority);
            nextPhase = GameInstance.GamePhases.Combat;
        }
        else
        {
            Assert.True(game.RequestMainPhaseResponseWindow(fixture.Active));
        }

        foreach (PlayerState player in new[] { firstPriority, secondPriority })
        {
            AgentObservation observation = game.GetAgentObservationFor(player, AgentDecisionKind.ResponsePriority);
            Assert.Equal(GameInstance.GamePhases.Main, observation.Phase);
            Assert.True(observation.ResponseWindowOpen);
            Assert.Equal(enterCombat, observation.CombatStartPending);
            Assert.Equal(enterCombat, printer.RenderPlayerView(game, player, fixture.First, fixture.Second).Contains(notice, StringComparison.Ordinal));
            Assert.True(game.PassPriority(player));
        }

        AgentObservation afterPasses = game.GetAgentObservationFor(fixture.Active, AgentDecisionKind.TurnAction);
        Assert.Equal(nextPhase, afterPasses.Phase);
        Assert.False(afterPasses.ResponseWindowOpen);
        Assert.False(afterPasses.CombatStartPending);
        Assert.DoesNotContain(notice, printer.RenderPlayerView(game, fixture.Active, fixture.First, fixture.Second));
    }
    [Fact]
    public void StructuredObservationPreservesPrivateZonesAndIncludesPublicPhenomenon()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance faceDown = fixture.Second.Deck.Peek();
        Assert.True(fixture.Second.AddCardToBiomassFromDeck(faceDown));
        CardInstance faceUp = fixture.Second.Deck.Peek();
        Assert.True(fixture.Second.AddCardToBiomassFromDeck(faceUp));
        Assert.True(faceUp.SetFaceUp());
        CardInstance remains = GameEngineCliHarness.Dinosaur();
        Assert.True(remains.SendToTarpits());
        Assert.True(fixture.Second.AddCardToTarpits(remains));
        EffectCardData phenomenonData = new EffectCardData("Test Phenomenon", TestCardIDs.FromInt(1), 0, -1, CardType.Phenomenon)
        {
            RulesText = "Public Phenomenon rules."
        };
        CardInstance phenomenon = new CardInstance(phenomenonData, BeachedTestFixtures.NextInstanceId());
        Assert.True(game.Board.AddPhenomenonToBoard(fixture.First, phenomenon));

        AgentObservation first = game.GetAgentObservationFor(fixture.First, AgentDecisionKind.TurnAction);
        AgentObservation second = game.GetAgentObservationFor(fixture.Second, AgentDecisionKind.TurnAction);

        Assert.Equal(AgentPlayerId.PlayerOne, first.Viewer);
        Assert.Equal(AgentPlayerId.PlayerTwo, second.Viewer);
        Assert.Equal(fixture.Second.Hand.Size(), first.Opponent.HandCount);
        Assert.Equal(fixture.Second.Deck.Size(), first.Opponent.DeckCount);
        Assert.Empty(first.Opponent.HandCards);
        Assert.Equal(2, first.Opponent.BiomassCount);
        Assert.Equal(faceUp.GetInstanceID(), Assert.Single(first.Opponent.BiomassCards).InstanceId);
        Assert.Equal(remains.GetInstanceID(), Assert.Single(first.Opponent.TarpitsCards).InstanceId);
        Assert.Contains(second.You.BiomassCards, card => card.InstanceId == faceDown.GetInstanceID() && card.IsFaceUp == false);
        Assert.Equal(fixture.Second.Hand.GetCards().Select(card => card.GetInstanceID()), second.You.HandCards.Select(card => card.InstanceId));
        Assert.Equal(phenomenon.GetInstanceID(), first.CurrentPhenomenonInstanceId);
        AgentCardObservation publicCard = Assert.Single(first.CardsInPlay);
        Assert.Equal(first.CurrentPhenomenonInstanceId, publicCard.InstanceId);
        Assert.Equal(AgentPlayerId.PlayerOne, publicCard.Controller);
        Assert.Equal(phenomenon.GetRulesText(), publicCard.RulesText);
        Assert.Equal(publicCard.InstanceId, Assert.Single(second.CardsInPlay).InstanceId);
        Assert.Throws<ArgumentException>(() => game.GetAgentObservationFor(new PlayerState(new Deck()), AgentDecisionKind.TurnAction));
    }
    [Fact]
    public void StructuredObservationCopiesEffectiveStatsAndLockedDamage()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        GameInstance game = fixture.Game;
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Territorial });
        CardInstance blocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(game.DeclareAttackers(fixture.Active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(fixture.Opponent, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        game.CombatResolver.ResolveFirstCombatHit(fixture.Opponent, game.CombatState);

        AgentObservation observation = game.GetAgentObservationFor(fixture.Active, AgentDecisionKind.TurnAction);

        AgentCardObservation observedAttacker = Assert.Single(observation.CardsInPlay, card => card.InstanceId == attacker.GetInstanceID());
        Assert.Equal(attacker.GetCurrentAttack() + 2, observedAttacker.CurrentAttack);
        Assert.Equal(attacker.GetCurrentDefense() + 1, observedAttacker.CurrentDefense);
        AgentCombatObservation combat = Assert.IsType<AgentCombatObservation>(observation.Combat);
        Assert.Equal(GameInstance.CombatStep.Damage, combat.Step);
        AgentAttackerObservation assignment = Assert.Single(combat.Attackers);
        Assert.Equal(blocker.GetInstanceID(), Assert.Single(assignment.AssignedBlockerInstanceIds));
        game.CombatState.EndCombat();
        AgentDamageAssignmentObservation attackDamage = new AgentDamageAssignmentObservation(attacker.GetInstanceID(), blocker.GetInstanceID(), 3);
        AgentDamageAssignmentObservation blockDamage = new AgentDamageAssignmentObservation(blocker.GetInstanceID(), attacker.GetInstanceID(), 0);
        Assert.Equal(new[] { attackDamage, blockDamage }, assignment.LockedDamageAssignments);
    }
    [Fact]
    public async Task OpponentTarpitsCardIdentityIsPublicInObservation()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance publicCard = GameEngineCliHarness.Effect(CardType.Instant);
        Assert.True(publicCard.SendToTarpits());
        Assert.True(fixture.Opponent.Tarpits.Push(publicCard));
        RecordingSource active = new RecordingSource(() => "quit");
        RecordingSource opponent = new RecordingSource();

        await RunAsync(fixture, active, opponent);

        string observation = Assert.Single(active.Requests).Observation;
        Assert.Contains("Opponent's Tarpits:", observation);
        Assert.Contains($"ID {publicCard.GetInstanceID()} | {publicCard.GetCardName()}", observation);
        Assert.Empty(opponent.Requests);
    }
    [Fact]
    public async Task DinosaurObservationIncludesCurrentSizeTraitsKeywordsCountersAndAttachment()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance dinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        Assert.True(dinosaur.ModifyCurrentSize(2));
        Assert.True(dinosaur.AddTrait(Traits.Endotherm));
        Assert.True(dinosaur.AddKeyword(Keywords.Venomous.Name, 2));
        Assert.True(dinosaur.AddCounter(Counters.Poison.Name, 1));
        CardInstance adaptation = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Effect(CardType.Adaptation));
        Assert.True(fixture.Game.Board.AttachAdaptation(fixture.Active, dinosaur, adaptation));
        RecordingSource active = new RecordingSource(() => "quit");

        await RunAsync(fixture, active, new RecordingSource());

        string observation = Assert.Single(active.Requests).Observation;
        Assert.Contains($"ID {dinosaur.GetInstanceID()} | {dinosaur.GetCardName()}", observation);
        Assert.Contains($"Size: {dinosaur.GetCurrentSize()}", observation);
        Assert.Contains("Active traits:", observation);
        Assert.Contains($"      {Traits.Endotherm}", observation);
        Assert.Contains("Active keywords:", observation);
        Assert.Contains($"      {Keywords.Venomous.Name}: 2", observation);
        Assert.Contains("Counters:", observation);
        Assert.Contains($"      {Counters.Poison.Name}: 1", observation);
        Assert.Contains("Attached cards:", observation);
        Assert.Contains($"ID {adaptation.GetInstanceID()} | {adaptation.GetCardName()}", observation);
    }
    [Fact]
    public async Task DinosaurObservationShowsEffectiveStatsWithPassiveBonuses()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(startingTurn: 2);
        CardInstance dinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Territorial });
        RecordingSource active = new RecordingSource(() => "quit");

        await RunAsync(fixture, active, new RecordingSource());

        string observation = Assert.Single(active.Requests).Observation;
        Assert.Contains($"ATK {dinosaur.GetCurrentAttack() + 2} | DEF {dinosaur.GetCurrentDefense() + 1}", observation);
        Assert.Contains("    Status: none", observation);
    }
    [Fact]
    public void ObservationsSeparateSummoningSicknessFromTimedAttackRestrictions()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        int turn = game.GetTurnCount;
        CardInstance dinosaur = GameEngineCliHarness.Dinosaur();
        Assert.True(game.Board.AddCardToBoard(fixture.Active, dinosaur, BiomeType.Plains, turn));

        GameStatePrinter printer = new GameStatePrinter();
        string view = printer.RenderPlayerView(game, fixture.Active, fixture.First, fixture.Second);
        Assert.Contains("Summoning sickness: can block, cannot attack or pay tap costs this turn", view);
        Assert.DoesNotContain("Cannot attack through turn", view);

        AgentObservation observation = game.GetAgentObservationFor(fixture.Active, AgentDecisionKind.TurnAction);
        AgentCardObservation card = Assert.Single(observation.CardsInPlay);
        Assert.False(card.CanAttackThisTurn);
        Assert.False(card.CanPayTapCostThisTurn);
        Assert.True(card.CanBlockThisTurn);
        AgentStatusObservation sickness = Assert.Single(card.Statuses);
        Assert.Equal("summoning-sickness", sickness.Code);
        Assert.Equal(turn, sickness.UntilTurn);

        Assert.True(dinosaur.ExtendCannotAttackUntilTurn(turn + 1));
        Assert.True(dinosaur.AddKeyword(Keywords.Haste.Name, Keywords.Haste.Level));
        view = printer.RenderPlayerView(game, fixture.Active, fixture.First, fixture.Second);
        Assert.DoesNotContain("Summoning sickness", view);
        Assert.Contains($"Cannot attack through turn {turn + 1}", view);

        observation = game.GetAgentObservationFor(fixture.Active, AgentDecisionKind.TurnAction);
        card = Assert.Single(observation.CardsInPlay);
        Assert.False(card.CanAttackThisTurn);
        Assert.True(card.CanPayTapCostThisTurn);
        AgentStatusObservation restriction = Assert.Single(card.Statuses);
        Assert.Equal("cannot-attack", restriction.Code);
        Assert.Equal(turn + 1, restriction.UntilTurn);
    }
    [Fact]
    public async Task DinosaurObservationShowsRestrictionsAndStoredModifiers()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance dinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Camo, Keywords.Haste });
        CardInstance source = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        long sourceID = source.GetInstanceID();
        int turn = fixture.Game.GetTurnCount;
        Assert.True(dinosaur.BreakCamo());
        Assert.True(dinosaur.ExtendCannotActUntilTurn(turn + 1));
        Assert.True(dinosaur.ExtendCannotAttackUntilTurn(turn));
        Assert.True(dinosaur.ExtendCannotBlockUntilTurn(turn + 2));
        Assert.True(dinosaur.RecordGrappledBy(sourceID, preventsMigration: true, preventsHealing: true));
        Assert.True(dinosaur.ApplyArmorDamage(1));
        Assert.True(dinosaur.AddTemporaryStatModifier(TemporaryStat.Attack, 1, turn, TemporaryStatModifierDuration.EndOfCombatPhase, null, TemporaryStatModifierOperation.Set));
        Assert.True(dinosaur.AddTemporaryStatModifier(TemporaryStat.Defense, 2, turn, TemporaryStatModifierDuration.StartOfTurn, turn + 2, TemporaryStatModifierOperation.Add, sourceID));
        Assert.True(dinosaur.AddTemporaryStatModifier(TemporaryStat.Size, -1, turn, TemporaryStatModifierDuration.EndOfTurn, turn));
        Assert.True(dinosaur.AddTemporaryKeywordModifier(Keywords.Haste.Name, 0, turn, TemporaryStatModifierDuration.EndOfTurn, turn));
        Assert.True(dinosaur.AddTemporaryKeywordModifier(Keywords.Venomous.Name, 2, turn, TemporaryStatModifierDuration.EndOfCombatPhase, null));
        Assert.True(dinosaur.AddOngoingStatModifier(sourceID, TemporaryStat.MaxHealth, 1));
        Assert.True(dinosaur.AddOngoingTraitGrant(sourceID, Traits.Aquatic));
        Assert.True(dinosaur.AddOngoingKeywordGrant(sourceID, Keywords.KeenEyes));
        RecordingSource active = new RecordingSource(() => "quit");

        await RunAsync(fixture, active, new RecordingSource());

        string observation = Assert.Single(active.Requests).Observation;
        Assert.Contains("      Beached", observation);
        Assert.Contains("      Camo is broken", observation);
        Assert.Contains($"Cannot use activated abilities through turn {turn + 1}", observation);
        Assert.Contains($"Cannot attack through turn {turn + 1}", observation);
        Assert.Contains($"Cannot block through turn {turn + 2}", observation);
        Assert.Contains("Grappled: cannot migrate", observation);
        Assert.Contains("Grappled: cannot be healed", observation);
        Assert.Contains("Armor damage: 1", observation);
        Assert.Contains("Attack set to 1 | expires at end of combat", observation);
        Assert.Contains($"Defense +2 | expires at start of turn {turn + 2}{Environment.NewLine}        Source instance ID: {sourceID}", observation);
        Assert.Contains($"Size -1 | expires at end of turn {turn}", observation);
        Assert.Contains($"{Keywords.Haste.Name} suppressed | expires at end of turn {turn}", observation);
        Assert.Contains($"{Keywords.Venomous.Name} level 2 | expires at end of combat", observation);
        Assert.Contains($"MaxHealth +1 | source instance ID: {sourceID}", observation);
        Assert.Contains($"Trait granted: {Traits.Aquatic} | source instance ID: {sourceID}", observation);
        Assert.Contains($"Keyword granted: {Keywords.KeenEyes.Name} level {Keywords.KeenEyes.Level} | source instance ID: {sourceID}", observation);
    }
    [Fact]
    public void EmptyPendingEffectStackAppearsWhileResponseWindowIsOpen()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameStatePrinter printer = new GameStatePrinter();
        const string heading = "Pending effects (top resolves next):";

        Assert.DoesNotContain(heading, printer.RenderPlayerView(fixture.Game, fixture.First, fixture.First, fixture.Second));
        Assert.True(fixture.Game.OpenResponseWindow(fixture.First));

        string emptyStack = $"{heading}{Environment.NewLine}  (empty){Environment.NewLine}";
        Assert.Contains(emptyStack, printer.RenderPlayerView(fixture.Game, fixture.First, fixture.First, fixture.Second));
        Assert.Contains(emptyStack, printer.RenderPlayerView(fixture.Game, fixture.Second, fixture.First, fixture.Second));
    }
    [Fact]
    public async Task PendingEffectsAppearTopFirstInBothPlayerObservations()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.First, BiomeType.Plains);
        EffectCardData reinforceData = new EffectCardData("Reinforce", TestCardIDs.FromInt(1), 0, -1, CardType.Instant)
        {
            RulesText = "Repair 2 armor on a dinosaur."
        };
        CardInstance reinforce = GameEngineCliHarness.InHand(fixture.First, new CardInstance(reinforceData, (long)int.MaxValue + 1));
        CardInstance response = GameEngineCliHarness.InHand(fixture.Second, GameEngineCliHarness.Effect(CardType.Instant));
        Assert.True(game.OpenResponseWindow(fixture.First));
        Assert.True(game.PlayInstant(fixture.First, reinforce, new ReinforceInstantEffect(reinforce, fixture.First, target)));
        Assert.True(game.PlayInstant(fixture.Second, response, new OverpopulationInstantEffect(response, fixture.Second)));
        IReadOnlyList<PendingEffectView> snapshot = game.GetPendingEffectViews();
        PendingEffectView firstEffect = new PendingEffectView(1, "Player 2", response.GetInstanceID(), response.GetCardName(), string.Empty, null, null, nameof(OverpopulationInstantEffect));
        PendingEffectView secondEffect = new PendingEffectView(2, "Player 1", reinforce.GetInstanceID(), reinforce.GetCardName(), reinforce.GetRulesText(), target.GetInstanceID(), target.GetCardName(), nameof(ReinforceInstantEffect));
        Assert.Equal(new[] { firstEffect, secondEffect }, snapshot);
        RecordingSource first = new RecordingSource(() => "pass");
        RecordingSource second = new RecordingSource(() => "quit");
        GameCliRunner runner = new GameCliRunner(first, second);

        await runner.RunAsync(game, fixture.First, fixture.Second);

        string expectedStack = $"""
            Pending effects (top resolves next):
              Stack position 1
                Summary: {nameof(OverpopulationInstantEffect)}
                Controller: Player 2
                Source: {response.GetCardName()}
                Source instance ID: {response.GetInstanceID()}
              Stack position 2
                Summary: {nameof(ReinforceInstantEffect)}
                Controller: Player 1
                Source: Reinforce
                Source instance ID: {reinforce.GetInstanceID()}
                Target: {target.GetCardName()}
                Target instance ID: {target.GetInstanceID()}
                Source rules: {reinforce.GetRulesText()}
            Your Biomass row:
            """.ReplaceLineEndings();
        Assert.Contains(expectedStack, Assert.Single(first.Requests).Observation);
        Assert.Contains(expectedStack, Assert.Single(second.Requests).Observation);
        Assert.True(game.PassPriority(fixture.Second));
        PendingEffectView remainingEffect = Assert.Single(game.GetPendingEffectViews());
        Assert.Equal(secondEffect with { StackPosition = 1 }, remainingEffect);
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Empty(game.GetPendingEffectViews());
        Assert.Equal(new[] { firstEffect, secondEffect }, snapshot);
    }
    [Fact]
    public void PendingEffectViewsDescribeUpkeepAndEntryEffects()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        PlayerState player = fixture.Active;
        CardInstance host = GameEngineCliHarness.InPlay(fixture, player, BiomeType.Plains);
        CardInstance purussaurus = GameEngineCliHarness.InPlay(fixture, player, BiomeType.Plains);
        CardInstance enteringDinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance oasis = GameEngineCliHarness.Effect(CardType.Phenomenon);
        CardInstance rapidCellDivision = GameEngineCliHarness.Effect(CardType.Adaptation);
        CardInstance symbioticParasite = GameEngineCliHarness.Effect(CardType.Adaptation);
        (PendingEffect Effect, string Summary, CardInstance? Target)[] cases =
        {
            (new BeachedUpkeepEffect(host, player), "If still Beached, this dinosaur loses 1 HP.", null),
            (new GreatOasisUpkeepEffect(oasis, player), "Dinosaurs in Wetlands and Plains heal 1 HP.", null),
            (new PurussaurusEntryDamageEffect(purussaurus, enteringDinosaur, player), "Purussaurus entry trigger: target loses 1 HP if still in play.", enteringDinosaur),
            (new RapidCellDivisionUpkeepEffect(rapidCellDivision, host, player), "Rapid Cell Division: the host heals 2 HP.", host),
            (new SymbioticParasiteUpkeepEffect(symbioticParasite, host, player), "Symbiotic Parasite: the host loses 1 HP if present, then its controller draws a card.", host)
        };

        foreach ((PendingEffect effect, string summary, CardInstance? target) in cases)
        {
            Assert.True(game.AddPendingEffect(effect, player));
            PendingEffectView view = game.GetPendingEffectViews()[0];
            Assert.Equal(summary, view.Summary);
            Assert.Equal(target?.GetInstanceID(), view.TargetInstanceId);
            Assert.Equal(target?.GetCardName(), view.TargetName);
            Assert.False(game.IsTopPendingEffectTargeting(target));
        }
    }
    [Fact]
    public async Task BlockerObservationShowsAttackersAssignmentsAndCombatMarkers()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Hunter, Keywords.Puncture });
        CardInstance blocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(fixture.Game.DeclareAttackers(fixture.Active, new List<CardInstance> { attacker }, hunterTargets: new Dictionary<CardInstance, CardInstance>
        {
            [attacker] = blocker
        }));
        GameTestSetup.CloseEmptyResponseWindow(fixture.Game);
        Assert.True(fixture.Game.DeclareBlocker(fixture.Opponent, attacker, blocker));
        Assert.True(fixture.Game.CombatState.PunctureAttackers.Add(attacker));
        Assert.True(fixture.Game.CombatState.MarkRemovedFromCombat(attacker));
        Assert.True(fixture.Game.CombatState.MarkRemovedFromCombat(blocker));
        RecordingSource active = new RecordingSource();
        RecordingSource opponent = new RecordingSource(() => "quit");

        await RunAsync(fixture, active, opponent);

        Assert.Empty(active.Requests);
        (string observation, string prompt) = Assert.Single(opponent.Requests);
        Assert.Contains("block <attackerID> <blockerID>", prompt);
        Assert.Contains("Step: DeclareBlockers", observation);
        Assert.Contains($"Attacker ID {attacker.GetInstanceID()} |", observation);
        Assert.Contains("Puncture is active", observation);
        Assert.Contains($"Hunter target: ID {blocker.GetInstanceID()} |", observation);
        Assert.Contains("Assigned blockers:", observation);
        Assert.Contains($"ID {blocker.GetInstanceID()} | {blocker.GetCardName()} | removed from combat", observation);
        Assert.Contains("Removed from combat", observation);
    }
    [Fact]
    public async Task ObservationRefreshesAfterSuccessfulBiomassPlacement()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance card = fixture.Active.Hand.GetCards()[0];
        RecordingSource active = new RecordingSource(() => $"biomass {card.GetInstanceID()}", () => "pass", () => "quit");
        RecordingSource opponent = new RecordingSource(() => "pass");

        await RunAsync(fixture, active, opponent);

        Assert.Contains("response priority:", Assert.Single(opponent.Requests).Prompt);
        Assert.Equal(3, active.Requests.Count);
        Assert.Contains("Biomass row cards: 0", active.Requests[0].Observation);
        Assert.Contains($"ID {card.GetInstanceID()} | {card.GetCardName()}", active.Requests[0].Observation);
        Assert.Contains("Biomass row cards: 1", active.Requests[2].Observation);
        Assert.Contains($"ID {card.GetInstanceID()} | production 1 | untapped | face-down", active.Requests[2].Observation);
        Assert.DoesNotContain($"ID {card.GetInstanceID()} | {card.GetCardName()}", active.Requests[2].Observation);
        Assert.True(fixture.Active.Biomass.Contains(card));
    }
    [Fact]
    public async Task RejectedPlayAndMigrationFeedbackReachOnlyActingSource()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance aquatic = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(new[] { Traits.Aquatic }));
        CardInstance migrant = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands);
        Assert.True(fixture.Active.AddBiomass(10));
        int biomassBefore = fixture.Active.GetCurrentBiomass();
        RecordingSource active = new RecordingSource(() => $"play {aquatic.GetInstanceID()} Plains", () => $"migrate {migrant.GetInstanceID()} Scorched_Earth", () => "quit");
        RecordingSource opponent = new RecordingSource();

        await RunAsync(fixture, active, opponent);

        Assert.Equal(new[] { "Card play was rejected.", "Migration was rejected." }, active.Feedback);
        Assert.Empty(opponent.Feedback);
        Assert.Empty(opponent.Requests);
        Assert.True(fixture.Active.Hand.Contains(aquatic));
        Assert.Equal(CardZones.Hand, aquatic.GetCurrentZoneName());
        Assert.Equal(BiomeType.Wetlands, migrant.GetCurrentBiome());
        Assert.Equal(biomassBefore, fixture.Active.GetCurrentBiomass());
    }
    [Fact]
    public async Task RejectedAttackFeedbackReachOnlyActingSource()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        Assert.True(attacker.TapCard());
        RecordingSource active = new RecordingSource(() => $"attack {attacker.GetInstanceID()}", () => "quit");
        RecordingSource opponent = new RecordingSource();

        await RunAsync(fixture, active, opponent);

        Assert.Equal(new[] { "Attacker declaration or an ability target was rejected." }, active.Feedback);
        Assert.Empty(opponent.Feedback);
        Assert.Empty(opponent.Requests);
        Assert.Empty(fixture.Game.CombatState.Attackers);
        Assert.Equal(GameInstance.CombatStep.DeclareAttackers, fixture.Game.CombatState.Step);
        Assert.True(attacker.IsTapped());
    }
    [Fact]
    public async Task RejectedActivatedAbilityFeedbackReachOnlyActingSource()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance dinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        Assert.True(dinosaur.ApplyArmorDamage(1));
        RecordingSource active = new RecordingSource(() => $"use repair {dinosaur.GetInstanceID()} {dinosaur.GetInstanceID()}", () => "quit");
        RecordingSource opponent = new RecordingSource();
        int defenseBefore = dinosaur.GetCurrentDefense();

        await RunAsync(fixture, active, opponent);

        Assert.Equal(new[] { "Repair was rejected." }, active.Feedback);
        Assert.Empty(opponent.Feedback);
        Assert.Empty(opponent.Requests);
        Assert.Equal(defenseBefore, dinosaur.GetCurrentDefense());
        Assert.False(dinosaur.IsTapped());
    }
    [Theory]
    [InlineData(null)]
    [InlineData("quit")]
    public async Task InjectedSourceExitStopsRunnerWithoutAskingOtherPlayer(string? command)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance[] handBefore = fixture.Active.Hand.GetCards().ToArray();
        RecordingSource active = new RecordingSource(() => command);
        RecordingSource opponent = new RecordingSource();

        MatchRunResult result = await RunAsync(fixture, active, opponent);

        string expectedDetail = "Input ended during the turn.";
        if (command == "quit")
        {
            expectedDetail = "Player quit during the turn.";
        }
        Assert.Equal(new MatchRunResult(MatchRunOutcome.Interrupted, expectedDetail), result);
        Assert.Single(active.Requests);
        Assert.Empty(opponent.Requests);
        Assert.Empty(active.Feedback);
        Assert.Empty(opponent.Feedback);
        Assert.Equal(handBefore, fixture.Active.Hand.GetCards());
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
        Assert.Equal(GameInstance.GameStatus.active, fixture.Game.GetCurrentGameStatus);
    }
    [Fact]
    public async Task TerminalResultStopsInjectedSourcesAndIsReturnedByGameEngine()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        Assert.True(fixture.Opponent.SetHealth(attacker.GetCurrentAttack()));
        RecordingSource active = new RecordingSource(() => $"attack {attacker.GetInstanceID()}", () => "pass", () => "pass", () => "resolve", () => throw new Xunit.Sdk.XunitException("Requested a command after game end."));
        RecordingSource opponent = new RecordingSource(() => "pass", () => "block-done", () => "pass", () => throw new Xunit.Sdk.XunitException("Requested a command after game end."));
        MatchRunResult? result = null;
        string output = await GameEngineCliHarness.CaptureAsync(new StringReader(""), async () =>
        {
            result = await RunAsync(fixture, active, opponent);
        });

        Assert.Equal(GameInstance.GameStatus.won, fixture.Game.GetCurrentGameStatus);
        Assert.Same(fixture.Active, fixture.Game.GetWinningPlayer());
        Assert.Equal(4, active.Requests.Count);
        Assert.Equal(3, opponent.Requests.Count);
        Assert.Contains("response priority:", active.Requests[2].Prompt);
        Assert.Contains("response priority:", opponent.Requests[2].Prompt);
        Assert.Empty(active.Feedback);
        Assert.Empty(opponent.Feedback);
        MatchRunOutcome expected = MatchRunOutcome.PlayerOneWon;
        if (fixture.Active == fixture.Second)
        {
            expected = MatchRunOutcome.PlayerTwoWon;
        }
        Assert.Equal(new MatchRunResult(expected), result);
        Assert.Empty(output);
    }
    private static Task<MatchRunResult> RunAsync(CliGame fixture, RecordingSource active, RecordingSource opponent)
    {
        GameEngine engine = fixture.Active == fixture.First
            ? new GameEngine(active, opponent)
            : new GameEngine(opponent, active);
        return engine.RunInteractiveMatchAsync(fixture.Game, fixture.First, fixture.Second);
    }

    private sealed class RecordingSource : IPlayerCommandSource
    {
        private readonly Queue<Func<string?>> _commands;
        public List<(string Observation, string Prompt)> Requests { get; } = new();
        public List<string> Feedback { get; } = new();

        public RecordingSource(params Func<string?>[] commands)
        {
            _commands = new Queue<Func<string?>>(commands);
        }
        public Task<CommandSourceResult> GetCommandAsync(string observation, string prompt, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add((observation, prompt));
            if (_commands.TryDequeue(out Func<string?>? command))
            {
                return Task.FromResult(GameEngineCliHarness.ToCommandSourceResult(command()));
            }
            return Task.FromResult(CommandSourceResult.EndOfInput());
        }
        public void ReceiveFeedback(string message)
        {
            Feedback.Add(message);
        }
    }
}
