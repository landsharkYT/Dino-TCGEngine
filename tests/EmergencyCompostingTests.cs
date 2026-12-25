using Xunit;

public sealed class EmergencyCompostingTests
{
    [Fact]
    public void EmergencyCompostingAcceptsHandCardWithNoTarget()
    {
        EmergencyScenario scenario = ReadyScenario();
        CardInstance selected = CreateCard(970001);
        PutInHand(scenario.Active, selected);

        PlayAndResolve(scenario, selected);

        AssertSuccessfulResolution(scenario, selected, startingBiomass: 5);
    }

    [Fact]
    public void EmergencyCompostingAcceptsTarpitsCardWithNoTarget()
    {
        EmergencyScenario scenario = ReadyScenario();
        CardInstance selected = CreateCard(970002);
        PutInTarpits(scenario.Active, selected);

        PlayAndResolve(scenario, selected);

        AssertSuccessfulResolution(scenario, selected, startingBiomass: 5);
    }

    [Fact]
    public void EmergencyCompostingRejectsMissingSelectedCardBeforePayment()
    {
        EmergencyScenario scenario = ReadyScenario();
        AssertRejected(scenario, selected: null);
    }

    [Fact]
    public void EmergencyCompostingRejectsNonNullTargetBeforePayment()
    {
        EmergencyScenario scenario = ReadyScenario();
        CardInstance selected = CreateCard(970003);
        PutInHand(scenario.Active, selected);
        CardInstance target = CreateCard(970004);

        AssertRejected(scenario, selected, target);
    }

    [Fact]
    public void EmergencyCompostingRejectsSelectingItsOwnInstant()
    {
        EmergencyScenario scenario = ReadyScenario();

        AssertRejected(scenario, scenario.Instant);
    }

    [Fact]
    public void EmergencyCompostingRejectsCardsOnlyInOtherCasterZones()
    {
        EmergencyScenario scenario = ReadyScenario();

        CardInstance deckCard = CreateCard(970005);
        Assert.True(scenario.Active.Deck.Push(deckCard));

        CardInstance exileCard = CreateCard(970006);
        Assert.True(exileCard.SendToExile());
        Assert.True(scenario.Active.Exile.Push(exileCard));

        CardInstance biomassCard = CreateCard(970007);
        Assert.True(biomassCard.SendToHand());
        Assert.True(biomassCard.SendToBiomass());
        Assert.True(scenario.Active.Biomass.Push(biomassCard));

        CardInstance inPlayCard = CreateCard(970008);
        Assert.True(scenario.Game.Board.AddCardToBoard(
            scenario.Active,
            inPlayCard,
            BiomeType.Tundra));

        AssertRejected(scenario, deckCard);
        AssertRejected(scenario, exileCard);
        AssertRejected(scenario, biomassCard);
        AssertRejected(scenario, inPlayCard);
    }

    [Fact]
    public void EmergencyCompostingRejectsCardsInOpponentsHandOrTarpits()
    {
        EmergencyScenario scenario = ReadyScenario();

        CardInstance opponentHandCard = CreateCard(970009);
        PutInHand(scenario.Opponent, opponentHandCard);

        CardInstance opponentTarpitsCard = CreateCard(970010);
        PutInTarpits(scenario.Opponent, opponentTarpitsCard);

        AssertRejected(scenario, opponentHandCard);
        AssertRejected(scenario, opponentTarpitsCard);
    }

    [Fact]
    public void EmergencyCompostingRejectsHandOrTarpitsZoneWithoutCollectionMembership()
    {
        EmergencyScenario scenario = ReadyScenario();

        CardInstance missingFromHand = CreateCard(970011);
        Assert.True(missingFromHand.SendToHand());

        CardInstance missingFromTarpits = CreateCard(970012);
        Assert.True(missingFromTarpits.SendToTarpits());

        AssertRejected(scenario, missingFromHand);
        AssertRejected(scenario, missingFromTarpits);
    }

