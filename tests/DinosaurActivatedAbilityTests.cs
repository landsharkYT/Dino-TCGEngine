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
        Assert.False(game.UseArchelon(fixture.Active, archelon));
        Assert.Equal(4, archelon.GetCurrentDefense());
        Assert.False(archelon.IsTapped());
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
        Assert.True(source.IsTapped());
        Assert.Equal(2, Assert.Single(target.GetCurrentCounters()).Amount);
        Assert.False(game.UseDilophosaurus(fixture.Active, source, target));
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());

        Assert.True(source.UntapCard());
        Assert.True(game.UseDilophosaurus(fixture.Active, source, target));
        Assert.Equal(0, fixture.Active.GetCurrentBiomass());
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
        Assert.False(immune.HasCounter(Counters.Poison.Name));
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
        Queue<string> commands = new Queue<string>(new[] { useArchelon, useDilophosaurus, "pass", "pass", useArchelon, useDilophosaurus });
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
            destination = BiomeType.Scorched_Earth;
        }
        BiomeType previousBiome = herbivore.GetCurrentBiome();
        int biomassBeforeAbility = fixture.Active.GetCurrentBiomass();
        Assert.True(game.UseCorythosaurus(fixture.Active, source, herbivore, destination));
        Assert.Equal(destination, herbivore.GetCurrentBiome());
        Assert.Equal(4, herbivore.GetCurrentAttack());
        Assert.Equal(biomassBeforeAbility, fixture.Active.GetCurrentBiomass());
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
        Assert.False(game.UseMaiasaura(fixture.Active, source, MaiasauraBenefit.Defense));
        Assert.True(source.UntapCard());
        Assert.True(game.UseMaiasaura(fixture.Active, source, MaiasauraBenefit.Defense));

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
        Assert.Equal("exile", selected.GetCurrentZoneName());
        Assert.True(tarpitsOwner.Exile.Contains(selected));
        Assert.False(otherPlayer.Exile.Contains(selected));
        Assert.False(tarpitsOwner.Tarpits.Contains(selected));
        Assert.Equal(4, source.GetCurrentHealth());
        Assert.Equal(4, source.GetCurrentAttack());
        Assert.False(source.IsTapped());
        Assert.False(game.UseMajungasaurus(fixture.Active, source, remaining));
        Assert.True(tarpitsOwner.Tarpits.Contains(remaining));

        FinishTurnFromMain(game);
        Assert.Equal(3, source.GetCurrentAttack());
        Assert.Equal(4, source.GetCurrentHealth());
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
        using StringReader input = new StringReader(string.Join('\n', move, grant, exile, "pass", "pass", move, grant, exile));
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
    private static CardInstance AddMappedDinosaur(CliGame fixture, string abilityKey, BiomeType biome = BiomeType.Plains)
    {
        long instanceID = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData(abilityKey, TestCardIDs.FromInt((int)instanceID), 0, 5, 3, 2, 2, -1, abilityKey, (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType> { Keywords.Haste })
        {
            AbilityKeys = new[] { abilityKey }
        };
        CardInstance card = new CardInstance(data, instanceID);
        Assert.True(fixture.Game.Board.AddCardToBoard(fixture.Active, card, biome));
        return card;
    }
    private static void FinishTurnFromMain(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.True(game.DeclareAttackers(game.GetActivePlayer()!, new List<CardInstance>()));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
    }
}
