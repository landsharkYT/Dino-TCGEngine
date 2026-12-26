using Xunit;

public sealed class DesperateMigrationTests
{
    [Fact]
    public void MappingCreatesEffectWithMigrationChoices()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateInstant(193001);
        CardInstance dinosaur = CreateDinosaur(193002);
        IReadOnlyList<DinosaurMigrationChoice> choices =
            new[] { new DinosaurMigrationChoice(dinosaur, BiomeType.Wetlands) };

        Assert.True(factory.TryCreate(
            instant,
            controller,
            null,
            null,
            null,
            choices,
            out InstantEffect? effect));

        DesperateMigrationInstantEffect migration =
            Assert.IsType<DesperateMigrationInstantEffect>(effect);
        Assert.Same(instant, migration.InstantCard);
        Assert.Same(controller, migration.Controller);

        Assert.False(factory.TryCreate(
            instant,
            controller,
            null,
            null,
            null,
            null,
            out InstantEffect? missingChoicesEffect));
        Assert.Null(missingChoicesEffect);
    }

    [Fact]
    public void OneControlledDinosaurMovesWhenInstantResolvesAndOnlyInstantCostIsPaid()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, 193010, BiomeType.Wetlands);
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            migrationChoices: new[]
            {
                new DinosaurMigrationChoice(dinosaur, BiomeType.Tundra)
            }));

        Assert.Equal(BiomeType.Wetlands, dinosaur.GetCurrentBiome());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore - 2, scenario.Active.GetCurrentBiomass());

        Resolve(scenario);

        Assert.Equal(BiomeType.Tundra, dinosaur.GetCurrentBiome());
        Assert.Equal(biomassBefore - 2, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }
    [Fact]
    public void TwoControlledDinosaursMoveToTheirIndividuallySelectedBiomes()
    {
        Scenario scenario = ReadyScenario();
        CardInstance tundraDinosaur = CreateDinosaur(193020, abilityKeys: new[] { "sinoceratops-effect" });
        CardInstance scorchedDinosaur = CreateDinosaur(193021, abilityKeys: new[] { "sinoceratops-effect" });
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Active, tundraDinosaur, BiomeType.Wetlands));
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Active, scorchedDinosaur, BiomeType.Plains));

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, migrationChoices: new[]
        {
            new DinosaurMigrationChoice(tundraDinosaur, BiomeType.Tundra),
            new DinosaurMigrationChoice(scorchedDinosaur, BiomeType.Scorched_Earth)
        }));

        Resolve(scenario);

        Assert.Equal(BiomeType.Tundra, tundraDinosaur.GetCurrentBiome());
        Assert.Equal(BiomeType.Scorched_Earth, scorchedDinosaur.GetCurrentBiome());
        Assert.Equal(3, tundraDinosaur.GetCurrentAttack());
        Assert.Equal(3, scorchedDinosaur.GetCurrentAttack());
    }
    [Fact]
    public void EmptyChoiceListResolvesWithoutMovingAnyDinosaur()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, 193030, BiomeType.Wetlands);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            migrationChoices: Array.Empty<DinosaurMigrationChoice>()));

        Resolve(scenario);

        Assert.Equal(BiomeType.Wetlands, dinosaur.GetCurrentBiome());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void MoreThanTwoChoicesAreRejectedBeforePaymentOrMovement()
    {
        Scenario scenario = ReadyScenario();
        CardInstance first = AddDinosaur(scenario, 193040, BiomeType.Tundra);
        CardInstance second = AddDinosaur(scenario, 193041, BiomeType.Tundra);
        CardInstance third = AddDinosaur(scenario, 193042, BiomeType.Tundra);
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        AssertRejected(scenario, new[]
        {
            new DinosaurMigrationChoice(first, BiomeType.Wetlands),
            new DinosaurMigrationChoice(second, BiomeType.Wetlands),
            new DinosaurMigrationChoice(third, BiomeType.Wetlands)
        });

        Assert.Equal(BiomeType.Tundra, first.GetCurrentBiome());
        Assert.Equal(BiomeType.Tundra, second.GetCurrentBiome());
        Assert.Equal(BiomeType.Tundra, third.GetCurrentBiome());
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void DuplicateDinosaurChoicesAreRejectedBeforePaymentOrMovement()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, 193050, BiomeType.Wetlands);

        AssertRejected(scenario, new[]
        {
            new DinosaurMigrationChoice(dinosaur, BiomeType.Tundra),
            new DinosaurMigrationChoice(dinosaur, BiomeType.Plains)
        });

        Assert.Equal(BiomeType.Wetlands, dinosaur.GetCurrentBiome());
    }

    [Fact]
    public void OpponentDinosaurIsRejectedBeforePaymentOrMovement()
    {
        Scenario scenario = ReadyScenario();
        CardInstance opponentDinosaur = AddDinosaur(
            scenario,
            scenario.Opponent,
            193060,
            BiomeType.Wetlands);

        AssertRejected(scenario, new[]
        {
            new DinosaurMigrationChoice(opponentDinosaur, BiomeType.Tundra)
        });
        Assert.Equal(BiomeType.Wetlands, opponentDinosaur.GetCurrentBiome());
    }

    [Fact]
    public void NonDinosaurDeadAndOffBoardCardsAreRejectedBeforePayment()
    {
        Scenario scenario = ReadyScenario();

        CardInstance nonDinosaur = CreateNonDinosaur(193070);
        AssertRejected(scenario, new[]
        {
            new DinosaurMigrationChoice(nonDinosaur, BiomeType.Wetlands)
        });

        CardInstance dead = AddDinosaur(scenario, 193071, BiomeType.Wetlands);
        Assert.True(dead.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        AssertRejected(scenario, new[]
        {
            new DinosaurMigrationChoice(dead, BiomeType.Tundra)
        });

        CardInstance leftPlay = AddDinosaur(scenario, 193072, BiomeType.Wetlands);
        Assert.True(scenario.Game.Board.SendCardToTarpits(leftPlay));
        AssertRejected(scenario, new[]
        {
            new DinosaurMigrationChoice(leftPlay, BiomeType.Tundra)
        });

        Assert.Equal(CardZones.Tarpits, leftPlay.GetCurrentZoneName());
    }

    [Fact]
    public void NonAdjacentAndNoneDestinationsAreRejectedBeforePayment()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, 193080, BiomeType.Tundra);

        AssertRejected(scenario, new[]
        {
            new DinosaurMigrationChoice(dinosaur, BiomeType.Plains)
        });
        Assert.Equal(BiomeType.Tundra, dinosaur.GetCurrentBiome());

        AssertRejected(scenario, new[]
        {
            new DinosaurMigrationChoice(dinosaur, BiomeType.None)
        });
        Assert.Equal(BiomeType.Tundra, dinosaur.GetCurrentBiome());
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void MigrationListRejectsUnrelatedTargetCardOrBiome(
        bool supplyTarget,
        bool supplySelectedCard,
        bool supplySelectedBiome)
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, 193090, BiomeType.Wetlands);
        CardInstance unrelated = CreateDinosaur(193091);
        Assert.True(unrelated.SendToHand());
        Assert.True(scenario.Active.Hand.Push(unrelated));
        IReadOnlyList<DinosaurMigrationChoice> choices =
            new[] { new DinosaurMigrationChoice(dinosaur, BiomeType.Tundra) };

        int biomassBefore = scenario.Active.GetCurrentBiomass();
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target: supplyTarget ? dinosaur : null,
            selectedCard: supplySelectedCard ? unrelated : null,
            selectedBiome: supplySelectedBiome ? BiomeType.Plains : null,
            migrationChoices: choices));

        AssertRejectedState(scenario, biomassBefore);
        Assert.Equal(BiomeType.Wetlands, dinosaur.GetCurrentBiome());
        Assert.Equal(CardZones.Hand, unrelated.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(unrelated));
    }

    [Fact]
    public void DinosaurLeavingPlayWhileInstantIsPendingDoesNotMoveAgain()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, 193100, BiomeType.Wetlands);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            migrationChoices: new[]
            {
                new DinosaurMigrationChoice(dinosaur, BiomeType.Tundra)
            }));
        Assert.True(scenario.Game.Board.SendCardToTarpits(dinosaur));

        Resolve(scenario);

        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void OneInvalidPendingChoiceDoesNotPreventOtherDinosaurFromMoving()
    {
        Scenario scenario = ReadyScenario();
        CardInstance removed = AddDinosaur(scenario, 193110, BiomeType.Wetlands);
        CardInstance remaining = AddDinosaur(scenario, 193111, BiomeType.Plains);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            migrationChoices: new[]
            {
                new DinosaurMigrationChoice(removed, BiomeType.Tundra),
                new DinosaurMigrationChoice(remaining, BiomeType.Scorched_Earth)
            }));
        Assert.True(scenario.Game.Board.SendCardToTarpits(removed));

        Resolve(scenario);

        Assert.Equal(CardZones.Tarpits, removed.GetCurrentZoneName());
        Assert.Equal(BiomeType.Scorched_Earth, remaining.GetCurrentBiome());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void EffectGrantedMigrationIgnoresNormalMigrationLimit()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, 193120, BiomeType.Wetlands);
        Assert.True(dinosaur.Migrate(BiomeType.Tundra));

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            migrationChoices: new[]
            {
                new DinosaurMigrationChoice(dinosaur, BiomeType.Wetlands)
            }));

        Resolve(scenario);

        Assert.Equal(BiomeType.Wetlands, dinosaur.GetCurrentBiome());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void MigrationOutOfWetlandsActivatesAquaticAmbush()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = CreateDinosaur(
            193130,
            new[] { Keywords.AquaticAmbush });
        Assert.True(scenario.Game.Board.AddCardToBoard(
            scenario.Active,
            dinosaur,
            BiomeType.Wetlands));
        Assert.False(dinosaur.HasAquaticAmbush());

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            migrationChoices: new[]
            {
                new DinosaurMigrationChoice(dinosaur, BiomeType.Plains)
            }));

        Assert.False(dinosaur.HasAquaticAmbush());
        Resolve(scenario);

        Assert.Equal(BiomeType.Plains, dinosaur.GetCurrentBiome());
        Assert.True(dinosaur.HasAquaticAmbush());
    }

    private static void AssertRejected(
        Scenario scenario,
        IReadOnlyList<DinosaurMigrationChoice> choices)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        if (!scenario.Game.IsResponseWindowOpen())
        {
            Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        }

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            migrationChoices: choices));

        AssertRejectedState(scenario, biomassBefore);
    }

    private static void AssertRejectedState(Scenario scenario, int biomassBefore)
    {
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    private static void Resolve(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static Scenario ReadyScenario()
    {
        PlayerState first = new PlayerState(CreateDeck(193500));
        PlayerState second = new PlayerState(CreateDeck(193600));
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);

        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        CardInstance instant = CreateInstant(193700);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(6));
        return new Scenario(game, active, opponent, instant);
    }

    private static CardInstance AddDinosaur(
        Scenario scenario,
        long instanceId,
        BiomeType biome)
    {
        return AddDinosaur(scenario, scenario.Active, instanceId, biome);
    }

    private static CardInstance AddDinosaur(
        Scenario scenario,
        PlayerState controller,
        long instanceId,
        BiomeType biome)
    {
        CardInstance dinosaur = CreateDinosaur(instanceId);
        Assert.True(scenario.Game.Board.AddCardToBoard(controller, dinosaur, biome));
        return dinosaur;
    }

    private static Deck CreateDeck(int firstInstanceId)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstInstanceId + index)));
        }
        return deck;
    }

    private static CardInstance CreateInstant(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Desperate Migration",
            TestCardIDs.FromInt((int)instanceId),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { "desperate-migration-effect" }
        };
        return new CardInstance(data, instanceId);
    }
    private static CardInstance CreateDinosaur(long instanceId, IEnumerable<KeywordType>? keywords = null, string[]? abilityKeys = null)
    {
        DinoCardData data = new DinoCardData("Desperate Migration Dinosaur", TestCardIDs.FromInt((int)instanceId), 0, 5, 2, 1, 2, -1, "desperate-migration-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), keywords?.ToList() ?? new List<KeywordType>())
        {
            AbilityKeys = abilityKeys ?? Array.Empty<string>()
        };
        return new CardInstance(data, instanceId);
    }
    private static CardInstance CreateNonDinosaur(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Not a Dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Adaptation);
        return new CardInstance(data, instanceId);
    }

    private sealed record Scenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Instant);
}
