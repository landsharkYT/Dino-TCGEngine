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
    [Fact]
    public void PhaseAndCombatActionsRequireTheCorrectPlayer()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        AgentAction advance = new AgentAction { Type = AgentActionKind.AdvancePhase };
        Assert.False(game.SubmitAgentAction(fixture.Opponent, advance));
        Assert.True(game.SubmitAgentAction(fixture.Active, advance));
        AgentAction declareNone = new AgentAction { Type = AgentActionKind.DeclareAttackers };
        Assert.False(game.SubmitAgentAction(fixture.Opponent, declareNone));
        Assert.True(game.SubmitAgentAction(fixture.Active, declareNone));
        Assert.Empty(game.CombatState.Attackers);

        AgentAction finishBlocking = new AgentAction { Type = AgentActionKind.FinishBlockerDeclaration };
        Assert.False(game.SubmitAgentAction(fixture.Active, finishBlocking));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, finishBlocking));
        AgentAction resolve = new AgentAction { Type = AgentActionKind.ResolveCombat };
        Assert.False(game.SubmitAgentAction(fixture.Opponent, resolve));
        Assert.True(game.SubmitAgentAction(fixture.Active, resolve));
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
        CliGame fixture = GameEngineCliHarness.CreateGame();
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
        Assert.Equal(BiomeType.Wetlands, runner.GetCurrentBiome());
        Assert.True(runner.IsTapped());
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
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
