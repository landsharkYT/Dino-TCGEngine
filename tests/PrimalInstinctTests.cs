using Xunit;

public sealed class PrimalInstinctTests
{
    [Fact]
    public void PrimalInstinctMappingCreatesEffectWithoutTarget()
    {
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreatePrimalInstant(131001);
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.True(factory.TryCreate(instant, controller, null, out InstantEffect? effect));
        Assert.IsType<PrimalInstinctInstantEffect>(effect);
        Assert.Same(instant, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);

        Assert.False(factory.TryCreate(
            instant,
            controller,
            CreateDinosaur(131002),
            out InstantEffect? targetedEffect));
        Assert.Null(targetedEffect);
    }

    [Fact]
    public void PrimalInstinctChoiceShowsTopThreeInOrderWithoutChangingDeck()
    {
        CardInstance[] topToBottom = CreateTopToBottom(131010, 5);
        PrimalScenario scenario = ReadyScenario(topToBottom);
        CardInstance[] deckBefore = scenario.Active.Deck.GetCards().ToArray();

        PendingCardChoice choice = PlayUntilChoice(scenario);

        Assert.Equal(topToBottom.Take(3), choice.VisibleCards);
        Assert.Equal(topToBottom.Take(3), choice.SelectableCards);
        Assert.Equal(deckBefore, scenario.Active.Deck.GetCards());
        Assert.All(topToBottom, card =>
            Assert.Equal(CardZones.Deck, card.GetCurrentZoneName()));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void FirstPrimalChoiceMovesOnlySelectedCardToHandAndOffersRemainingCards()
    {
        CardInstance[] topToBottom = CreateTopToBottom(131020, 5);
        PrimalScenario scenario = ReadyScenario(topToBottom);
        PlayUntilChoice(scenario);
        CardInstance selectedForHand = topToBottom[1];

        Assert.True(scenario.Game.SubmitPendingCardChoice(
            scenario.Active,
            selectedForHand));

        PendingCardChoice secondChoice = Assert.IsType<PendingCardChoice>(
            scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.Equal(topToBottom.Take(3), secondChoice.VisibleCards);
        Assert.Equal(
            new[] { topToBottom[0], topToBottom[2] },
            secondChoice.SelectableCards);
        Assert.True(scenario.Active.Hand.Contains(selectedForHand));
        Assert.Equal(CardZones.Hand, selectedForHand.GetCurrentZoneName());
        Assert.All(topToBottom.Where(card => card != selectedForHand), card =>
        {
            Assert.True(scenario.Active.Deck.Contains(card));
            Assert.Equal(CardZones.Deck, card.GetCurrentZoneName());
            Assert.False(scenario.Active.Biomass.Contains(card));
            Assert.False(scenario.Active.Tarpits.Contains(card));
        });
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void SecondPrimalChoiceMovesCardFaceDownToBiomassAndTarpitsThirdWithControlledDinosaur()
    {
        CardInstance[] topToBottom = CreateTopToBottom(131030, 5);
        PrimalScenario scenario = ReadyScenario(topToBottom, controlDinosaur: true);
        PlayUntilChoice(scenario);
        CardInstance selectedForHand = topToBottom[0];
        CardInstance selectedForBiomass = topToBottom[2];
        CardInstance selectedForTarpits = topToBottom[1];

        Assert.True(scenario.Game.SubmitPendingCardChoice(
            scenario.Active,
            selectedForHand));
        PendingCardChoice secondChoice = Assert.IsType<PendingCardChoice>(
            scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.Equal(
            new[] { topToBottom[1], topToBottom[2] },
            secondChoice.SelectableCards);

        Assert.True(scenario.Game.SubmitPendingCardChoice(
            scenario.Active,
            selectedForBiomass));

        Assert.Equal(CardZones.Hand, selectedForHand.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(selectedForHand));
        Assert.Equal(CardZones.Biomass, selectedForBiomass.GetCurrentZoneName());
        Assert.True(scenario.Active.Biomass.Contains(selectedForBiomass));
        Assert.False(selectedForBiomass.IsFaceUp());
        Assert.False(selectedForBiomass.IsTapped());
        Assert.Equal(CardZones.Tarpits, selectedForTarpits.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(selectedForTarpits));
        Assert.True(scenario.Active.CanPlaceBiomass());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.Equal(topToBottom.Skip(3).Reverse(), scenario.Active.Deck.GetCards());
    }

    [Fact]
    public void PrimalInstinctLeavesUnchosenThirdCardInDeckWithoutControlledDinosaur()
    {
        CardInstance[] topToBottom = CreateTopToBottom(131040, 5);
        PrimalScenario scenario = ReadyScenario(topToBottom);
        ResolveChoices(scenario, topToBottom[0], topToBottom[1]);

        Assert.Equal(CardZones.Hand, topToBottom[0].GetCurrentZoneName());
        Assert.Equal(CardZones.Biomass, topToBottom[1].GetCurrentZoneName());
        Assert.Equal(CardZones.Deck, topToBottom[2].GetCurrentZoneName());
        Assert.True(scenario.Active.Deck.Contains(topToBottom[2]));
        Assert.False(scenario.Active.Tarpits.Contains(topToBottom[2]));
        Assert.Equal(topToBottom.Skip(3).Reverse().Append(topToBottom[2]),
            scenario.Active.Deck.GetCards());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void OpponentDinosaurDoesNotMakePrimalInstinctTarpitUnchosenThirdCard()
    {
        CardInstance[] topToBottom = CreateTopToBottom(131050, 5);
        PrimalScenario scenario = ReadyScenario(
            topToBottom,
            opponentControlsDinosaur: true);

        ResolveChoices(scenario, topToBottom[0], topToBottom[1]);

        Assert.Equal(CardZones.Deck, topToBottom[2].GetCurrentZoneName());
        Assert.True(scenario.Active.Deck.Contains(topToBottom[2]));
        Assert.False(scenario.Active.Tarpits.Contains(topToBottom[2]));
    }

    [Fact]
    public void InvalidAndWrongPlayerPrimalChoicesKeepChoiceAndCardsUnchanged()
    {
        CardInstance[] topToBottom = CreateTopToBottom(131060, 4);
        PrimalScenario scenario = ReadyScenario(topToBottom);
        PendingCardChoice choice = PlayUntilChoice(scenario);
        CardInstance outsideCard = CreateDinosaur(131070);

        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Active, null));
        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Active, outsideCard));
        Assert.False(scenario.Game.SubmitPendingCardChoice(
            scenario.Opponent,
            topToBottom[0]));

        Assert.Same(choice, scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Opponent));
        Assert.All(topToBottom, card =>
        {
            Assert.True(scenario.Active.Deck.Contains(card));
            Assert.Equal(CardZones.Deck, card.GetCurrentZoneName());
            Assert.False(scenario.Active.Hand.Contains(card));
            Assert.False(scenario.Active.Biomass.Contains(card));
            Assert.False(scenario.Active.Tarpits.Contains(card));
        });
        Assert.Equal(CardZones.Deck, outsideCard.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void PrimalInstinctRejectsStaleChoiceWithoutMovingLookedAtCards()
    {
        CardInstance[] topToBottom = CreateTopToBottom(131080, 5);
        PrimalScenario scenario = ReadyScenario(topToBottom);
        PendingCardChoice choice = PlayUntilChoice(scenario);
        CardInstance replacement = CreateDinosaur(131090);
        Assert.True(scenario.Active.Deck.Remove(topToBottom[0]));
        Assert.True(scenario.Active.Deck.Push(replacement));

        Assert.False(scenario.Game.SubmitPendingCardChoice(
            scenario.Active,
            choice.SelectableCards[0]));

        Assert.Same(choice, scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Active.Hand.Contains(topToBottom[0]));
        Assert.False(scenario.Active.Biomass.Contains(topToBottom[0]));
        Assert.False(scenario.Active.Tarpits.Contains(topToBottom[0]));
        Assert.True(scenario.Active.Deck.Contains(replacement));
        Assert.Equal(CardZones.Deck, replacement.GetCurrentZoneName());
        foreach (CardInstance card in topToBottom.Skip(1))
        {
            Assert.True(scenario.Active.Deck.Contains(card));
            Assert.Equal(CardZones.Deck, card.GetCurrentZoneName());
            Assert.False(scenario.Active.Hand.Contains(card));
            Assert.False(scenario.Active.Biomass.Contains(card));
            Assert.False(scenario.Active.Tarpits.Contains(card));
        }
    }

    private static PendingCardChoice PlayUntilChoice(PrimalScenario scenario)
    {
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.HasPendingEffects());
        return Assert.IsType<PendingCardChoice>(
            scenario.Game.GetPendingCardChoice(scenario.Active));
    }

    private static void ResolveChoices(
        PrimalScenario scenario,
        CardInstance selectedForHand,
        CardInstance selectedForBiomass)
    {
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.SubmitPendingCardChoice(
            scenario.Active,
            selectedForHand));
        Assert.True(scenario.Game.SubmitPendingCardChoice(
            scenario.Active,
            selectedForBiomass));
    }