    [Fact]
    public void EmergencyCompostingRejectsCardDuplicatedAcrossHandAndTarpits()
    {
        EmergencyScenario scenario = ReadyScenario();
        CardInstance selected = CreateCard(970013);
        PutInHand(scenario.Active, selected);
        Assert.True(scenario.Active.Tarpits.Push(selected));

        AssertRejected(scenario, selected);

        Assert.True(scenario.Active.Hand.Contains(selected));
        Assert.True(scenario.Active.Tarpits.Contains(selected));
        Assert.Equal(CardZones.Hand, selected.GetCurrentZoneName());
    }

    [Fact]
    public void EmergencyCompostingAddsTwoBiomassAndExilesOnlyHandSelection()
    {
        EmergencyScenario scenario = ReadyScenario(biomass: 5);
        CardInstance selected = CreateCard(970014);
        PutInHand(scenario.Active, selected);
        int biomassBeforePlay = scenario.Active.GetCurrentBiomass();

        PlayAndResolve(scenario, selected);

        AssertSuccessfulResolution(scenario, selected, biomassBeforePlay);
    }

    [Fact]
    public void EmergencyCompostingAddsTwoBiomassAndExilesOnlyTarpitsSelection()
    {
        EmergencyScenario scenario = ReadyScenario(biomass: 8);
        CardInstance selected = CreateCard(970015);
        PutInTarpits(scenario.Active, selected);
        int biomassBeforePlay = scenario.Active.GetCurrentBiomass();

        PlayAndResolve(scenario, selected);

        AssertSuccessfulResolution(scenario, selected, biomassBeforePlay);
    }

