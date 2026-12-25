using Xunit;

public sealed class ScentOnTheWindTests
{
    [Fact]
    public void ScentMappingCreatesEffectAndRejectsCardTarget()
    {
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateScentInstant(126001);
        CardInstance target = CreateDinosaur(126002, carnivore: true);
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.True(factory.TryCreate(instant, controller, null, out InstantEffect? effect));
        Assert.IsType<ScentOnTheWindInstantEffect>(effect);
        Assert.Same(instant, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);

        Assert.False(factory.TryCreate(instant, controller, target, out InstantEffect? targetedEffect));
        Assert.Null(targetedEffect);
    }

    [Fact]
    public void ScentChoiceShowsTopFourInOrderAndLeavesDeckUnchangedUntilSubmission()
    {
        CardInstance[] topToBottom =
        {
            CreateDinosaur(126010, carnivore: true),
            CreateDinosaur(126011),
            CreateDinosaur(126012, carnivore: true),
            CreateDinosaur(126013),
            CreateDinosaur(126014, carnivore: true),
            CreateDinosaur(126015)
        };
        ScentScenario scenario = ReadyScenario(topToBottom);
        CardInstance[] deckBefore = scenario.Active.Deck.GetCards().ToArray();

        PendingCardChoice choice = PlayUntilChoice(scenario);

        Assert.Equal(topToBottom.Take(4), choice.VisibleCards);
        Assert.Equal(new[] { topToBottom[0], topToBottom[2] }, choice.SelectableCards);
        Assert.Equal(deckBefore, scenario.Active.Deck.GetCards());
        Assert.All(topToBottom, card => Assert.Equal(CardZones.Deck, card.GetCurrentZoneName()));
        Assert.Equal(4, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void ChoosingCarnivorePutsItInHandAndOtherLookedAtCardsInTarpits()
    {
        CardInstance[] topToBottom =
        {
            CreateDinosaur(126020, carnivore: true),
            CreateDinosaur(126021),
            CreateDinosaur(126022, carnivore: true),
            CreateDinosaur(126023),
            CreateDinosaur(126024),
            CreateDinosaur(126025)
        };
        ScentScenario scenario = ReadyScenario(topToBottom);
        PlayUntilChoice(scenario);
        CardInstance[] lookedAt = topToBottom.Take(4).ToArray();
        CardInstance selected = topToBottom[2];

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Active, selected));

        Assert.Contains(selected, scenario.Active.Hand.GetCards());
        Assert.Equal(CardZones.Hand, selected.GetCurrentZoneName());
        foreach (CardInstance card in lookedAt.Where(card => card != selected))
        {
            Assert.Contains(card, scenario.Active.Tarpits.GetCards());
            Assert.Equal(CardZones.Tarpits, card.GetCurrentZoneName());
        }
        Assert.Equal(topToBottom.Skip(4).Reverse(), scenario.Active.Deck.GetCards());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.All(lookedAt, card => Assert.Equal(1, CountInPlayerZones(scenario.Active, card)));
    }

