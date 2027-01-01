using Xunit;

public sealed class DinosaurActivatedAbilityTests
{
    [Fact]
    public void ArchelonCanActivateOncePerTurnAndLosesDefenseBonusAtItsNextUntap()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance archelon = AddMappedDinosaur(fixture, "archelon-effect");
        Assert.True(fixture.Active.AddBiomass(4));

        Assert.True(game.UseArchelon(fixture.Active, archelon));
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.Equal(2, archelon.GetCurrentDefense());
        Assert.False(archelon.IsTapped());
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());

        Assert.True(game.PassPriority(fixture.Opponent));
        Assert.Equal(2, archelon.GetCurrentDefense());
        Assert.True(game.PassPriority(fixture.Active));
        Assert.Equal(4, archelon.GetCurrentDefense());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.UseArchelon(fixture.Active, archelon));
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());

        FinishTurnFromMain(game);
        Assert.Same(fixture.Opponent, game.GetActivePlayer());
        Assert.Equal(4, archelon.GetCurrentDefense());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(4, archelon.GetCurrentDefense());

        FinishTurnFromMain(game);
        Assert.Same(fixture.Active, game.GetActivePlayer());
        Assert.Equal(GameInstance.GamePhases.Untap, game.GetCurrentPhase);
        Assert.Equal(2, archelon.GetCurrentDefense());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(fixture.Active.AddBiomass(2));
        Assert.True(game.UseArchelon(fixture.Active, archelon));
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(4, archelon.GetCurrentDefense());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DilophosaurusCanPoisonEitherPlayersDinosaurAndCanRepeatAfterUntapping(bool targetIsFriendly)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = AddMappedDinosaur(fixture, "dilophosaurus-effect");
        PlayerState targetController = fixture.Opponent;
        if (targetIsFriendly)
        {
            targetController = fixture.Active;
        }
        CardInstance target = GameEngineCliHarness.InPlay(fixture, targetController, BiomeType.Plains);
        Assert.True(target.AddCounter(Counters.Poison.Name, 1));
        Assert.True(fixture.Active.AddBiomass(4));

        Assert.True(game.UseDilophosaurus(fixture.Active, source, target));
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.True(source.IsTapped());
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());
        Assert.Equal(1, Assert.Single(target.GetCurrentCounters()).Amount);
        Assert.True(game.PassPriority(fixture.Opponent));
        Assert.Equal(1, Assert.Single(target.GetCurrentCounters()).Amount);
        Assert.True(game.PassPriority(fixture.Active));
        Assert.Equal(2, Assert.Single(target.GetCurrentCounters()).Amount);
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.UseDilophosaurus(fixture.Active, source, target));
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());

        Assert.True(source.UntapCard());
        Assert.True(game.UseDilophosaurus(fixture.Active, source, target));
        Assert.Equal(0, fixture.Active.GetCurrentBiomass());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.DoesNotContain(target, game.Board.CardsInPlay);
        Assert.Null(game.Board.GetController(target));
        Assert.True(targetController.Tarpits.Contains(target));
    }
    [Fact]
    public void DilophosaurusPaysForImmuneTargetsAndPreservesBiomassAndTapStateOnRejection()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = AddMappedDinosaur(fixture, "dilophosaurus-effect");
        CardInstance immune = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains, keywords: new[] { Keywords.Immune });
        CardInstance camouflaged = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains, keywords: new[] { Keywords.Camo });
        CardInstance otherBiome = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Wetlands);

        Assert.False(game.UseDilophosaurus(fixture.Active, source, immune));
        Assert.False(source.IsTapped());
        Assert.True(fixture.Active.AddBiomass(2));
        Assert.False(game.UseDilophosaurus(fixture.Active, source, camouflaged));
        Assert.False(game.UseDilophosaurus(fixture.Active, source, otherBiome));
        Assert.False(source.IsTapped());
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());

        Assert.True(game.UseDilophosaurus(fixture.Active, source, immune));
        Assert.True(source.IsTapped());
        Assert.Equal(0, fixture.Active.GetCurrentBiomass());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.False(immune.HasCounter(Counters.Poison.Name));
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Fact]
    public void DilophosaurusDoesNotPoisonATargetThatLeavesTheDeclaredBiome()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = AddMappedDinosaur(fixture, "dilophosaurus-effect");
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(fixture.Active.AddBiomass(2));
        Assert.True(game.UseDilophosaurus(fixture.Active, source, target));
        Assert.Equal(target.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).TargetInstanceId);

        Assert.True(game.Board.MigrateCardByEffect(target, BiomeType.Wetlands));
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.False(target.HasCounter(Counters.Poison.Name));
        Assert.True(source.IsTapped());
        Assert.Equal(0, fixture.Active.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Fact]
    public async Task CliAcceptsArchelonAndDilophosaurusInMainAndRejectsThemDuringPriority()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance archelon = AddMappedDinosaur(fixture, "archelon-effect");
        CardInstance dilophosaurus = AddMappedDinosaur(fixture, "dilophosaurus-effect");
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(fixture.Active.AddBiomass(4));
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));
        string useArchelon = $"use archelon {archelon.GetInstanceID()}";
        string useDilophosaurus = $"use dilophosaurus {dilophosaurus.GetInstanceID()} {target.GetInstanceID()}";
        Queue<string> commands = new Queue<string>(new[] { useArchelon, useDilophosaurus, "pass", "pass", useArchelon, "pass", "pass", "pass", "pass", useDilophosaurus, "pass", "pass", "pass", "pass" });
        List<string> prompts = new List<string>();
        List<string> feedback = new List<string>();
        DelegatePlayerCommandSource source = new DelegatePlayerCommandSource((_, prompt) =>
        {
            prompts.Add(prompt);
            commands.TryDequeue(out string? command);
            return GameEngineCliHarness.ToCommandSourceResult(command);
        }, feedback.Add);
        GameCliRunner runner = new GameCliRunner(source, source);

        MatchRunResult result = await runner.RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.DoesNotContain("use archelon", prompts[0]);
        Assert.DoesNotContain("use dilophosaurus", prompts[0]);
        Assert.Contains("use archelon <sourceID>", prompts[^1]);
        Assert.Contains("use dilophosaurus <sourceID> <targetID>", prompts[^1]);
        Assert.Equal(new[] { "Archelon was rejected.", "Dilophosaurus was rejected." }, feedback);
        Assert.Equal(4, archelon.GetCurrentDefense());
        Assert.True(target.HasCounter(Counters.Poison.Name));
        Assert.Equal(0, fixture.Active.GetCurrentBiomass());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CorythosaurusMovesAnHerbivoreWithoutUsingItsNormalMigration(bool alreadyMigrated)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = AddMappedDinosaur(fixture, "corythosaurus-effect");
        CardInstance herbivore = AddMappedDinosaur(fixture, "sinoceratops-effect", BiomeType.Wetlands);
        Assert.True(herbivore.AddTrait(Traits.Herbivore));
        Assert.True(fixture.Active.AddBiomass(1));

        BiomeType destination = BiomeType.Plains;
        if (alreadyMigrated)
        {
            Assert.True(game.MigrateCard(fixture.Active, herbivore, destination));
            GameTestSetup.CloseEmptyResponseWindow(game);
            destination = BiomeType.Scorched_Earth;
        }
        BiomeType previousBiome = herbivore.GetCurrentBiome();
        int biomassBeforeAbility = fixture.Active.GetCurrentBiomass();
        Assert.True(game.UseCorythosaurus(fixture.Active, source, herbivore, destination));
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.True(source.IsTapped());
        Assert.Equal(previousBiome, herbivore.GetCurrentBiome());
        Assert.True(game.PassPriority(fixture.Opponent));
        Assert.Equal(previousBiome, herbivore.GetCurrentBiome());
        Assert.True(game.PassPriority(fixture.Active));
        Assert.Equal(destination, herbivore.GetCurrentBiome());
        Assert.Equal(4, herbivore.GetCurrentAttack());
        Assert.Equal(biomassBeforeAbility, fixture.Active.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(source.UntapCard());
        Assert.False(game.UseCorythosaurus(fixture.Active, source, herbivore, previousBiome));
        Assert.False(source.IsTapped());

        if (alreadyMigrated)
        {
            Assert.True(fixture.Active.AddBiomass(1));
        }
        Assert.Equal(!alreadyMigrated, game.MigrateCard(fixture.Active, herbivore, previousBiome));
    }
    [Fact]
    public void CorythosaurusSkipsMigrationIfTheDestinationIsNoLongerAdjacent()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = AddMappedDinosaur(fixture, "corythosaurus-effect");
        CardInstance herbivore = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands, traits: new[] { Traits.Herbivore });
        Assert.True(game.UseCorythosaurus(fixture.Active, source, herbivore, BiomeType.Plains));

        Assert.True(game.Board.MigrateCardByEffect(herbivore, BiomeType.Tundra));
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.Equal(BiomeType.Tundra, herbivore.GetCurrentBiome());
        Assert.True(source.IsTapped());
        Assert.True(source.UntapCard());
        Assert.False(game.UseCorythosaurus(fixture.Active, source, herbivore, BiomeType.Wetlands));
    }
    [Fact]
    public void MaiasauraGrantsBothBenefitsToNearbyFriendlyHerbivoresUntilItsNextTurn()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = AddMappedDinosaur(fixture, "maiasaura-effect");
        Assert.True(source.AddTrait(Traits.Herbivore));
        CardInstance sameBiome = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, traits: new[] { Traits.Herbivore });
        CardInstance adjacent = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands, traits: new[] { Traits.Herbivore });
        CardInstance distant = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Tundra, traits: new[] { Traits.Herbivore });
        CardInstance opponent = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains, traits: new[] { Traits.Herbivore });
        CardInstance carnivore = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, traits: new[] { Traits.Carnivore });

        Assert.True(game.UseMaiasaura(fixture.Active, source, MaiasauraBenefit.KeenEyes));
        Assert.True(source.IsTapped());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.False(sameBiome.HasKeyword(Keywords.KeenEyes.Name));
        Assert.True(game.PassPriority(fixture.Opponent));
        Assert.False(sameBiome.HasKeyword(Keywords.KeenEyes.Name));
        Assert.True(game.PassPriority(fixture.Active));
        Assert.True(sameBiome.HasKeyword(Keywords.KeenEyes.Name));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.UseMaiasaura(fixture.Active, source, MaiasauraBenefit.Defense));
        Assert.True(source.UntapCard());
        Assert.True(game.UseMaiasaura(fixture.Active, source, MaiasauraBenefit.Defense));
        Assert.Equal(2, sameBiome.GetCurrentDefense());
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.All(new[] { sameBiome, adjacent }, card =>
        {
            Assert.True(card.HasKeyword(Keywords.KeenEyes.Name));
            Assert.Equal(3, card.GetCurrentDefense());
        });
        Assert.All(new[] { source, distant, opponent, carnivore }, card =>
        {
            Assert.False(card.HasKeyword(Keywords.KeenEyes.Name));
            Assert.Equal(2, card.GetCurrentDefense());
        });

        FinishTurnFromMain(game);
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(adjacent.HasKeyword(Keywords.KeenEyes.Name));
        Assert.Equal(3, adjacent.GetCurrentDefense());

        FinishTurnFromMain(game);
        Assert.Same(fixture.Active, game.GetActivePlayer());
        Assert.Equal(GameInstance.GamePhases.Untap, game.GetCurrentPhase);
        Assert.All(new[] { sameBiome, adjacent }, card =>
        {
            Assert.False(card.HasKeyword(Keywords.KeenEyes.Name));
            Assert.Equal(2, card.GetCurrentDefense());
        });
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MajungasaurusExilesToTarpitsOwnersExileAndGainsAttackUntilEndOfTurn(bool chooseOwnTarpits)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = AddMappedDinosaur(fixture, "majungasaurus-effect");
        Assert.True(source.ModifyCurrentHealth(-3, allowExceedingMax: false));
        CardInstance selected = GameEngineCliHarness.Dinosaur();
        CardInstance remaining = GameEngineCliHarness.Dinosaur();
        PlayerState tarpitsOwner = fixture.Opponent;
        if (chooseOwnTarpits)
        {
            tarpitsOwner = fixture.Active;
        }
        Assert.True(selected.SendToTarpits());
        Assert.True(remaining.SendToTarpits());
        Assert.True(fixture.Active.AddCardToTarpits(selected));
        Assert.True(fixture.Opponent.AddCardToTarpits(selected));
        Assert.False(game.UseMajungasaurus(fixture.Active, source, selected));
        PlayerState otherPlayer = fixture.Second;
        if (tarpitsOwner == fixture.Second)
        {
            otherPlayer = fixture.First;
        }
        Assert.True(otherPlayer.Tarpits.Remove(selected));
        Assert.True(tarpitsOwner.AddCardToTarpits(remaining));

        Assert.True(game.UseMajungasaurus(fixture.Active, source, selected));
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.True(tarpitsOwner.Tarpits.Contains(selected));
        Assert.Equal(2, source.GetCurrentHealth());
        Assert.Equal(3, source.GetCurrentAttack());
        Assert.True(game.PassPriority(fixture.Opponent));
        Assert.True(tarpitsOwner.Tarpits.Contains(selected));
        Assert.True(game.PassPriority(fixture.Active));
        Assert.Equal("exile", selected.GetCurrentZoneName());
        Assert.True(tarpitsOwner.Exile.Contains(selected));
        Assert.False(otherPlayer.Exile.Contains(selected));
        Assert.False(tarpitsOwner.Tarpits.Contains(selected));
        Assert.Equal(4, source.GetCurrentHealth());
        Assert.Equal(4, source.GetCurrentAttack());
        Assert.False(source.IsTapped());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.UseMajungasaurus(fixture.Active, source, remaining));
        Assert.True(tarpitsOwner.Tarpits.Contains(remaining));

        FinishTurnFromMain(game);
        Assert.Equal(3, source.GetCurrentAttack());
        Assert.Equal(4, source.GetCurrentHealth());
    }
    [Fact]
    public void MajungasaurusSkipsHealingAndAttackBonusIfTheSelectedCardLeavesTarpits()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = AddMappedDinosaur(fixture, "majungasaurus-effect");
        CardInstance selected = GameEngineCliHarness.Dinosaur();
        Assert.True(source.ModifyCurrentHealth(-3, allowExceedingMax: false));
        Assert.True(selected.SendToTarpits());
        Assert.True(fixture.Opponent.AddCardToTarpits(selected));
        Assert.True(game.UseMajungasaurus(fixture.Active, source, selected));

        Assert.True(fixture.Opponent.Tarpits.Remove(selected));
        Assert.True(selected.SendToHand());
        Assert.True(fixture.Opponent.Hand.Push(selected));
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(fixture.Opponent.Hand.Contains(selected));
        Assert.False(fixture.Opponent.Exile.Contains(selected));
        Assert.Equal(2, source.GetCurrentHealth());
        Assert.Equal(3, source.GetCurrentAttack());
    }
    [Fact]
    public async Task CliRoutesTheThreeNewCommandsThroughMainPhaseTiming()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance corythosaurus = AddMappedDinosaur(fixture, "corythosaurus-effect");
        CardInstance maiasaura = AddMappedDinosaur(fixture, "maiasaura-effect");
        CardInstance majungasaurus = AddMappedDinosaur(fixture, "majungasaurus-effect");
        CardInstance herbivore = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, traits: new[] { Traits.Herbivore });
        CardInstance remains = GameEngineCliHarness.Dinosaur();
        Assert.True(remains.SendToTarpits());
        Assert.True(fixture.Opponent.AddCardToTarpits(remains));
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));

        string move = $"use corythosaurus {corythosaurus.GetInstanceID()} {herbivore.GetInstanceID()} Wetlands";
        string grant = $"use maiasaura {maiasaura.GetInstanceID()} keen-eyes";
        string exile = $"use majungasaurus {majungasaurus.GetInstanceID()} {remains.GetInstanceID()}";
        using StringReader input = new StringReader(string.Join('\n', move, grant, exile, "pass", "pass", move, "pass", "pass", "pass", "pass", grant, "pass", "pass", "pass", "pass", exile, "pass", "pass", "pass", "pass"));
        using StringWriter output = new StringWriter();
        ConsolePlayerCommandSource source = new ConsolePlayerCommandSource(input, output);
        GameCliRunner runner = new GameCliRunner(source, source);

        MatchRunResult result = await runner.RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        string transcript = output.ToString();
        Assert.Contains("Corythosaurus was rejected.", transcript);
        Assert.Contains("Maiasaura was rejected.", transcript);
        Assert.Contains("Majungasaurus was rejected.", transcript);
        Assert.Contains("use corythosaurus <sourceID> <herbivoreID> <biome>", transcript);
        Assert.Contains("use maiasaura <sourceID> <keen-eyes|defense>", transcript);
        Assert.Contains("use majungasaurus <sourceID> <tarpitsDinosaurID>", transcript);
        Assert.Equal(BiomeType.Wetlands, herbivore.GetCurrentBiome());
        Assert.True(herbivore.HasKeyword(Keywords.KeenEyes.Name));
        Assert.True(fixture.Opponent.Exile.Contains(remains));
    }
    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 2)]
    public void OviraptorTransfersTheCurrentBonusUntilItsControllersNextTurn(int tarpitsCount, int bonus)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance oviraptor = AddOviraptor(fixture);
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        AddTarpitsCards(fixture.Active, tarpitsCount);

        Assert.Equal(2 + bonus, game.Board.GetEffectiveDefense(oviraptor));
        Assert.True(game.UseOviraptor(fixture.Active, oviraptor, target));
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.True(oviraptor.HasKeyword(Keywords.BoneCollector.Name));
        Assert.Equal(2, game.Board.GetEffectiveDefense(target));
        Assert.True(game.PassPriority(fixture.Opponent));
        Assert.Equal(2, game.Board.GetEffectiveDefense(target));
        AddTarpitsCards(fixture.Active, 2);
        Assert.Equal(3 + bonus, game.Board.GetEffectiveDefense(oviraptor));
        Assert.True(game.PassPriority(fixture.Active));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.UseOviraptor(fixture.Active, oviraptor, target));
        Assert.False(oviraptor.HasKeyword(Keywords.BoneCollector.Name));
        Assert.Equal(2, game.Board.GetEffectiveDefense(oviraptor));
        Assert.Equal(2 + bonus, game.Board.GetEffectiveDefense(target));

        FinishTurnFromMain(game);
        Assert.Same(fixture.Opponent, game.GetActivePlayer());
        Assert.Equal(2 + bonus, game.Board.GetEffectiveDefense(target));
        Assert.False(oviraptor.HasKeyword(Keywords.BoneCollector.Name));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        FinishTurnFromMain(game);

        Assert.Same(fixture.Active, game.GetActivePlayer());
        Assert.Equal(GameInstance.GamePhases.Untap, game.GetCurrentPhase);
        Assert.True(oviraptor.HasKeyword(Keywords.BoneCollector.Name));
        Assert.Equal(3 + bonus, game.Board.GetEffectiveDefense(oviraptor));
        Assert.Equal(2, game.Board.GetEffectiveDefense(target));
    }
    [Fact]
    public void LeavingPlayClearsOnlyThatOviraptorsTransfer()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance firstOviraptor = AddOviraptor(fixture);
        CardInstance secondOviraptor = AddOviraptor(fixture);
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        AddTarpitsCards(fixture.Active, 4);
        Assert.True(target.AddTemporaryStatModifier(TemporaryStat.Defense, 1, game.GetTurnCount, TemporaryStatModifierDuration.EndOfTurn, game.GetTurnCount));
        Assert.True(game.UseOviraptor(fixture.Active, firstOviraptor, target));
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.UseOviraptor(fixture.Active, secondOviraptor, target));
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(7, game.Board.GetEffectiveDefense(target));

        Assert.True(game.Board.SendCardToTarpits(firstOviraptor));

        Assert.True(firstOviraptor.HasKeyword(Keywords.BoneCollector.Name));
        Assert.Equal(5, game.Board.GetEffectiveDefense(target));
        Assert.True(game.Board.RemoveCardFromBoard(secondOviraptor));
        Assert.Equal(3, game.Board.GetEffectiveDefense(target));
    }
    [Fact]
    public void OviraptorRequiresAnotherFriendlyDinosaurInTheSameBiomeAndAnOpenMainPhase()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance oviraptor = AddOviraptor(fixture);
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance otherBiome = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands);
        CardInstance enemy = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        AddTarpitsCards(fixture.Active, 2);

        Assert.False(game.UseOviraptor(fixture.Active, oviraptor, oviraptor));
        Assert.False(game.UseOviraptor(fixture.Active, oviraptor, otherBiome));
        Assert.False(game.UseOviraptor(fixture.Active, oviraptor, enemy));
        Assert.True(game.OpenResponseWindow(fixture.Active));
        Assert.False(game.UseOviraptor(fixture.Active, oviraptor, target));
        Assert.Equal(3, game.Board.GetEffectiveDefense(oviraptor));
        Assert.Equal(2, game.Board.GetEffectiveDefense(target));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.UseOviraptor(fixture.Active, oviraptor, target));
    }
    [Fact]
    public async Task CliOviraptorTransfersDefenseToFriendlyDinosaurInTheSameBiome()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance oviraptor = AddOviraptor(fixture);
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        AddTarpitsCards(fixture.Active, 2);

        string output = await RunCommandsAsync(fixture, $"use oviraptor {oviraptor.GetInstanceID()} {target.GetInstanceID()}", "pass", "pass", "pass", "pass");

        Assert.Contains("use oviraptor <sourceID> <targetID>, use repair", output);
        Assert.DoesNotContain("Oviraptor was rejected.", output);
        Assert.False(oviraptor.HasKeyword(Keywords.BoneCollector.Name));
        Assert.Equal(2, fixture.Game.Board.GetEffectiveDefense(oviraptor));
        Assert.Equal(3, fixture.Game.Board.GetEffectiveDefense(target));
    }
    [Theory]
    [InlineData("use oviraptor")]
    [InlineData("use oviraptor {0}")]
    [InlineData("use oviraptor invalid {1}")]
    [InlineData("use oviraptor {0} invalid")]
    public async Task CliOviraptorPrintsUsageForMalformedOrMissingIDs(string commandFormat)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance oviraptor = AddOviraptor(fixture);
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        AddTarpitsCards(fixture.Active, 2);

        string command = string.Format(commandFormat, oviraptor.GetInstanceID(), target.GetInstanceID());
        string output = await RunCommandsAsync(fixture, command);

        Assert.Contains("Usage: use oviraptor <sourceID> <targetID>", output);
        Assert.True(oviraptor.HasKeyword(Keywords.BoneCollector.Name));
        Assert.Equal(2, fixture.Game.Board.GetEffectiveDefense(target));
    }
    [Fact]
    public async Task CliOviraptorRejectsOpponentAndOtherBiomeTargets()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance oviraptor = AddOviraptor(fixture);
        CardInstance opponent = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance otherBiome = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands);
        AddTarpitsCards(fixture.Active, 2);

        string output = await RunCommandsAsync(fixture, $"use oviraptor {oviraptor.GetInstanceID()} {opponent.GetInstanceID()}", $"use oviraptor {oviraptor.GetInstanceID()} {otherBiome.GetInstanceID()}");

        Assert.Contains("Oviraptor requires another one of your Dinosaurs in play as the target.", output);
        Assert.Contains("Oviraptor was rejected.", output);
        Assert.True(oviraptor.HasKeyword(Keywords.BoneCollector.Name));
        Assert.Equal(2, fixture.Game.Board.GetEffectiveDefense(opponent));
        Assert.Equal(2, fixture.Game.Board.GetEffectiveDefense(otherBiome));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TypedMajungasaurusLooksUpSelectedCardInEitherTarpits(bool useOwnTarpits)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = AddMappedDinosaur(fixture, "majungasaurus-effect");
        CardInstance remains = GameEngineCliHarness.Dinosaur();
        PlayerState owner = fixture.Opponent;
        if (useOwnTarpits)
        {
            owner = fixture.Active;
        }
        Assert.True(remains.SendToTarpits());
        Assert.True(owner.AddCardToTarpits(remains));
        AgentAction action = new AgentAction
        {
            Type = AgentActionKind.UseActivatedAbility,
            ActivatedAbility = AgentActivatedAbilityKind.Majungasaurus,
            CardInstanceId = source.GetInstanceID(),
            SelectedCardInstanceId = remains.GetInstanceID()
        };

        Assert.False(game.SubmitAgentAction(fixture.Active, action with { SelectedCardInstanceId = null }));
        Assert.True(owner.Tarpits.Contains(remains));
        Assert.True(game.SubmitAgentAction(fixture.Active, action));
        Assert.Equal(remains.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).TargetInstanceId);
        Assert.True(owner.Tarpits.Contains(remains));
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.True(owner.Exile.Contains(remains));
        Assert.False(owner.Tarpits.Contains(remains));
        Assert.Equal(4, source.GetCurrentAttack());
    }
    private static async Task<string> RunCommandsAsync(CliGame fixture, params string[] commands)
    {
        using StringReader input = new StringReader(string.Join('\n', commands));
        using StringWriter output = new StringWriter();
        ConsolePlayerCommandSource source = new ConsolePlayerCommandSource(input, output);
        GameCliRunner runner = new GameCliRunner(source, source);
        MatchRunResult result = await runner.RunAsync(fixture.Game, fixture.First, fixture.Second);
        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        return output.ToString();
    }
    private static CardInstance AddOviraptor(CliGame fixture)
    {
        CardInstance oviraptor = AddMappedDinosaur(fixture, "oviraptor-effect");
        Assert.True(oviraptor.AddKeyword(Keywords.BoneCollector.Name, 1));
        return oviraptor;
    }
    private static void AddTarpitsCards(PlayerState player, int count)
    {
        for (int index = 0; index < count; index++)
        {
            CardInstance card = GameEngineCliHarness.Dinosaur();
            Assert.True(card.SendToTarpits());
            Assert.True(player.AddCardToTarpits(card));
        }
    }
    private static CardInstance AddMappedDinosaur(CliGame fixture, string abilityKey, BiomeType biome = BiomeType.Plains)
    {
        long instanceID = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData(abilityKey, TestCardIDs.FromInt((int)instanceID), 0, 5, 3, 2, 2, -1, abilityKey, (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType> { Keywords.Haste })
        {
            AbilityKeys = new[] { abilityKey }
        };
        CardInstance card = new CardInstance(data, instanceID);
        Assert.True(fixture.Game.Board.AddCardToBoard(fixture.Active, card, biome, fixture.Game.GetTurnCount));
        return card;
    }
    private static void FinishTurnFromMain(GameInstance game)
    {
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(game.GetActivePlayer()!, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
    }
}