    [Fact]
    public void EmergencyCompostingBiomassExpiresAtTurnCleanup()
    {
        EmergencyScenario scenario = ReadyScenario(biomass: 5);
        CardInstance selected = CreateCard(970016);
        PutInHand(scenario.Active, selected);

        PlayAndResolve(scenario, selected);

        Assert.Equal(6, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.AdvancePhase()); // Main -> Combat
        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Active,
            new List<CardInstance>()));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.ResolveCombat());
        Assert.True(scenario.Game.AdvancePhase()); // Combat -> End
        Assert.True(scenario.Game.AdvancePhase()); // End -> Cleanup
        Assert.True(scenario.Game.AdvancePhase()); // Cleanup -> next turn

        Assert.NotSame(scenario.Active, scenario.Game.GetActivePlayer());
        Assert.Equal(0, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void EmergencyCompostingDoesNothingIfSelectionLeavesHandAndTarpitsWhilePending()
    {
        EmergencyScenario scenario = ReadyScenario(biomass: 5);
        CardInstance selected = CreateCard(970017);
        PutInHand(scenario.Active, selected);
        PlayWithoutResolving(scenario, selected);

        Assert.True(scenario.Active.Hand.Remove(selected));
        Assert.True(selected.SendToExile());
        Assert.True(scenario.Active.Exile.Push(selected));
        int biomassAfterPlay = scenario.Active.GetCurrentBiomass();

        ResolvePlayed(scenario);

        Assert.Equal(biomassAfterPlay, scenario.Active.GetCurrentBiomass());
        Assert.Equal("exile", selected.GetCurrentZoneName());
        Assert.Single(scenario.Active.Exile.GetCards(), card => card == selected);
        Assert.False(scenario.Active.Hand.Contains(selected));
        Assert.False(scenario.Active.Tarpits.Contains(selected));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void EmergencyCompostingStillAcceptsSelectionMovedFromHandToTarpitsWhilePending()
    {
        EmergencyScenario scenario = ReadyScenario(biomass: 5);
        CardInstance selected = CreateCard(970018);
        PutInHand(scenario.Active, selected);
        PlayWithoutResolving(scenario, selected);

        Assert.True(scenario.Active.Hand.Remove(selected));
        Assert.True(selected.SendToTarpits());
        Assert.True(scenario.Active.Tarpits.Push(selected));

        ResolvePlayed(scenario);

        Assert.Equal(6, scenario.Active.GetCurrentBiomass());
        Assert.Equal("exile", selected.GetCurrentZoneName());
        Assert.Single(scenario.Active.Exile.GetCards(), card => card == selected);
        Assert.False(scenario.Active.Hand.Contains(selected));
        Assert.False(scenario.Active.Tarpits.Contains(selected));
    }

    [Fact]
    public void EmergencyCompostingStillAcceptsSelectionMovedFromTarpitsToHandWhilePending()
    {
        EmergencyScenario scenario = ReadyScenario(biomass: 5);
        CardInstance selected = CreateCard(970019);
        PutInTarpits(scenario.Active, selected);
        PlayWithoutResolving(scenario, selected);

        Assert.True(scenario.Active.Tarpits.Remove(selected));
        Assert.True(selected.SendToHand());
        Assert.True(scenario.Active.Hand.Push(selected));

        ResolvePlayed(scenario);

        Assert.Equal(6, scenario.Active.GetCurrentBiomass());
        Assert.Equal("exile", selected.GetCurrentZoneName());
        Assert.Single(scenario.Active.Exile.GetCards(), card => card == selected);
        Assert.False(scenario.Active.Hand.Contains(selected));
        Assert.False(scenario.Active.Tarpits.Contains(selected));
    }

    [Fact]
    public void EmergencyCompostingEffectCannotGrantBiomassOrExileTwice()
    {
        EmergencyScenario scenario = ReadyScenario(biomass: 5);
        CardInstance selected = CreateCard(970020);
        CardInstance otherCard = CreateCard(970021);
        PutInTarpits(scenario.Active, selected);
        PutInTarpits(scenario.Active, otherCard);

        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        Assert.True(factory.TryCreate(
            scenario.Instant,
            scenario.Active,
            null,
            selected,
            out InstantEffect? createdEffect));
        EmergencyCompostingInstantEffect effect =
            Assert.IsType<EmergencyCompostingInstantEffect>(createdEffect);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayInstant(
            scenario.Active,
            scenario.Instant,
            effect));
        ResolvePlayed(scenario);

        int biomassAfterFirstResolution = scenario.Active.GetCurrentBiomass();
        Assert.False(effect.Resolve(scenario.Game));

        Assert.Equal(biomassAfterFirstResolution, scenario.Active.GetCurrentBiomass());
        Assert.Equal("exile", selected.GetCurrentZoneName());
        Assert.Single(scenario.Active.Exile.GetCards(), card => card == selected);
        Assert.Equal(CardZones.Tarpits, otherCard.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(otherCard));
        Assert.Single(scenario.Active.Tarpits.GetCards(), card => card == scenario.Instant);
    }

    [Fact]
    public async Task ConcurrentEmergencyCompostingPriorityPassesResolveAtMostOnce()
    {
        EmergencyScenario scenario = ReadyScenario(biomass: 5);
        CardInstance selected = CreateCard(970022);
        PutInHand(scenario.Active, selected);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            null,
            selected));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        bool[] finalPasses = await Task.WhenAll(
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)),
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)));

        Assert.True(finalPasses.Count(result => result) <= 1);
        Assert.Equal(6, scenario.Active.GetCurrentBiomass());
        Assert.Equal("exile", selected.GetCurrentZoneName());
        Assert.Single(scenario.Active.Exile.GetCards(), card => card == selected);
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Single(scenario.Active.Tarpits.GetCards(), card => card == scenario.Instant);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    private static void AssertRejected(
        EmergencyScenario scenario,
        CardInstance? selected,
        CardInstance? target = null)
    {
        if (!scenario.Game.IsResponseWindowOpen())
        {
            Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        }

        int biomassBefore = scenario.Active.GetCurrentBiomass();
        string instantZoneBefore = scenario.Instant.GetCurrentZoneName();
        bool instantInHandBefore = scenario.Active.Hand.Contains(scenario.Instant);
        string? selectedZoneBefore = selected?.GetCurrentZoneName();
        bool[]? selectedMembershipBefore = selected == null
            ? null
            : SnapshotMembership(scenario, selected);
        bool responseOpenBefore = scenario.Game.IsResponseWindowOpen();
        PlayerState? priorityBefore = scenario.Game.GetPriorityPlayer();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target,
            selected));

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(instantZoneBefore, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(instantInHandBefore, scenario.Active.Hand.Contains(scenario.Instant));
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(selectedZoneBefore, selected?.GetCurrentZoneName());
        if (selected != null)
        {
            Assert.Equal(selectedMembershipBefore, SnapshotMembership(scenario, selected));
        }
        Assert.Equal(responseOpenBefore, scenario.Game.IsResponseWindowOpen());
        Assert.Same(priorityBefore, scenario.Game.GetPriorityPlayer());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    private static bool[] SnapshotMembership(
        EmergencyScenario scenario,
        CardInstance card)
    {
        return new[]
        {
            scenario.Active.Deck.Contains(card),
            scenario.Active.Hand.Contains(card),
            scenario.Active.Tarpits.Contains(card),
            scenario.Active.Exile.Contains(card),
            scenario.Active.Biomass.Contains(card),
            scenario.Opponent.Deck.Contains(card),
            scenario.Opponent.Hand.Contains(card),
            scenario.Opponent.Tarpits.Contains(card),
            scenario.Opponent.Exile.Contains(card),
            scenario.Opponent.Biomass.Contains(card),
            scenario.Game.Board.IsCardInPlay(card)
        };
    }

    private static void AssertSuccessfulResolution(
        EmergencyScenario scenario,
        CardInstance selected,
        int startingBiomass)
    {
        Assert.Equal(startingBiomass - 1 + 2, scenario.Active.GetCurrentBiomass());
        Assert.Equal("exile", selected.GetCurrentZoneName());
        Assert.Single(scenario.Active.Exile.GetCards(), card => card == selected);
        Assert.False(scenario.Active.Hand.Contains(selected));
        Assert.False(scenario.Active.Tarpits.Contains(selected));
        Assert.False(scenario.Active.Deck.Contains(selected));
        Assert.False(scenario.Active.Biomass.Contains(selected));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Single(scenario.Active.Tarpits.GetCards(), card => card == scenario.Instant);
    }

    private static void PlayAndResolve(
        EmergencyScenario scenario,
        CardInstance selected)
    {
        PlayWithoutResolving(scenario, selected);
        ResolvePlayed(scenario);
    }

    private static void PlayWithoutResolving(
        EmergencyScenario scenario,
        CardInstance selected)
    {
        string selectedZoneBefore = selected.GetCurrentZoneName();
        bool selectedInHandBefore = scenario.Active.Hand.Contains(selected);
        bool selectedInTarpitsBefore = scenario.Active.Tarpits.Contains(selected);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            null,
            selected));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(selectedZoneBefore, selected.GetCurrentZoneName());
        Assert.Equal(selectedInHandBefore, scenario.Active.Hand.Contains(selected));
        Assert.Equal(selectedInTarpitsBefore, scenario.Active.Tarpits.Contains(selected));
    }

    private static void ResolvePlayed(EmergencyScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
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

    private static EmergencyScenario ReadyScenario(int biomass = 5)
    {
        PlayerState first = new PlayerState(CreateDeck(971000));
        PlayerState second = new PlayerState(CreateDeck(972000));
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
        CardInstance instant = new CardInstance(
            new EffectCardData(
                "Emergency Composting",
                TestCardIDs.FromInt(970100),
                1,
                -1,
                CardType.Instant)
            {
                AbilityKeys = new List<string>
                {
                    "emergency-composting-effect"
                }
            },
            970100);
        PutInHand(active, instant);
        Assert.True(active.AddBiomass(biomass));

        return new EmergencyScenario(game, active, opponent, instant);
    }

    private static CardInstance CreateCard(long instanceID)
    {
        DinoCardData data = new DinoCardData(
            "Emergency Composting Selected Card",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            2,
            -1,
            "emergency-composting-selected-card",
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
            Assert.True(deck.Push(CreateCard(firstInstanceID + index)));
        }
        return deck;
    }

    private sealed record EmergencyScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Instant);
}
