using System.Text.Json;
using Xunit;

public sealed class AgentActionDispatcherTests
{
    [Fact]
    public void EmptyJsonActionDoesNotAcceptOpeningHand()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        GameInstance game = fixture.Game;
        AgentAction empty = Assert.IsType<AgentAction>(JsonSerializer.Deserialize<AgentAction>("{}", AgentProtocolJson.CreateOptions()));
        Assert.Equal(AgentActionKind.None, empty.Type);
        Assert.False(game.SubmitAgentAction(fixture.First, empty));
        Assert.False(game.SubmitAgentAction(new PlayerState(new Deck()), new AgentAction { Type = AgentActionKind.KeepOpeningHand }));
        Assert.True(game.SubmitAgentAction(fixture.First, new AgentAction { Type = AgentActionKind.RedrawOpeningHand }));
        CardInstance bottomCard = fixture.First.Hand.GetCards()[0];
        AgentAction putOnBottom = new AgentAction { Type = AgentActionKind.PutOpeningCardOnBottom, CardInstanceId = bottomCard.GetInstanceID() };
        Assert.False(game.SubmitAgentAction(fixture.Second, putOnBottom));
        Assert.True(game.SubmitAgentAction(fixture.First, putOnBottom));
        Assert.Same(bottomCard, fixture.First.Deck.GetCards()[0]);
        Assert.True(game.SubmitAgentAction(fixture.Second, new AgentAction { Type = AgentActionKind.KeepOpeningHand }));
        Assert.Equal(GameInstance.GameStatus.active, game.GetCurrentGameStatus);
    }
    [Fact]
    public void PlayFromHandRejectsWrongActorAndMissingChoicesBeforePaying()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Typed play dinosaur", TestCardIDs.FromInt((int)id), 2, 5, 3, 2, 2, -1, "typed-play", (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType>());
        CardInstance dinosaur = GameEngineCliHarness.InHand(fixture.Active, new CardInstance(data, id));
        Assert.True(fixture.Active.AddBiomass(3));
        AgentAction play = new AgentAction { Type = AgentActionKind.PlayDinosaurFromHand, CardInstanceId = id, Biome = BiomeType.Plains };
        long hiddenTarget = fixture.Opponent.Hand.GetCards()[0].GetInstanceID();

        Assert.False(game.SubmitAgentAction(fixture.Opponent, play));
        Assert.False(game.SubmitAgentAction(fixture.Active, play with { Biome = null }));
        Assert.False(game.SubmitAgentAction(fixture.Active, play with { TargetInstanceId = hiddenTarget }));
        Assert.Equal(3, fixture.Active.GetCurrentBiomass());
        Assert.True(fixture.Active.Hand.Contains(dinosaur));

        Assert.True(game.SubmitAgentAction(fixture.Active, play));
        Assert.Equal(1, fixture.Active.GetCurrentBiomass());
        Assert.False(fixture.Active.Hand.Contains(dinosaur));
        Assert.True(game.ControlsCard(fixture.Active, dinosaur));
        Assert.Equal(BiomeType.Plains, dinosaur.GetCurrentBiome());
    }
    [Theory]
    [InlineData(AgentActionKind.PlayDinosaurFromHand)]
    [InlineData(AgentActionKind.PlayDinosaurFromBiomass)]
    [InlineData(AgentActionKind.PlayUnearthedDinosaur)]
    public void DinosaurPlayActionsRequireSwallowWholeTargetToBeChosenAfterEntry(AgentActionKind actionKind)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance dinosaur = GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.SwallowWhole, Keywords.DoubleBiomass, Keywords.Unearthed });
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        switch (actionKind)
        {
            case AgentActionKind.PlayDinosaurFromHand:
                GameEngineCliHarness.InHand(fixture.Active, dinosaur);
                break;
            case AgentActionKind.PlayDinosaurFromBiomass:
                Assert.True(fixture.Active.Deck.Push(dinosaur));
                Assert.True(fixture.Active.AddCardToBiomassFromDeck(dinosaur));
                Assert.True(dinosaur.SetFaceUp());
                break;
            case AgentActionKind.PlayUnearthedDinosaur:
                Assert.True(dinosaur.SendToTarpits());
                Assert.True(fixture.Active.Tarpits.Push(dinosaur));
                break;
        }
        Assert.True(fixture.Active.AddBiomass(2));
        AgentAction play = new AgentAction { Type = actionKind, CardInstanceId = dinosaur.GetInstanceID(), Biome = BiomeType.Plains };
        Assert.False(game.SubmitAgentAction(fixture.Active, play with { TargetInstanceId = target.GetInstanceID() }));
        Assert.False(dinosaur.IsInPlay());
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());

        Assert.True(game.SubmitAgentAction(fixture.Active, play));
        Assert.True(dinosaur.IsInPlay());
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(fixture.Active));
        Assert.Same(target, Assert.Single(choice.SelectableCards));
        Assert.True(game.SubmitAgentAction(fixture.Active, new AgentAction { Type = AgentActionKind.SubmitPendingCardChoice, SelectedCardInstanceId = target.GetInstanceID() }));
        Assert.True(target.IsInPlay());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.True(target.IsInTarpits());
    }
    [Fact]
    public void PhaseAndCombatActionsRequireTheCorrectPlayer()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance dinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance activeHandCard = fixture.Active.Hand.GetCards()[0];
        CardInstance opponentBiomassCard = fixture.Opponent.Hand.GetCards()[0];
        Assert.True(fixture.Opponent.AddCardToBiomass(opponentBiomassCard));
        Assert.True(fixture.Active.AddBiomass(1));
        AgentAction advance = new AgentAction { Type = AgentActionKind.AdvancePhase };
        AgentAction pass = new AgentAction { Type = AgentActionKind.PassPriority };
        AgentAction tap = new AgentAction { Type = AgentActionKind.TapBiomass, CardInstanceId = opponentBiomassCard.GetInstanceID() };
        Assert.False(game.SubmitAgentAction(fixture.Opponent, advance));
        Assert.True(game.SubmitAgentAction(fixture.Active, advance));
        AgentAction declareNone = new AgentAction { Type = AgentActionKind.DeclareAttackers };
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.Equal(GameInstance.CombatStep.None, game.CombatState.Step);
        Assert.True(game.IsResponseWindowOpen());
        Assert.False(game.HasPendingEffects());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.False(game.SubmitAgentAction(fixture.Active, declareNone));
        Assert.False(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, tap));
        Assert.Equal(opponentBiomassCard.GetBiomassProduction(), fixture.Opponent.GetCurrentBiomass());
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.False(game.MigrateCard(fixture.Active, dinosaur, BiomeType.Wetlands));
        Assert.False(game.BiomassCard(fixture.Active, activeHandCard));
        Assert.Equal(BiomeType.Plains, dinosaur.GetCurrentBiome());
        Assert.Equal(1, fixture.Active.GetCurrentBiomass());
        Assert.True(fixture.Active.Hand.Contains(activeHandCard));
        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(GameInstance.GamePhases.Combat, game.GetCurrentPhase);
        Assert.False(game.SubmitAgentAction(fixture.Opponent, declareNone));
        Assert.True(game.SubmitAgentAction(fixture.Active, declareNone));
        Assert.Empty(game.CombatState.Attackers);

        AgentAction finishBlocking = new AgentAction { Type = AgentActionKind.FinishBlockerDeclaration };
        Assert.False(game.SubmitAgentAction(fixture.Active, finishBlocking));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, finishBlocking));
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, finishBlocking));
        AgentAction resolve = new AgentAction { Type = AgentActionKind.ResolveCombat };
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Active, game.GetPriorityPlayer());
        Assert.False(game.SubmitAgentAction(fixture.Active, resolve));
        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, resolve));
        Assert.True(game.SubmitAgentAction(fixture.Active, resolve));
    }
    [Fact]
    public void DefenderCanPlayAnInstantAfterAttackersAreDeclared()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        GameInstance game = fixture.Game;
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance blocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance instant = AddMappedInstant(fixture.Opponent, "desperate-migration-effect");
        Assert.True(fixture.Opponent.AddBiomass(2));
        AgentAction attack = new AgentAction { Type = AgentActionKind.DeclareAttackers, Attackers = new[] { new AgentAttackDeclaration { AttackerInstanceId = attacker.GetInstanceID() } } };
        AgentAction block = new AgentAction { Type = AgentActionKind.DeclareBlocker, AttackerInstanceId = attacker.GetInstanceID(), BlockerInstanceId = blocker.GetInstanceID() };
        AgentAction pass = new AgentAction { Type = AgentActionKind.PassPriority };
        AgentAction play = new AgentAction { Type = AgentActionKind.PlayInstant, CardInstanceId = instant.GetInstanceID(), MigrationChoicesProvided = true };

        Assert.True(game.OpenResponseWindow(fixture.Active));
        Assert.False(game.SubmitAgentAction(fixture.Active, attack));
        Assert.False(attacker.IsTapped());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.SubmitAgentAction(fixture.Active, attack));
        Assert.True(game.IsResponseWindowOpen());
        Assert.False(game.HasPendingEffects());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.False(game.SubmitAgentAction(fixture.Opponent, block));
        Assert.Empty(game.CombatState.Blockers[attacker]);

        Assert.True(game.SubmitAgentAction(fixture.Opponent, play));
        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.True(fixture.Opponent.Tarpits.Contains(instant));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, block));
        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, block));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, block));
        Assert.False(blocker.IsTapped());
        Assert.Empty(game.CombatState.Blockers[attacker]);
        Assert.Same(blocker, Assert.Single(game.CombatState.ProposedBlocks).Blocker);
        Assert.True(game.SubmitAgentAction(fixture.Opponent, new AgentAction { Type = AgentActionKind.FinishBlockerDeclaration }));
        Assert.Same(blocker, Assert.Single(game.CombatState.Blockers[attacker]));
        AgentObservation observation = game.GetAgentObservationFor(fixture.Active, AgentDecisionKind.ResponsePriority);
        AgentAttackerObservation attackerView = Assert.Single(observation.Combat!.Attackers);
        Assert.Equal(blocker.GetInstanceID(), Assert.Single(attackerView.AssignedBlockerInstanceIds));
        Assert.Empty(attackerView.ProposedBlockerInstanceIds);
    }
    [Fact]
    public void DefenderCanPlayProwlerAfterBlockersBeforeDamage()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        GameInstance game = fixture.Game;
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Haste });
        CardInstance blocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance prowler = GameEngineCliHarness.InHand(fixture.Opponent, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.Prowler }));

        Assert.True(game.DeclareAttackers(fixture.Active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.DeclareBlocker(fixture.Opponent, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Active, game.GetPriorityPlayer());
        Assert.False(game.ResolveCombat());

        Assert.False(game.PlayCard(fixture.Opponent, prowler, BiomeType.Plains));
        Assert.True(game.PassPriority(fixture.Active));
        Assert.True(game.PlayCard(fixture.Opponent, prowler, BiomeType.Plains));
        Assert.True(prowler.IsInPlay());
        Assert.False(prowler.IsTapped());
        Assert.False(prowler.CanAttackOnTurn(game.GetTurnCount));
        Assert.Same(fixture.Active, game.GetPriorityPlayer());

        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
    }
    [Fact]
    public void TypedAttackValidatesDeclarationsBeforeApplyingDevastateGrapplerAndHunter()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        GameInstance game = fixture.Game;
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Devastate, Keywords.Grappler, Keywords.Hunter });
        Assert.True(attacker.ModifyCurrentSize(2));
        CardInstance grappleTarget = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance hunterTarget = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance phenomenon = GameEngineCliHarness.Effect(CardType.Phenomenon);
        Assert.True(game.Board.AddPhenomenonToBoard(fixture.Opponent, phenomenon));
        AgentAttackDeclaration declaration = new AgentAttackDeclaration
        {
            AttackerInstanceId = attacker.GetInstanceID(),
            DevastateTargetInstanceId = phenomenon.GetInstanceID(),
            GrapplerTargetInstanceId = grappleTarget.GetInstanceID(),
            HunterTargetInstanceId = hunterTarget.GetInstanceID()
        };
        AgentAction attack = new AgentAction { Type = AgentActionKind.DeclareAttackers, Attackers = new[] { declaration } };
        AgentAttackDeclaration wrongDevastateTarget = declaration with { DevastateTargetInstanceId = hunterTarget.GetInstanceID() };
        AgentAttackDeclaration wrongGrappleTarget = declaration with { GrapplerTargetInstanceId = attacker.GetInstanceID() };

        Assert.False(game.SubmitAgentAction(fixture.Active, attack with { Attackers = new[] { declaration, declaration } }));
        Assert.False(game.SubmitAgentAction(fixture.Active, attack with { Attackers = new[] { declaration, null! } }));
        Assert.False(game.SubmitAgentAction(fixture.Active, attack with { Attackers = new[] { wrongDevastateTarget } }));
        Assert.False(game.SubmitAgentAction(fixture.Active, attack with { Attackers = new[] { wrongGrappleTarget } }));
        Assert.Empty(game.CombatState.Attackers);
        Assert.False(attacker.IsTapped());
        Assert.False(grappleTarget.IsTapped());
        Assert.True(game.Board.IsCurrentPhenomenon(phenomenon));
        Assert.Equal(GameInstance.CombatStep.DeclareAttackers, game.CombatState.Step);

        Assert.True(game.SubmitAgentAction(fixture.Active, attack));
        Assert.Same(attacker, Assert.Single(game.CombatState.Attackers));
        Assert.True(fixture.Opponent.Tarpits.Contains(phenomenon));
        Assert.True(grappleTarget.WasGrappledBy(attacker.GetInstanceID()));
        Assert.Same(hunterTarget, game.CombatState.HunterTargets[attacker]);
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, game.CombatState.Step);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MainResponseWindowLetsBothAgentsPlayInstantsInStackOrder(bool enterCombat)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        PlayerState firstPlayer = fixture.Active;
        PlayerState secondPlayer = fixture.Opponent;
        AgentAction open = Assert.IsType<AgentAction>(JsonSerializer.Deserialize<AgentAction>("{\"type\":\"OpenResponseWindow\"}", AgentProtocolJson.CreateOptions()));
        if (enterCombat)
        {
            (firstPlayer, secondPlayer) = (secondPlayer, firstPlayer);
            open = new AgentAction { Type = AgentActionKind.AdvancePhase };
        }
        CardInstance first = AddMappedInstant(firstPlayer, "desperate-migration-effect");
        CardInstance second = AddMappedInstant(secondPlayer, "desperate-migration-effect");
        Assert.True(firstPlayer.AddBiomass(2));
        Assert.True(secondPlayer.AddBiomass(2));
        AgentAction play = new AgentAction { Type = AgentActionKind.PlayInstant, CardInstanceId = first.GetInstanceID(), MigrationChoicesProvided = true };
        AgentAction pass = new AgentAction { Type = AgentActionKind.PassPriority };

        Assert.True(game.SubmitAgentAction(fixture.Active, open));
        Assert.Same(firstPlayer, game.GetPriorityPlayer());
        Assert.True(game.SubmitAgentAction(firstPlayer, play));
        Assert.Same(secondPlayer, game.GetPriorityPlayer());
        Assert.True(game.SubmitAgentAction(secondPlayer, play with { CardInstanceId = second.GetInstanceID() }));

        Assert.True(game.SubmitAgentAction(firstPlayer, pass));
        Assert.True(game.SubmitAgentAction(secondPlayer, pass));
        Assert.True(secondPlayer.Tarpits.Contains(second));
        Assert.False(firstPlayer.Tarpits.Contains(first));
        Assert.True(game.IsResponseWindowOpen());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);

        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.True(firstPlayer.Tarpits.Contains(first));
        Assert.False(game.HasPendingEffects());
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Active, game.GetPriorityPlayer());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.Equal(enterCombat, game.IsCombatStartPending());

        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.False(game.IsResponseWindowOpen());
        if (enterCombat)
        {
            Assert.Equal(GameInstance.GamePhases.Combat, game.GetCurrentPhase);
            Assert.Equal(GameInstance.CombatStep.DeclareAttackers, game.CombatState.Step);
        }
        else
        {
            Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        }
    }
    [Fact]
    public void OpponentCanPlayInstantAfterNormalDinosaurPlay()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance dinosaur = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur());
        CardInstance secondDinosaur = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur());
        CardInstance instant = AddMappedInstant(fixture.Opponent, "desperate-migration-effect");
        Assert.True(fixture.Opponent.AddBiomass(2));
        AgentAction playDinosaur = new AgentAction { Type = AgentActionKind.PlayDinosaurFromHand, CardInstanceId = dinosaur.GetInstanceID(), Biome = BiomeType.Plains };
        AgentAction playSecondDinosaur = playDinosaur with { CardInstanceId = secondDinosaur.GetInstanceID() };
        AgentAction playInstant = new AgentAction { Type = AgentActionKind.PlayInstant, CardInstanceId = instant.GetInstanceID(), MigrationChoicesProvided = true };
        AgentAction advance = new AgentAction { Type = AgentActionKind.AdvancePhase };
        AgentAction pass = new AgentAction { Type = AgentActionKind.PassPriority };

        Assert.True(game.SubmitAgentAction(fixture.Active, playDinosaur));
        Assert.True(dinosaur.IsInPlay());
        Assert.True(game.IsResponseWindowOpen());
        Assert.False(game.HasPendingEffects());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.False(game.SubmitAgentAction(fixture.Active, advance));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, playInstant));

        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.True(fixture.Opponent.Tarpits.Contains(instant));
        Assert.Same(fixture.Active, game.GetPriorityPlayer());
        Assert.False(game.SubmitAgentAction(fixture.Active, playSecondDinosaur));
        Assert.True(fixture.Active.Hand.Contains(secondDinosaur));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.True(game.SubmitAgentAction(fixture.Active, playSecondDinosaur));
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
    }
    [Fact]
    public void MainActionsGiveOpponentPriorityAndBiomassTappingOpensNoWindow()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance biomass = fixture.Active.Hand.Peek();
        CardInstance migrant = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance unearthed = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Unearthed });
        Assert.True(game.Board.SendCardToTarpits(unearthed));
        AgentAction place = new AgentAction { Type = AgentActionKind.PlaceBiomass, CardInstanceId = biomass.GetInstanceID() };
        AgentAction migrate = new AgentAction { Type = AgentActionKind.MigrateDinosaur, CardInstanceId = migrant.GetInstanceID(), Biome = BiomeType.Wetlands };
        AgentAction unearth = new AgentAction { Type = AgentActionKind.PlayUnearthedDinosaur, CardInstanceId = unearthed.GetInstanceID(), Biome = BiomeType.Plains };

        Assert.False(game.SubmitAgentAction(fixture.Opponent, place with { CardInstanceId = fixture.Opponent.Hand.Peek().GetInstanceID() }));
        Assert.False(game.SubmitAgentAction(fixture.Active, migrate));
        Assert.False(game.SubmitAgentAction(fixture.Active, unearth));
        Assert.False(game.IsResponseWindowOpen());

        Assert.True(game.SubmitAgentAction(fixture.Active, place));
        Assert.True(fixture.Active.Biomass.Contains(biomass));
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.SubmitAgentAction(fixture.Active, place with { Type = AgentActionKind.TapBiomass }));
        Assert.True(biomass.IsTapped());
        Assert.Equal(biomass.GetBiomassProduction(), fixture.Active.GetCurrentBiomass());
        Assert.False(game.IsResponseWindowOpen());
        Assert.Null(game.GetPriorityPlayer());

        Assert.True(game.SubmitAgentAction(fixture.Active, migrate));
        Assert.Equal(BiomeType.Wetlands, migrant.GetCurrentBiome());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(fixture.Active.AddBiomass(5));
        Assert.True(game.SubmitAgentAction(fixture.Active, unearth));
        Assert.True(unearthed.IsInPlay());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Fact]
    public void EmptyMainResponseWindowBlocksOrdinaryPlayUntilBothPlayersPass()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance dinosaur = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur());
        CardInstance unearthed = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Unearthed });
        Assert.True(game.Board.SendCardToTarpits(unearthed));
        Assert.True(fixture.Active.AddBiomass(5));
        AgentAction open = new AgentAction { Type = AgentActionKind.OpenResponseWindow };
        AgentAction pass = new AgentAction { Type = AgentActionKind.PassPriority };
        AgentAction advance = new AgentAction { Type = AgentActionKind.AdvancePhase };
        AgentAction play = new AgentAction { Type = AgentActionKind.PlayDinosaurFromHand, CardInstanceId = dinosaur.GetInstanceID(), Biome = BiomeType.Plains };
        AgentAction unearth = play with { Type = AgentActionKind.PlayUnearthedDinosaur, CardInstanceId = unearthed.GetInstanceID() };

        Assert.False(game.SubmitAgentAction(fixture.Opponent, open));
        Assert.True(game.SubmitAgentAction(fixture.Active, open));
        Assert.False(game.SubmitAgentAction(fixture.Active, open));
        Assert.Empty(game.GetPendingEffectViews());
        Assert.False(game.SubmitAgentAction(fixture.Active, advance));
        Assert.False(game.SubmitAgentAction(fixture.Active, play));
        Assert.False(game.SubmitAgentAction(fixture.Active, unearth));
        Assert.True(fixture.Active.Hand.Contains(dinosaur));
        Assert.True(fixture.Active.Tarpits.Contains(unearthed));
        Assert.Equal(5, fixture.Active.GetCurrentBiomass());

        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.True(game.SubmitAgentAction(fixture.Active, play));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.SubmitAgentAction(fixture.Active, unearth));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.SubmitAgentAction(fixture.Active, advance));
        Assert.False(game.SubmitAgentAction(fixture.Active, open));
    }
    [Fact]
    public void DesperateMigrationDistinguishesOmittedChoicesFromExplicitEmptyList()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance instant = AddMappedInstant(fixture.Active, "desperate-migration-effect");
        CardInstance dinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands);
        CardInstance enemy = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Wetlands);
        AgentAction play = new AgentAction { Type = AgentActionKind.PlayInstant, CardInstanceId = instant.GetInstanceID() };
        AgentAction explicitChoices = play with { MigrationChoicesProvided = true };
        Assert.True(fixture.Active.AddBiomass(3));
        Assert.True(game.OpenResponseWindow(fixture.Active));

        Assert.False(game.SubmitAgentAction(fixture.Active, play));
        Assert.False(game.SubmitAgentAction(fixture.Active, play with { MigrationChoices = new[] { new AgentMigrationChoice(dinosaur.GetInstanceID(), BiomeType.Tundra) } }));
        Assert.False(game.SubmitAgentAction(fixture.Active, explicitChoices with { MigrationChoices = new[] { new AgentMigrationChoice(enemy.GetInstanceID(), BiomeType.Tundra) } }));
        Assert.False(game.SubmitAgentAction(fixture.Active, explicitChoices with { MigrationChoices = null! }));
        Assert.False(game.SubmitAgentAction(fixture.Active, explicitChoices with { MigrationChoices = new AgentMigrationChoice[] { null! } }));
        Assert.Equal(3, fixture.Active.GetCurrentBiomass());
        Assert.True(fixture.Active.Hand.Contains(instant));
        Assert.False(game.HasPendingEffects());

        Assert.True(game.SubmitAgentAction(fixture.Active, explicitChoices));
        Assert.Equal(1, fixture.Active.GetCurrentBiomass());
        AgentAction pass = new AgentAction { Type = AgentActionKind.PassPriority };
        Assert.False(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, pass));
        Assert.True(game.SubmitAgentAction(fixture.Active, pass));
        Assert.True(fixture.Active.Tarpits.Contains(instant));
        Assert.Equal(BiomeType.Wetlands, dinosaur.GetCurrentBiome());
    }
    [Fact]
    public void PendingCardChoiceRequiresChooserAndSelectableCard()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance instant = AddMappedInstant(fixture.Active, "scent-on-the-wind-effect");
        CardInstance visibleOnly = GameEngineCliHarness.Dinosaur();
        CardInstance selectable = GameEngineCliHarness.Dinosaur(new[] { Traits.Carnivore });
        Assert.True(fixture.Active.Deck.Push(visibleOnly));
        Assert.True(fixture.Active.Deck.Push(selectable));
        Assert.True(fixture.Active.AddBiomass(2));
        Assert.True(game.OpenResponseWindow(fixture.Active));
        Assert.True(game.SubmitAgentAction(fixture.Active, new AgentAction { Type = AgentActionKind.PlayInstant, CardInstanceId = instant.GetInstanceID() }));
        BeachedTestFixtures.ResolveTopEffect(game);
        AgentAction choose = new AgentAction { Type = AgentActionKind.SubmitPendingCardChoice, SelectedCardInstanceId = selectable.GetInstanceID() };

        Assert.False(game.SubmitAgentAction(fixture.Opponent, choose));
        Assert.False(game.SubmitAgentAction(fixture.Active, choose with { SelectedCardInstanceId = visibleOnly.GetInstanceID() }));
        Assert.True(fixture.Active.Deck.Contains(visibleOnly));
        Assert.True(fixture.Active.Deck.Contains(selectable));

        Assert.True(game.SubmitAgentAction(fixture.Active, choose));
        Assert.True(fixture.Active.Hand.Contains(selectable));
        Assert.True(fixture.Active.Tarpits.Contains(visibleOnly));
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void TypedRunnerRequiresAbilityDestinationAndResponsePriority()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(startingTurn: 2);
        GameInstance game = fixture.Game;
        CardInstance runner = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Tundra, keywords: new[] { Keywords.Prowler, Keywords.Runner });
        AgentAction action = new AgentAction
        {
            Type = AgentActionKind.UseActivatedAbility,
            ActivatedAbility = AgentActivatedAbilityKind.Runner,
            CardInstanceId = runner.GetInstanceID(),
            Biome = BiomeType.Wetlands
        };
        Assert.True(game.OpenResponseWindow(fixture.Active));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, action));
        Assert.True(game.PassPriority(fixture.Active));
        Assert.False(game.SubmitAgentAction(fixture.Active, action));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, action with { ActivatedAbility = null }));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, action with { Biome = null }));
        Assert.Equal(BiomeType.Tundra, runner.GetCurrentBiome());
        Assert.False(runner.IsTapped());

        Assert.True(game.SubmitAgentAction(fixture.Opponent, action));
        Assert.Equal(BiomeType.Tundra, runner.GetCurrentBiome());
        Assert.True(runner.IsTapped());
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Active, game.GetPriorityPlayer());
        Assert.True(game.PassPriority(fixture.Active));
        Assert.Equal(BiomeType.Tundra, runner.GetCurrentBiome());
        Assert.True(game.PassPriority(fixture.Opponent));
        Assert.Equal(BiomeType.Wetlands, runner.GetCurrentBiome());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    private static CardInstance AddMappedInstant(PlayerState player, string abilityKey)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(abilityKey, TestCardIDs.FromInt((int)id), 2, -1, CardType.Instant)
        {
            AbilityKeys = new[] { abilityKey }
        };
        return GameEngineCliHarness.InHand(player, new CardInstance(data, id));
    }
}
