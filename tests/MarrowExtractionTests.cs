using Xunit;

public sealed class MarrowExtractionTests
{
    [Fact]
    public void MarrowMappingCreatesEffectWhenBothChoicesAreSupplied()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateMarrowCard(980001);
        CardInstance target = CreateDinosaur(980002);
        CardInstance selected = CreateDinosaur(980003);

        Assert.True(factory.TryCreate(
            instant,
            controller,
            target,
            selected,
            out InstantEffect? effect));

        MarrowExtractionInstantEffect marrow =
            Assert.IsType<MarrowExtractionInstantEffect>(effect);
        Assert.Same(instant, marrow.InstantCard);
        Assert.Same(controller, marrow.Controller);
        Assert.Same(target, marrow.Target);
        Assert.Same(selected, marrow.SelectedCard);
    }

    [Fact]
    public void MarrowRequiresBothChoicesBeforePlay()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            null,
            scenario.Selected));
        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target,
            null));

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Tarpits, scenario.Selected.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Selected));
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void ExistingThreeArgumentFactoryRegistrationRejectsSelectedCard()
    {
        CardAbilityEffectFactory factory = new CardAbilityEffectFactory();
        factory.Register(
            "reinforce-effect",
            (instant, controller, target) => target == null
                ? null
                : new ReinforceInstantEffect(instant, controller, target));

        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateInstantWithKey(980004, "reinforce-effect");
        CardInstance target = CreateDinosaur(980005);
        CardInstance unexpectedSelected = CreateDinosaur(980006);

        Assert.True(factory.TryCreate(
            instant,
            controller,
            target,
            out InstantEffect? effect));
        Assert.IsType<ReinforceInstantEffect>(effect);

        Assert.False(factory.TryCreate(
            instant,
            controller,
            target,
            unexpectedSelected,
            out InstantEffect? unexpectedEffect));
        Assert.Null(unexpectedEffect);
    }

    [Fact]
    public void MarrowRejectsSelectedCardInOpponentsTarpits()
    {
        Scenario scenario = ReadyScenario(selectedCardIsOpponent: true);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        AssertRejectedPlayUnchanged(
            scenario,
            scenario.Target,
            scenario.Selected);

        Assert.True(scenario.Opponent.Tarpits.Contains(scenario.Selected));
        Assert.False(scenario.Active.Tarpits.Contains(scenario.Selected));
    }

    [Fact]
    public void MarrowRejectsSelectedCardOutsideTarpits()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Active.Tarpits.Remove(scenario.Selected));
        Assert.True(scenario.Selected.SendToExile());
        Assert.True(scenario.Active.Exile.Push(scenario.Selected));

        AssertRejectedPlayUnchanged(
            scenario,
            scenario.Target,
            scenario.Selected);

        Assert.True(scenario.Active.Exile.Contains(scenario.Selected));
        Assert.False(scenario.Active.Tarpits.Contains(scenario.Selected));
    }

    [Fact]
    public void MarrowRejectsSelectedCardWhoseZoneDisagreesWithTarpitsMembership()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Active.Tarpits.Remove(scenario.Selected));
        Assert.True(scenario.Selected.SendToHand());
        Assert.True(scenario.Active.Tarpits.Push(scenario.Selected));

        AssertRejectedPlayUnchanged(
            scenario,
            scenario.Target,
            scenario.Selected);

        Assert.Equal(CardZones.Hand, scenario.Selected.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Selected));
    }

    [Fact]
    public void MarrowRejectsInvalidDinosaurTargetsBeforePayment()
    {
        Scenario scenario = ReadyScenario();
        CardInstance nonDinosaur = CreateNonDinosaur(980007);
        CardInstance offBoardDinosaur = CreateDinosaur(980008);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        AssertRejectedPlayUnchanged(scenario, nonDinosaur, scenario.Selected);
        AssertRejectedPlayUnchanged(scenario, offBoardDinosaur, scenario.Selected);

        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        Assert.True(scenario.Target.GetCurrentHealth() <= 0);
        AssertRejectedPlayUnchanged(scenario, scenario.Target, scenario.Selected);
    }

    [Fact]
    public void MarrowRejectsInsufficientBiomassWithoutChangingState()
    {
        Scenario scenario = ReadyScenario(biomass: 1);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        AssertRejectedPlayUnchanged(
            scenario,
            scenario.Target,
            scenario.Selected);
    }

    [Fact]
    public void MarrowRejectsPlayWithoutPriorityWithoutChangingState()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Opponent));
        Assert.Same(scenario.Opponent, scenario.Game.GetPriorityPlayer());

        AssertRejectedPlayUnchanged(
            scenario,
            scenario.Target,
            scenario.Selected);
    }

    [Fact]
    public void MarrowRejectsPlayWhenResponseWindowIsClosed()
    {
        Scenario scenario = ReadyScenario();
        Assert.False(scenario.Game.IsResponseWindowOpen());

        AssertRejectedPlayUnchanged(
            scenario,
            scenario.Target,
            scenario.Selected);

        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void MarrowPlayPaysOnceAndKeepsSelectedCardInTarpitsUntilResolution()
    {
        Scenario scenario = ReadyScenario(biomass: 7);
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target,
            scenario.Selected));

        Assert.Equal(5, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Tarpits, scenario.Selected.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Selected));
        Assert.Equal(3, scenario.Target.GetCurrentHealth());

        ResolvePlayed(scenario);

        Assert.Equal(5, scenario.Active.GetCurrentBiomass());
        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.Equal("exile", scenario.Selected.GetCurrentZoneName());
        Assert.True(scenario.Active.Exile.Contains(scenario.Selected));
        Assert.False(scenario.Active.Tarpits.Contains(scenario.Selected));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Single(
            scenario.Active.Tarpits.GetCards(),
            card => card == scenario.Instant);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MarrowCanTargetFriendlyOrOpposingDinosaur(bool targetIsOpponent)
    {
        Scenario scenario = ReadyScenario(targetControllerIsOpponent: targetIsOpponent);
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.Equal("exile", scenario.Selected.GetCurrentZoneName());
    }

    [Fact]
    public void MarrowHealingDoesNotExceedMaximumHealth()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.Equal("exile", scenario.Selected.GetCurrentZoneName());
    }

    [Fact]
    public void MarrowExilesSelectedCardWhenTargetIsAlreadyAtMaximumHealth()
    {
        Scenario scenario = ReadyScenario();
        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.Equal("exile", scenario.Selected.GetCurrentZoneName());
        Assert.True(scenario.Active.Exile.Contains(scenario.Selected));
    }

    [Fact]
    public void MarrowDoesNothingIfTargetLeavesPlayBeforeResolution()
    {
        Scenario scenario = ReadyScenario(targetKeywords: new[] { Keywords.Haste });
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        bool canAttackBefore = scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount);
        PlayWithoutResolving(scenario);

        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));
        ResolvePlayed(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Null(scenario.Game.Board.GetController(scenario.Target));
        Assert.Equal(CardZones.Tarpits, scenario.Selected.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Selected));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(canAttackBefore, scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount));
    }

    [Fact]
    public void MarrowDoesNothingIfTargetDiesBeforeResolution()
    {
        Scenario scenario = ReadyScenario(targetKeywords: new[] { Keywords.Haste });
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        bool canAttackBefore = scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount);
        PlayWithoutResolving(scenario);

        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        ResolvePlayed(scenario);

        Assert.True(scenario.Target.GetCurrentHealth() <= 0);
        Assert.Equal(CardZones.Tarpits, scenario.Selected.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Selected));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(canAttackBefore, scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount));
    }

    [Fact]
    public void MarrowDoesNothingIfTargetBecomesUntargetableBeforeResolution()
    {
        Scenario scenario = ReadyScenario(
            targetControllerIsOpponent: true,
            targetKeywords: new[] { Keywords.Haste });
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        bool canAttackBefore = scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount);
        PlayWithoutResolving(scenario);

        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));
        ResolvePlayed(scenario);

        Assert.Equal(3, scenario.Target.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, scenario.Selected.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Selected));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(canAttackBefore, scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount));
    }

    [Fact]
    public void MarrowDoesNothingIfSelectedCardLeavesTarpitsBeforeResolution()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        PlayWithoutResolving(scenario);

        Assert.True(scenario.Active.Tarpits.Remove(scenario.Selected));
        Assert.True(scenario.Selected.SendToExile());
        Assert.True(scenario.Active.Exile.Push(scenario.Selected));
        ResolvePlayed(scenario);

        Assert.Equal(3, scenario.Target.GetCurrentHealth());
        Assert.Equal("exile", scenario.Selected.GetCurrentZoneName());
        Assert.Single(
            scenario.Active.Exile.GetCards(),
            card => card == scenario.Selected);
        Assert.False(scenario.Active.Tarpits.Contains(scenario.Selected));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void MarrowStillExilesOnlySelectedCardWhenAnotherTarpitsCardLeaves()
    {
        Scenario scenario = ReadyScenario();
        CardInstance otherCard = CreateDinosaur(980009);
        Assert.True(otherCard.SendToTarpits());
        Assert.True(scenario.Active.Tarpits.Push(otherCard));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));

        PlayWithoutResolving(scenario);

        Assert.True(scenario.Active.Tarpits.Remove(otherCard));
        Assert.True(otherCard.SendToExile());
        Assert.True(scenario.Active.Exile.Push(otherCard));
        ResolvePlayed(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.Equal("exile", scenario.Selected.GetCurrentZoneName());
        Assert.Equal("exile", otherCard.GetCurrentZoneName());
        Assert.Single(
            scenario.Active.Exile.GetCards(),
            card => card == scenario.Selected);
        Assert.Single(
            scenario.Active.Exile.GetCards(),
            card => card == otherCard);
    }

    [Fact]
    public void ResolvingMarrowEffectTwiceDoesNotHealTwiceOrExileAnotherCard()
    {
        Scenario scenario = ReadyScenario();
        CardInstance otherCard = CreateDinosaur(980010);
        Assert.True(otherCard.SendToTarpits());
        Assert.True(scenario.Active.Tarpits.Push(otherCard));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-1, false));

        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        Assert.True(factory.TryCreate(
            scenario.Instant,
            scenario.Active,
            scenario.Target,
            scenario.Selected,
            out InstantEffect? createdEffect));
        MarrowExtractionInstantEffect effect =
            Assert.IsType<MarrowExtractionInstantEffect>(createdEffect);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayInstant(
            scenario.Active,
            scenario.Instant,
            effect));
        ResolvePlayed(scenario);

        int healthAfterFirstResolution = scenario.Target.GetCurrentHealth();
        Assert.False(effect.Resolve(scenario.Game));

        Assert.Equal(healthAfterFirstResolution, scenario.Target.GetCurrentHealth());
        Assert.Equal("exile", scenario.Selected.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, otherCard.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(otherCard));
        Assert.Single(
            scenario.Active.Exile.GetCards(),
            card => card == scenario.Selected);
        Assert.Single(
            scenario.Active.Tarpits.GetCards(),
            card => card == scenario.Instant);
    }

    [Fact]
    public async Task ConcurrentMarrowPriorityPassesResolveEffectAtMostOnce()
    {
        Scenario scenario = ReadyScenario();
        CardInstance otherCard = CreateDinosaur(980011);
        Assert.True(otherCard.SendToTarpits());
        Assert.True(scenario.Active.Tarpits.Push(otherCard));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target,
            scenario.Selected));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        bool[] finalPasses = await Task.WhenAll(
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)),
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)));

        Assert.True(finalPasses.Count(result => result) <= 1);
        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.Equal("exile", scenario.Selected.GetCurrentZoneName());
        Assert.Single(
            scenario.Active.Exile.GetCards(),
            card => card == scenario.Selected);
        Assert.Equal(CardZones.Tarpits, otherCard.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(otherCard));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Single(
            scenario.Active.Tarpits.GetCards(),
            card => card == scenario.Instant);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    private static void AssertRejectedPlayUnchanged(
        Scenario scenario,
        CardInstance? target,
        CardInstance? selected)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        int? healthBefore = target?.GetCurrentHealth();
        string? targetZoneBefore = target?.GetCurrentZoneName();
        string? selectedZoneBefore = selected?.GetCurrentZoneName();
        bool activeHasSelectedBefore = selected != null && scenario.Active.Tarpits.Contains(selected);
        bool opponentHasSelectedBefore = selected != null && scenario.Opponent.Tarpits.Contains(selected);
        bool responseOpenBefore = scenario.Game.IsResponseWindowOpen();
        PlayerState? priorityBefore = scenario.Game.GetPriorityPlayer();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target,
            selected));

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(healthBefore, target?.GetCurrentHealth());
        Assert.Equal(targetZoneBefore, target?.GetCurrentZoneName());
        Assert.Equal(selectedZoneBefore, selected?.GetCurrentZoneName());
        Assert.Equal(
            activeHasSelectedBefore,
            selected != null && scenario.Active.Tarpits.Contains(selected));
        Assert.Equal(
            opponentHasSelectedBefore,
            selected != null && scenario.Opponent.Tarpits.Contains(selected));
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
            scenario.Selected));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
    }

    private static void ResolvePlayed(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static Scenario ReadyScenario(
        bool targetControllerIsOpponent = false,
        bool selectedCardIsOpponent = false,
        int biomass = 5,
        KeywordType[]? targetKeywords = null)
    {
        PlayerState first = new PlayerState(CreateDeck(981000));
        PlayerState second = new PlayerState(CreateDeck(982000));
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
        PlayerState targetController = targetControllerIsOpponent
            ? opponent
            : active;
        PlayerState selectedController = selectedCardIsOpponent
            ? opponent
            : active;

        CardInstance target = CreateDinosaur(980100, targetKeywords);
        Assert.True(game.Board.AddCardToBoard(
            targetController,
            target,
            BiomeType.Tundra));

        CardInstance selected = CreateDinosaur(980102);
        Assert.True(selected.SendToTarpits());
        Assert.True(selectedController.Tarpits.Push(selected));

        CardInstance instant = CreateMarrowCard(980101);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        if (biomass > 0)
        {
            Assert.True(active.AddBiomass(biomass));
        }

        return new Scenario(
            game,
            active,
            opponent,
            target,
            selected,
            instant);
    }

    private static CardInstance CreateMarrowCard(long instanceID)
    {
        return CreateInstantWithKey(
            instanceID,
            "marrow-extraction-effect");
    }

    private static CardInstance CreateInstantWithKey(
        long instanceID,
        string abilityKey)
    {
        EffectCardData data = new EffectCardData(
            "Marrow Extraction Test Instant",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { abilityKey }
        };
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateNonDinosaur(long instanceID)
    {
        EffectCardData data = new EffectCardData(
            "Marrow Non-Dinosaur Target",
            TestCardIDs.FromInt((int)instanceID),
            0,
            -1,
            CardType.Adaptation);
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        KeywordType[]? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Marrow Test Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            2,
            -1,
            "marrow-test-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());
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
        CardInstance Selected,
        CardInstance Instant);
}