    private static PrimalScenario ReadyScenario(
        IReadOnlyList<CardInstance> topToBottom,
        bool controlDinosaur = false,
        bool opponentControlsDinosaur = false)
    {
        PlayerState first = new PlayerState(CreateGameDeck(131500));
        PlayerState second = new PlayerState(CreateGameDeck(131600));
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
        active.Deck = DeckWithTopToBottom(topToBottom);

        if (controlDinosaur)
        {
            Assert.True(game.Board.AddCardToBoard(
                active,
                CreateDinosaur(131700),
                BiomeType.Tundra));
        }
        if (opponentControlsDinosaur)
        {
            Assert.True(game.Board.AddCardToBoard(
                opponent,
                CreateDinosaur(131701),
                BiomeType.Tundra));
        }

        CardInstance instant = CreatePrimalInstant(131400);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(5));
        return new PrimalScenario(game, active, opponent, instant);
    }

    private static CardInstance[] CreateTopToBottom(int firstId, int count)
    {
        return Enumerable.Range(0, count)
            .Select(index => CreateDinosaur(firstId + index))
            .ToArray();
    }

    private static Deck DeckWithTopToBottom(
        IReadOnlyList<CardInstance> topToBottom)
    {
        Deck deck = new Deck();
        for (int index = topToBottom.Count - 1; index >= 0; index--)
        {
            Assert.True(deck.Push(topToBottom[index]));
        }
        return deck;
    }

    private static Deck CreateGameDeck(int firstId)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstId + index)));
        }
        return deck;
    }

    private static CardInstance CreatePrimalInstant(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Primal Instinct",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { "primal-instinct-effect" }
        };
        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateDinosaur(long instanceId)
    {
        DinoCardData data = new DinoCardData(
            "Primal Instinct Dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            1,
            5,
            2,
            1,
            2,
            -1,
            "primal-instinct-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string> { Traits.Herbivore },
            new List<KeywordType>());
        return new CardInstance(data, instanceId);
    }

    private sealed record PrimalScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Instant);
}
