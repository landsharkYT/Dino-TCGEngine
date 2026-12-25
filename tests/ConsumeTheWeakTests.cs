using Xunit;

public sealed class ConsumeTheWeakTests
{
    [Fact]
    public void ConsumeTheWeakAcceptsFriendlyLivingSacrificeAndTarget()
    {
        Scenario scenario = ReadyScenario();
        Damage(scenario.Target, 2);

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        AssertSacrificeWasRemoved(scenario);
    }

    [Fact]
    public void ConsumeTheWeakRejectsMissingTargetBeforePayment()
    {
        Scenario scenario = ReadyScenario();
        AssertRejected(scenario, target: null, sacrifice: scenario.Sacrifice);
    }

    [Fact]
    public void ConsumeTheWeakRejectsMissingSacrificeBeforePayment()
    {
        Scenario scenario = ReadyScenario();
        AssertRejected(scenario, scenario.Target, sacrifice: null);
    }

    [Fact]
    public void ConsumeTheWeakRejectsSameTargetAndSacrifice()
    {
        Scenario scenario = ReadyScenario();

        AssertRejected(scenario, scenario.Target, scenario.Target);

        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(scenario.Target));
    }

    [Fact]
    public void ConsumeTheWeakRejectsNonDinosaurSacrifice()
    {
        Scenario scenario = ReadyScenario();
        CardInstance nonDinosaur = CreateNonDinosaur(960001);

        AssertRejected(scenario, scenario.Target, nonDinosaur);
    }

    [Fact]
    public void ConsumeTheWeakRejectsSacrificeOutsideOwnBoard()
    {
        Scenario scenario = ReadyScenario();

        CardInstance offBoard = CreateDinosaur(960002);
        CardInstance inHand = CreateDinosaur(960003);
        PutInHand(scenario.Active, inHand);
        CardInstance inTarpits = CreateDinosaur(960004);
        PutInTarpits(scenario.Active, inTarpits);

        AssertRejected(scenario, scenario.Target, offBoard);
        AssertRejected(scenario, scenario.Target, inHand);
        AssertRejected(scenario, scenario.Target, inTarpits);
    }

    [Fact]
    public void ConsumeTheWeakRejectsOpponentsDinosaurAsSacrifice()
    {
        Scenario scenario = ReadyScenario(sacrificeIsOpponent: true);

        AssertRejected(scenario, scenario.Target, scenario.Sacrifice);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void ConsumeTheWeakRejectsSacrificeAtZeroOrBelow(int damage)
    {
        Scenario scenario = ReadyScenario();
        Damage(scenario.Sacrifice, damage);
        Assert.True(scenario.Sacrifice.GetCurrentHealth() <= 0);

        AssertRejected(scenario, scenario.Target, scenario.Sacrifice);
    }

    [Fact]
    public void ConsumeTheWeakRejectsInvalidTargetsBeforePayment()
    {
        Scenario nonDinosaurTarget = ReadyScenario();
        CardInstance nonDinosaur = CreateNonDinosaur(960005);
        AssertRejected(
            nonDinosaurTarget,
            nonDinosaur,
            nonDinosaurTarget.Sacrifice);

        Scenario offBoardTarget = ReadyScenario();
        CardInstance offBoard = CreateDinosaur(960006);
        AssertRejected(
            offBoardTarget,
            offBoard,
            offBoardTarget.Sacrifice);

        Scenario deadTarget = ReadyScenario();
        Damage(deadTarget.Target, deadTarget.Target.GetMaxHealth());
        AssertRejected(
            deadTarget,
            deadTarget.Target,
            deadTarget.Sacrifice);

        Scenario camoTarget = ReadyScenario(targetIsOpponent: true);
        Assert.True(camoTarget.Target.AddKeyword(Keywords.Camo.Name, 1));
        AssertRejected(
            camoTarget,
            camoTarget.Target,
            camoTarget.Sacrifice);
    }

    [Fact]
    public void ConsumeTheWeakSacrificesAndHealsBySacrificeMaximumHealth()
    {
        Scenario scenario = ReadyScenario();
        Damage(scenario.Target, 4);
        Damage(scenario.Sacrifice, 4);
        Assert.Equal(1, scenario.Target.GetCurrentHealth());
        Assert.Equal(1, scenario.Sacrifice.GetCurrentHealth());

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Sacrifice.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        AssertSacrificeWasRemoved(scenario);
    }

    [Fact]
    public void ConsumeTheWeakHealingCannotExceedTargetMaximumHealth()
    {
        Scenario scenario = ReadyScenario();
        Damage(scenario.Target, 1);

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        AssertSacrificeWasRemoved(scenario);
    }

    [Fact]
    public void ConsumeTheWeakSacrificesEvenWhenTargetIsAlreadyAtMaximumHealth()
    {
        Scenario scenario = ReadyScenario();
        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        AssertSacrificeWasRemoved(scenario);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConsumeTheWeakCanHealFriendlyOrOpposingNonCamoTarget(
        bool targetIsOpponent)
    {
        Scenario scenario = ReadyScenario(targetIsOpponent: targetIsOpponent);
        Damage(scenario.Target, 2);

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        AssertSacrificeWasRemoved(scenario);
    }

    [Fact]
    public void ConsumeTheWeakPaysInstantCostOnceAndMovesInstantToTarpits()
    {
        Scenario scenario = ReadyScenario(biomass: 7);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target,
            scenario.Sacrifice));

        Assert.Equal(5, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(CardZones.InPlay, scenario.Sacrifice.GetCurrentZoneName());
        Assert.True(scenario.Game.Board.IsCardInPlay(scenario.Sacrifice));

        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.Equal(5, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(CardZones.InPlay, scenario.Sacrifice.GetCurrentZoneName());

        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.Equal(5, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, scenario.Sacrifice.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Single(scenario.Active.Tarpits.GetCards(),
            card => card == scenario.Sacrifice);
        Assert.Single(scenario.Active.Tarpits.GetCards(),
            card => card == scenario.Instant);
    }

    [Fact]
    public void ConsumeTheWeakRemovesSacrificeFromBoardAndClearsController()
    {
        Scenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        AssertSacrificeWasRemoved(scenario);
        Assert.Null(scenario.Game.Board.GetController(scenario.Sacrifice));
        Assert.False(scenario.Game.Board.IsCardInPlay(scenario.Sacrifice));
    }

    [Fact]
    public void ConsumeTheWeakDoesNothingIfTargetLeavesPlayWhilePending()
    {
        Scenario scenario = ReadyScenario();
        Damage(scenario.Target, 2);
        PlayWithoutResolving(scenario);

        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));
        ResolvePlayed(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.InPlay, scenario.Sacrifice.GetCurrentZoneName());
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(scenario.Sacrifice));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void ConsumeTheWeakDoesNothingIfTargetDiesWhilePending()
    {
        Scenario scenario = ReadyScenario();
        Damage(scenario.Target, 2);
        PlayWithoutResolving(scenario);

        Damage(scenario.Target, scenario.Target.GetMaxHealth());
        Assert.True(scenario.Target.GetCurrentHealth() <= 0);
        ResolvePlayed(scenario);

        Assert.True(scenario.Target.GetCurrentHealth() <= 0);
        Assert.Equal(CardZones.InPlay, scenario.Sacrifice.GetCurrentZoneName());
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(scenario.Sacrifice));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void ConsumeTheWeakDoesNothingIfSacrificeLeavesPlayWhilePending()
    {
        Scenario scenario = ReadyScenario();
        Damage(scenario.Target, 2);
        int targetHealthBefore = scenario.Target.GetCurrentHealth();
        PlayWithoutResolving(scenario);

        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Sacrifice));
        ResolvePlayed(scenario);

        Assert.Equal(targetHealthBefore, scenario.Target.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, scenario.Sacrifice.GetCurrentZoneName());
        Assert.Single(scenario.Active.Tarpits.GetCards(),
            card => card == scenario.Sacrifice);
        Assert.Null(scenario.Game.Board.GetController(scenario.Sacrifice));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void ConsumeTheWeakDoesNothingIfSacrificeChangesControllerWhilePending()
    {
        Scenario scenario = ReadyScenario();
        Damage(scenario.Target, 2);
        int targetHealthBefore = scenario.Target.GetCurrentHealth();
        PlayWithoutResolving(scenario);

        scenario.Game.Board.SetController(scenario.Sacrifice, scenario.Opponent);
        ResolvePlayed(scenario);

        Assert.Equal(targetHealthBefore, scenario.Target.GetCurrentHealth());
        Assert.Equal(CardZones.InPlay, scenario.Sacrifice.GetCurrentZoneName());
        Assert.Same(scenario.Opponent, scenario.Game.Board.GetController(scenario.Sacrifice));
        Assert.True(scenario.Game.Board.IsCardInPlay(scenario.Sacrifice));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public async Task ConsumeTheWeakConcurrentPriorityPassesResolveOnlyOnce()
    {
        Scenario scenario = ReadyScenario(biomass: 7);
        Damage(scenario.Target, 2);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target,
            scenario.Sacrifice));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        bool[] finalPasses = await Task.WhenAll(
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)),
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)));

        Assert.True(finalPasses.Count(result => result) <= 1);
        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, scenario.Sacrifice.GetCurrentZoneName());
        Assert.Single(scenario.Active.Tarpits.GetCards(),
            card => card == scenario.Sacrifice);
        Assert.Equal(5, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.PassPriority(scenario.Active));
        Assert.Equal(CardZones.Tarpits, scenario.Sacrifice.GetCurrentZoneName());
        Assert.Equal(5, scenario.Active.GetCurrentBiomass());
    }

    private static void AssertRejected(
        Scenario scenario,
        CardInstance? target,
        CardInstance? sacrifice)
    {
        if (!scenario.Game.IsResponseWindowOpen())
        {
            Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        }

        int biomassBefore = scenario.Active.GetCurrentBiomass();
        string instantZoneBefore = scenario.Instant.GetCurrentZoneName();
        int? targetHealthBefore = target?.GetCurrentHealth();
        string? targetZoneBefore = target?.GetCurrentZoneName();
        PlayerState? targetControllerBefore = target == null
            ? null
            : scenario.Game.Board.GetController(target);
        int? sacrificeHealthBefore = sacrifice?.GetCurrentHealth();
        string? sacrificeZoneBefore = sacrifice?.GetCurrentZoneName();
        PlayerState? sacrificeControllerBefore = sacrifice == null
            ? null
            : scenario.Game.Board.GetController(sacrifice);
        bool sacrificeInPlayBefore = sacrifice != null &&
            scenario.Game.Board.IsCardInPlay(sacrifice);
        bool responseOpenBefore = scenario.Game.IsResponseWindowOpen();
        PlayerState? priorityBefore = scenario.Game.GetPriorityPlayer();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target,
            sacrifice));

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(instantZoneBefore, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(targetHealthBefore, target?.GetCurrentHealth());
        Assert.Equal(targetZoneBefore, target?.GetCurrentZoneName());
        Assert.Same(targetControllerBefore,
            target == null ? null : scenario.Game.Board.GetController(target));
        Assert.Equal(sacrificeHealthBefore, sacrifice?.GetCurrentHealth());
        Assert.Equal(sacrificeZoneBefore, sacrifice?.GetCurrentZoneName());
        Assert.Same(sacrificeControllerBefore,
            sacrifice == null ? null : scenario.Game.Board.GetController(sacrifice));
        Assert.Equal(
            sacrificeInPlayBefore,
            sacrifice != null && scenario.Game.Board.IsCardInPlay(sacrifice));
        Assert.Equal(responseOpenBefore, scenario.Game.IsResponseWindowOpen());
        Assert.Same(priorityBefore, scenario.Game.GetPriorityPlayer());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    private static void PlayAndResolve(Scenario scenario)
    {
        PlayWithoutResolving(scenario);
        ResolvePlayed(scenario);
    }

    private static void PlayWithoutResolving(Scenario scenario)
    {
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target,
            scenario.Sacrifice));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
    }

    private static void ResolvePlayed(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static void AssertSacrificeWasRemoved(Scenario scenario)
    {
        Assert.Equal(CardZones.Tarpits, scenario.Sacrifice.GetCurrentZoneName());
        Assert.False(scenario.Game.Board.IsCardInPlay(scenario.Sacrifice));
        Assert.Null(scenario.Game.Board.GetController(scenario.Sacrifice));
        Assert.Single(scenario.Active.Tarpits.GetCards(),
            card => card == scenario.Sacrifice);
    }

    private static void Damage(CardInstance card, int amount)
    {
        Assert.True(card.ModifyCurrentHealthWithoutDeathResolution(-amount, false));
    }

    private static void PutInHand(PlayerState player, CardInstance card)
    {
        Assert.True(card.SendToHand());
        Assert.True(player.Hand.Push(card));
    }

    private static void PutInTarpits(PlayerState player, CardInstance card)
    {
        Assert.True(card.SendToTarpits());
        Assert.True(player.Tarpits.Push(card));
    }

    private static Scenario ReadyScenario(
        bool targetIsOpponent = false,
        bool sacrificeIsOpponent = false,
        int biomass = 5)
    {
        PlayerState first = new PlayerState(CreateDeck(961000));
        PlayerState second = new PlayerState(CreateDeck(962000));
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        PlayerState targetController = targetIsOpponent ? opponent : active;
        PlayerState sacrificeController = sacrificeIsOpponent ? opponent : active;

        CardInstance target = CreateDinosaur(960100);
        CardInstance sacrifice = CreateDinosaur(960101);
        Assert.True(game.Board.AddCardToBoard(
            targetController,
            target,
            BiomeType.Tundra));
        Assert.True(game.Board.AddCardToBoard(
            sacrificeController,
            sacrifice,
            BiomeType.Tundra));

        EffectCardData instantData = new EffectCardData(
            "Consume the Weak",
            TestCardIDs.FromInt(960102),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string>
            {
                "consume-the-weak-effect"
            }
        };
        CardInstance instant = new CardInstance(instantData, 960102);
        PutInHand(active, instant);
        Assert.True(active.AddBiomass(biomass));

        return new Scenario(
            game,
            active,
            opponent,
            target,
            sacrifice,
            instant);
    }

    private static CardInstance CreateNonDinosaur(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Consume the Weak Non-Dinosaur",
                TestCardIDs.FromInt((int)instanceID),
                0,
                -1,
                CardType.Adaptation),
            instanceID);
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        int maxHealth = 5)
    {
        DinoCardData data = new DinoCardData(
            "Consume the Weak Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            1,
            maxHealth,
            2,
            1,
            1,
            -1,
            "consume-the-weak-test-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());
        return new CardInstance(data, instanceID);
    }

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstInstanceID + index)));
        }
        return deck;
    }

    private sealed record Scenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Target,
        CardInstance Sacrifice,
        CardInstance Instant);
}