    [Fact]
    public void DecliningScentChoiceSendsAllLookedAtCardsToTarpits()
    {
        CardInstance[] topToBottom =
        {
            CreateDinosaur(126030, carnivore: true),
            CreateDinosaur(126031),
            CreateDinosaur(126032, carnivore: true),
            CreateDinosaur(126033),
            CreateDinosaur(126034)
        };
        ScentScenario scenario = ReadyScenario(topToBottom);
        PlayUntilChoice(scenario);

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Active, null));

        foreach (CardInstance card in topToBottom.Take(4))
        {
            Assert.Equal(CardZones.Tarpits, card.GetCurrentZoneName());
            Assert.Contains(card, scenario.Active.Tarpits.GetCards());
            Assert.Equal(1, CountInPlayerZones(scenario.Active, card));
        }
        Assert.Equal(topToBottom.Skip(4).Reverse(), scenario.Active.Deck.GetCards());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void ScentWithNoCarnivoresNeedsNoChoiceAndTarpitsAllFour()
    {
        CardInstance[] topToBottom = Enumerable.Range(0, 4)
            .Select(index => CreateDinosaur(126040 + index))
            .ToArray();
        ScentScenario scenario = ReadyScenario(topToBottom);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant));
        ResolveScent(scenario);

        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.All(topToBottom, card =>
        {
            Assert.Equal(CardZones.Tarpits, card.GetCurrentZoneName());
            Assert.Contains(card, scenario.Active.Tarpits.GetCards());
        });
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.Equal(GameInstance.GameStatus.active, scenario.Game.GetCurrentGameStatus);
    }

    [Fact]
    public void ScentHandlesShortDeckWithoutMovingCardsBelowLookedAtSet()
    {
        CardInstance[] topToBottom =
        {
            CreateDinosaur(126050, carnivore: true),
            CreateDinosaur(126051),
            CreateDinosaur(126052)
        };
        ScentScenario scenario = ReadyScenario(topToBottom);
        PendingCardChoice choice = PlayUntilChoice(scenario);
        Assert.Equal(topToBottom, choice.VisibleCards);

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Active, topToBottom[0]));

        Assert.Equal(CardZones.Hand, topToBottom[0].GetCurrentZoneName());
        Assert.All(topToBottom.Skip(1), card =>
            Assert.Equal(CardZones.Tarpits, card.GetCurrentZoneName()));
        Assert.Empty(scenario.Active.Deck.GetCards());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void ScentHandlesEmptyDeckWithoutFailingOrEndingGame()
    {
        ScentScenario scenario = ReadyScenario(Array.Empty<CardInstance>());

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant));
        ResolveScent(scenario);

        Assert.Empty(scenario.Active.Deck.GetCards());
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(GameInstance.GameStatus.active, scenario.Game.GetCurrentGameStatus);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void InvalidScentChoiceLeavesChoiceAndCardsUnchanged()
    {
        CardInstance[] topToBottom =
        {
            CreateDinosaur(126060, carnivore: true),
            CreateDinosaur(126061),
            CreateDinosaur(126062),
            CreateDinosaur(126063)
        };
        ScentScenario scenario = ReadyScenario(topToBottom);
        PlayUntilChoice(scenario);
        CardInstance outsider = CreateDinosaur(126064, carnivore: true);

        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Active, topToBottom[1]));
        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Active, outsider));

        Assert.NotNull(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.All(topToBottom, card =>
        {
            Assert.Equal(CardZones.Deck, card.GetCurrentZoneName());
            Assert.True(scenario.Active.Deck.Contains(card));
            Assert.False(scenario.Active.Hand.Contains(card));
            Assert.False(scenario.Active.Tarpits.Contains(card));
        });
        Assert.Equal(CardZones.Deck, outsider.GetCurrentZoneName());
    }

    [Fact]
    public void ScentRejectsChoiceWhenLookedAtCardsAreNoLongerOnTop()
    {
        CardInstance[] topToBottom =
        {
            CreateDinosaur(126070, carnivore: true),
            CreateDinosaur(126071),
            CreateDinosaur(126072),
            CreateDinosaur(126073)
        };
        ScentScenario scenario = ReadyScenario(topToBottom);
        PlayUntilChoice(scenario);
        CardInstance replacement = CreateDinosaur(126074);

        Assert.True(scenario.Active.Deck.Remove(topToBottom[0]));
        Assert.True(scenario.Active.Deck.Push(replacement));

        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Active, topToBottom[0]));

        Assert.NotNull(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(CardZones.Deck, topToBottom[0].GetCurrentZoneName());
        Assert.Equal(CardZones.Deck, replacement.GetCurrentZoneName());
        Assert.All(topToBottom.Skip(1), card =>
        {
            Assert.Equal(CardZones.Deck, card.GetCurrentZoneName());
            Assert.True(scenario.Active.Deck.Contains(card));
            Assert.False(scenario.Active.Tarpits.Contains(card));
            Assert.False(scenario.Active.Hand.Contains(card));
        });
    }

    [Fact]
    public void ScentPaysOnceAndMovesEachLookedAtCardToExactlyOneZone()
    {
        CardInstance[] topToBottom =
        {
            CreateDinosaur(126080, carnivore: true),
            CreateDinosaur(126081),
            CreateDinosaur(126082, carnivore: true),
            CreateDinosaur(126083),
            CreateDinosaur(126084),
            CreateDinosaur(126085)
        };
        ScentScenario scenario = ReadyScenario(topToBottom, biomass: 7);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant));
        Assert.Equal(6, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.Equal(6, scenario.Active.GetCurrentBiomass());

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Active, topToBottom[0]));

        Assert.Equal(6, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Single(scenario.Active.Tarpits.GetCards(), card => card == scenario.Instant);
        Assert.All(topToBottom.Take(4), card => Assert.Equal(1, CountInPlayerZones(scenario.Active, card)));
        Assert.Equal(topToBottom.Skip(4).Reverse(), scenario.Active.Deck.GetCards());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    private static PendingCardChoice PlayUntilChoice(ScentScenario scenario)
    {
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        return Assert.IsType<PendingCardChoice>(scenario.Game.GetPendingCardChoice(scenario.Active));
    }

    private static void ResolveScent(ScentScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static ScentScenario ReadyScenario(
        IReadOnlyList<CardInstance> topToBottom,
        int biomass = 5)
    {
        PlayerState first = new PlayerState(CreateGameDeck(126500));
        PlayerState second = new PlayerState(CreateGameDeck(126600));
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;

        active.Deck = DeckWithTopToBottom(topToBottom);
        CardInstance instant = CreateScentInstant(126400);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(biomass));
        return new ScentScenario(game, active, opponent, instant);
    }

    private static Deck DeckWithTopToBottom(IReadOnlyList<CardInstance> topToBottom)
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

    private static CardInstance CreateScentInstant(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Scent on the Wind",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { "scent-on-the-wind-effect" }
        };
        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateDinosaur(long instanceId, bool carnivore = false)
    {
        DinoCardData data = new DinoCardData(
            "Scent Selection Dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            1,
            5,
            2,
            1,
            2,
            -1,
            "scent-selection-dinosaur",
            (int)TribeType.Tyrannosaurs,
            carnivore ? new List<string> { Traits.Carnivore } : new List<string> { Traits.Herbivore },
            new List<KeywordType>());
        return new CardInstance(data, instanceId);
    }

    private static int CountInPlayerZones(PlayerState player, CardInstance card)
    {
        return new[] { player.Deck, player.Hand, player.Tarpits, player.Exile, player.Biomass }
            .Count(zone => zone.Contains(card));
    }

    private sealed record ScentScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Instant);
}
