using Xunit;

public sealed class SheddingAndOverpopulationTests
{
    [Fact]
    public void SheddingRemovesAllAdaptationsAndPoisonAndClearsMappings()
    {
        Scenario scenario = ReadyScenario("shedding-effect");
        CardInstance first = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181001);
        CardInstance second = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181002);
        Assert.True(scenario.Target.AddCounter(Counters.Poison.Name, 2));
        Assert.True(scenario.Target.AddCounter(Counters.Bleed.Name, 1));

        PlayAndResolve(scenario, scenario.Target);

        Assert.Empty(scenario.Target.GetAttachedCards());
        Assert.False(scenario.Target.HasCounter(Counters.Poison.Name));
        Assert.True(scenario.Target.HasCounter(Counters.Bleed.Name));
        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Active, first);
        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Active, second);
    }
    [Fact]
    public void SheddingSendsAdaptationToOwnerDifferentFromHostController()
    {
        Scenario scenario = ReadyScenario("shedding-effect");
        CardInstance adaptation = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181003);
        scenario.Game.Board.SetController(adaptation, scenario.Opponent);

        PlayAndResolve(scenario, scenario.Target);

        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Opponent, adaptation);
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(scenario.Target));
    }
    [Fact]
    public void SheddingResolvesWhenTargetHasNoAdaptationsOrPoison()
    {
        Scenario scenario = ReadyScenario("shedding-effect");

        PlayAndResolve(scenario, scenario.Target);

        Assert.Empty(scenario.Target.GetAttachedCards());
        Assert.False(scenario.Target.HasCounter(Counters.Poison.Name));
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }
    [Fact]
    public void SheddingPreservesNonAdaptationAttachmentsAndOtherHosts()
    {
        Scenario scenario = ReadyScenario("shedding-effect");
        CardInstance nonAdaptation = CreateAttachedInstant(181004);
        Assert.True(nonAdaptation.SendToHand());
        Assert.True(scenario.Active.Hand.Push(nonAdaptation));
        Assert.True(nonAdaptation.SendToAttached());
        Assert.True(scenario.Target.AttachCard(nonAdaptation));

        CardInstance otherHost = CreateDinosaur(181005);
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Active, otherHost, BiomeType.Tundra, scenario.Game.GetTurnCount));
        CardInstance otherHostAdaptation = AttachAdaptation(scenario, scenario.Active, otherHost, 181006);

        PlayAndResolve(scenario, scenario.Target);

        Assert.Same(nonAdaptation, scenario.Target.FindAttachedCard(nonAdaptation.GetInstanceID()));
        Assert.Equal(CardZones.Attached, nonAdaptation.GetCurrentZoneName());
        Assert.Same(otherHostAdaptation, otherHost.FindAttachedCard(otherHostAdaptation.GetInstanceID()));
        Assert.Equal(CardZones.Attached, otherHostAdaptation.GetCurrentZoneName());
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(otherHostAdaptation));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SheddingCanTargetFriendlyOrOpposingDinosaur(bool targetIsOpponent)
    {
        Scenario scenario = ReadyScenario("shedding-effect", targetControllerIsOpponent: targetIsOpponent);
        Assert.True(scenario.Target.AddCounter(Counters.Poison.Name, 2));

        PlayAndResolve(scenario, scenario.Target);

        Assert.False(scenario.Target.HasCounter(Counters.Poison.Name));
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
    }
    [Fact]
    public void SheddingRejectsDeadTargetBeforePayment()
    {
        Scenario scenario = ReadyScenario("shedding-effect");
        Assert.True(scenario.Target.AddCounter(Counters.Poison.Name, 2));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-scenario.Target.GetCurrentHealth(), false));
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, scenario.Target));

        Assert.True(scenario.Target.HasCounter(Counters.Poison.Name));
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }
    [Fact]
    public void SheddingRejectsEnemyCamoTargetBeforePayment()
    {
        Scenario scenario = ReadyScenario("shedding-effect", targetControllerIsOpponent: true);
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, scenario.Target));

        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.HasPendingEffects());
    }
    [Fact]
    public void SheddingDoesNothingIfTargetBecomesIllegalAfterPlay()
    {
        Scenario scenario = ReadyScenario("shedding-effect", targetControllerIsOpponent: true);
        CardInstance adaptation = AttachAdaptation(scenario, scenario.Opponent, scenario.Target, 181007);
        Assert.True(scenario.Target.AddCounter(Counters.Poison.Name, 2));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolvePlayed(scenario);

        Assert.True(scenario.Target.HasCounter(Counters.Poison.Name));
        Assert.Same(adaptation, scenario.Target.FindAttachedCard(adaptation.GetInstanceID()));
        Assert.Equal(CardZones.Attached, adaptation.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }
    [Fact]
    public void OverpopulationDestroysMultipleAdaptationsAndDamagesBothPlayersByCount()
    {
        Scenario scenario = ReadyScenario("overpopulation-effect");
        CardInstance first = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181010);
        CardInstance second = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181011);
        CardInstance third = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181012);
        int activeHealthBefore = scenario.Active.GetHealth();
        int opponentHealthBefore = scenario.Opponent.GetHealth();

        PlayAndResolve(scenario);

        Assert.Equal(activeHealthBefore - 3, scenario.Active.GetHealth());
        Assert.Equal(opponentHealthBefore - 3, scenario.Opponent.GetHealth());
        Assert.Empty(scenario.Target.GetAttachedCards());
        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Active, first);
        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Active, second);
        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Active, third);
    }
    [Fact]
    public void OverpopulationCountsAdaptationsAcrossHostsAndOwnersOnce()
    {
        Scenario scenario = ReadyScenario("overpopulation-effect");
        CardInstance opposingHost = CreateDinosaur(181013);
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Opponent, opposingHost, BiomeType.Wetlands, scenario.Game.GetTurnCount));

        CardInstance first = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181014);
        CardInstance second = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181015);
        CardInstance third = AttachAdaptation(scenario, scenario.Opponent, opposingHost, 181016);
        int activeHealthBefore = scenario.Active.GetHealth();
        int opponentHealthBefore = scenario.Opponent.GetHealth();

        PlayAndResolve(scenario);

        Assert.Equal(activeHealthBefore - 3, scenario.Active.GetHealth());
        Assert.Equal(opponentHealthBefore - 3, scenario.Opponent.GetHealth());
        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Active, first);
        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Active, second);
        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Opponent, third);
        Assert.Empty(scenario.Target.GetAttachedCards());
        Assert.Empty(opposingHost.GetAttachedCards());
    }
    [Fact]
    public void OverpopulationWithNoAdaptationsDealsNoDamage()
    {
        Scenario scenario = ReadyScenario("overpopulation-effect");
        int activeHealthBefore = scenario.Active.GetHealth();
        int opponentHealthBefore = scenario.Opponent.GetHealth();

        PlayAndResolve(scenario);

        Assert.Equal(activeHealthBefore, scenario.Active.GetHealth());
        Assert.Equal(opponentHealthBefore, scenario.Opponent.GetHealth());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }
    [Fact]
    public void OverpopulationKeepsDinosaursAndNonAdaptationAttachmentsInPlay()
    {
        Scenario scenario = ReadyScenario("overpopulation-effect");
        CardInstance nonAdaptation = CreateAttachedInstant(181017);
        Assert.True(nonAdaptation.SendToHand());
        Assert.True(scenario.Active.Hand.Push(nonAdaptation));
        Assert.True(nonAdaptation.SendToAttached());
        Assert.True(scenario.Target.AttachCard(nonAdaptation));

        CardInstance otherHost = CreateDinosaur(181018);
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Opponent, otherHost, BiomeType.Tundra, scenario.Game.GetTurnCount));
        CardInstance adaptation = AttachAdaptation(scenario, scenario.Opponent, otherHost, 181019);

        PlayAndResolve(scenario);

        Assert.Contains(scenario.Target, scenario.Game.Board.GetCardsInPlay());
        Assert.Contains(otherHost, scenario.Game.Board.GetCardsInPlay());
        Assert.Same(nonAdaptation, scenario.Target.FindAttachedCard(nonAdaptation.GetInstanceID()));
        Assert.Equal(CardZones.Attached, nonAdaptation.GetCurrentZoneName());
        AssertAdaptationDestroyed(scenario.Game.Board, scenario.Opponent, adaptation);
    }
    [Fact]
    public void OverpopulationDamagesBothPlayersWhenOneOwnsEveryAdaptation()
    {
        Scenario scenario = ReadyScenario("overpopulation-effect");
        AttachAdaptation(scenario, scenario.Active, scenario.Target, 181020);
        AttachAdaptation(scenario, scenario.Active, scenario.Target, 181021);
        Assert.True(scenario.Active.SetHealth(10));
        Assert.True(scenario.Opponent.SetHealth(10));

        PlayAndResolve(scenario);

        Assert.Equal(8, scenario.Active.GetHealth());
        Assert.Equal(8, scenario.Opponent.GetHealth());
    }
    [Theory]
    [InlineData(1, 1, GameInstance.GameStatus.draw)]
    [InlineData(1, 3, GameInstance.GameStatus.won)]
    public void OverpopulationAppliesLethalDamageAndDeterminesGameResult(int activeStartingHealth, int opponentStartingHealth, GameInstance.GameStatus expectedStatus)
    {
        Scenario scenario = ReadyScenario("overpopulation-effect");
        AttachAdaptation(scenario, scenario.Active, scenario.Target, 181022);
        AttachAdaptation(scenario, scenario.Active, scenario.Target, 181023);
        Assert.True(scenario.Active.SetHealth(activeStartingHealth));
        Assert.True(scenario.Opponent.SetHealth(opponentStartingHealth));

        PlayAndResolve(scenario);

        Assert.Equal(expectedStatus, scenario.Game.GetCurrentGameStatus);
        if (expectedStatus == GameInstance.GameStatus.draw)
        {
            Assert.Null(scenario.Game.GetWinningPlayer());
        }
        else
        {
            Assert.Same(scenario.Opponent, scenario.Game.GetWinningPlayer());
        }
    }
    [Fact]
    public void OverpopulationRejectsSuppliedTargetBeforePayment()
    {
        Scenario scenario = ReadyScenario("overpopulation-effect");
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, scenario.Target));

        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.HasPendingEffects());
    }
    [Fact]
    public void OverpopulationPaysOnceAndMovesResolvedInstantToTarpitsOnce()
    {
        Scenario scenario = ReadyScenario("overpopulation-effect", biomass: 5);
        Assert.Equal(5, scenario.Active.GetCurrentBiomass());

        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant));
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());

        ResolvePlayed(scenario);

        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Instant));
        Assert.Equal(1, scenario.Active.Tarpits.Size());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OverpopulationRejectsInvalidAdaptationOwnerWithoutPartialCleanup(bool ownerIsOutsideGame)
    {
        Scenario scenario = ReadyScenario("overpopulation-effect");
        CardInstance validAdaptation = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181024);
        CardInstance invalidAdaptation = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181025);
        if (ownerIsOutsideGame)
        {
            scenario.Game.Board.SetController(invalidAdaptation, new PlayerState(new Deck()));
        }
        else
        {
            scenario.Game.Board.RemoveController(invalidAdaptation);
        }

        int activeHealthBefore = scenario.Active.GetHealth();
        int opponentHealthBefore = scenario.Opponent.GetHealth();
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        Assert.False(scenario.Game.PassPriority(scenario.Active));

        Assert.Equal(activeHealthBefore, scenario.Active.GetHealth());
        Assert.Equal(opponentHealthBefore, scenario.Opponent.GetHealth());
        Assert.Same(validAdaptation, scenario.Target.FindAttachedCard(validAdaptation.GetInstanceID()));
        Assert.Same(invalidAdaptation, scenario.Target.FindAttachedCard(invalidAdaptation.GetInstanceID()));
        Assert.Equal(CardZones.Attached, validAdaptation.GetCurrentZoneName());
        Assert.Equal(CardZones.Attached, invalidAdaptation.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }
    [Fact]
    public void OverpopulationRejectsSharedAdaptationBeforeRemovingEarlierAttachments()
    {
        Scenario scenario = ReadyScenario("overpopulation-effect");
        CardInstance firstSharedHost = CreateDinosaur(181101);
        CardInstance secondSharedHost = CreateDinosaur(181102);
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Active, firstSharedHost, BiomeType.Tundra, scenario.Game.GetTurnCount));
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Active, secondSharedHost, BiomeType.Tundra, scenario.Game.GetTurnCount));
        CardInstance validAdaptation = AttachAdaptation(scenario, scenario.Active, scenario.Target, 181024);
        CardInstance sharedAdaptation = AttachAdaptation(scenario, scenario.Active, firstSharedHost, 181025);
        Assert.True(secondSharedHost.AttachCard(sharedAdaptation));

        int activeHealth = scenario.Active.GetHealth();
        int opponentHealth = scenario.Opponent.GetHealth();
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.False(scenario.Game.PassPriority(scenario.Active));

        Assert.Same(validAdaptation, Assert.Single(scenario.Target.GetAttachedCards()));
        Assert.Same(sharedAdaptation, Assert.Single(firstSharedHost.GetAttachedCards()));
        Assert.Same(sharedAdaptation, Assert.Single(secondSharedHost.GetAttachedCards()));
        Assert.Equal(CardZones.Attached, validAdaptation.GetCurrentZoneName());
        Assert.Equal(CardZones.Attached, sharedAdaptation.GetCurrentZoneName());
        Assert.Equal(activeHealth, scenario.Active.GetHealth());
        Assert.Equal(opponentHealth, scenario.Opponent.GetHealth());
    }
    private static Scenario ReadyScenario(string abilityKey, int biomass = 10, bool targetControllerIsOpponent = false)
    {
        PlayerState first = new PlayerState(CreateDeck(182000));
        PlayerState second = new PlayerState(CreateDeck(183000));
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        PlayerState targetController = targetControllerIsOpponent
            ? opponent
            : active;
        CardInstance target = CreateDinosaur(181100);
        Assert.True(game.Board.AddCardToBoard(targetController, target, BiomeType.Tundra, game.GetTurnCount));

        CardInstance instant = CreateInstant(181101, abilityKey);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(biomass));
        Assert.True(game.OpenResponseWindow(active));

        return new Scenario(game, active, opponent, target, instant);
    }
    private static CardInstance AttachAdaptation(Scenario scenario, PlayerState owner, CardInstance host, long instanceID)
    {
        CardInstance adaptation = new CardInstance(new EffectCardData($"Adaptation {instanceID}", TestCardIDs.FromInt((int)instanceID), 1, -1, CardType.Adaptation), instanceID);
        Assert.True(adaptation.SendToHand());
        Assert.True(owner.Hand.Push(adaptation));
        Assert.True(scenario.Game.Board.AttachAdaptation(owner, host, adaptation));
        return adaptation;
    }
    private static void PlayAndResolve(Scenario scenario, CardInstance? target = null)
    {
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, target));
        ResolvePlayed(scenario);
    }
    private static void ResolvePlayed(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }
    private static void AssertAdaptationDestroyed(BoardState board, PlayerState owner, CardInstance adaptation)
    {
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Contains(adaptation, owner.Tarpits.GetCards());
        Assert.Null(board.GetController(adaptation));
    }
    private static CardInstance CreateInstant(long instanceID, string abilityKey)
    {
        EffectCardData data = new EffectCardData(abilityKey, TestCardIDs.FromInt((int)instanceID), 2, -1, CardType.Instant)
        {
            AbilityKeys = new List<string> { abilityKey }
        };
        return new CardInstance(data, instanceID);
    }
    private static CardInstance CreateAttachedInstant(long instanceID)
    {
        return new CardInstance(new EffectCardData("Unrelated attached Instant", TestCardIDs.FromInt((int)instanceID), 1, -1, CardType.Instant), instanceID);
    }
    private static CardInstance CreateDinosaur(long instanceID)
    {
        DinoCardData data = new DinoCardData("Shedding and Overpopulation Dinosaur", TestCardIDs.FromInt((int)instanceID), 1, 5, 3, 2, 2, -1, "shedding-overpopulation-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType>());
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

    private sealed record Scenario(GameInstance Game, PlayerState Active, PlayerState Opponent, CardInstance Target, CardInstance Instant);
}
