using Xunit;

public sealed class FossilScourAndForagingInstinctTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FossilScourMillsOnceAndCanExileOnlyANewlyMilledDinosaur(bool exile)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        Assert.True(opponent.TryMillTopCardsToTarpits(1, out IReadOnlyList<CardInstance> earlierMilledCards));
        CardInstance instant = GameEngineCliHarness.InHand(active, CreateInstant("fossil-scour-effect"));
        CardInstance nonDinosaur = CreateInstant("other-effect");
        Assert.True(opponent.Deck.Push(nonDinosaur));
        CardInstance[] expectedCards = opponent.Deck.GetCards().Reverse().Take(4).ToArray();
        int startingDeckSize = opponent.Deck.Size();

        Assert.True(game.OpenResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant));
        BeachedTestFixtures.ResolveTopEffect(game);

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active));
        Assert.True(choice.AllowsNoSelection);
        Assert.Equal(expectedCards, choice.VisibleCards);
        Assert.Equal(expectedCards.Skip(1), choice.SelectableCards);
        Assert.Null(game.GetPendingCardChoice(opponent));
        Assert.False(game.SubmitPendingCardChoice(active, earlierMilledCards[0]));
        Assert.False(game.SubmitPendingCardChoice(active, nonDinosaur));
        Assert.False(game.SubmitPendingCardChoice(opponent, expectedCards[1]));
        Assert.True(instant.IsOnStack());

        CardInstance selected = expectedCards[1];
        Assert.True(game.SubmitPendingCardChoice(active, exile ? selected : null));
        Assert.Null(game.GetPendingCardChoice(active));
        Assert.Equal(startingDeckSize - 4, opponent.Deck.Size());
        Assert.Equal(exile, opponent.Exile.Contains(selected));
        Assert.Equal(!exile, opponent.Tarpits.Contains(selected));
        Assert.Equal(exile ? "exile" : CardZones.Tarpits, selected.GetCurrentZoneName());
        Assert.Contains(instant, active.Tarpits.GetCards());
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FossilScourResolvesWithoutAChoiceWhenNoDinosaursAreMilled(bool emptyDeck)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        Assert.True(opponent.TryMillTopCardsToTarpits(opponent.Deck.Size(), out _));
        CardInstance nonDinosaur = CreateInstant("other-effect");
        if (!emptyDeck)
        {
            Assert.True(opponent.Deck.Push(nonDinosaur));
        }

        CardInstance instant = GameEngineCliHarness.InHand(active, CreateInstant("fossil-scour-effect"));
        Assert.True(game.OpenResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant));
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Empty(opponent.Deck.GetCards());
        Assert.Equal(!emptyDeck, opponent.Tarpits.Contains(nonDinosaur));
        Assert.Null(game.GetPendingCardChoice(active));
        Assert.False(game.HasPendingEffects());
        Assert.Equal(GameInstance.GameStatus.active, game.GetCurrentGameStatus);
        Assert.Contains(instant, active.Tarpits.GetCards());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ForagingInstinctPrivatelyOffersToPutTheTopCardOnTheBottom(bool putOnBottom)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Attach(game, active, host, "foraging-instinct-effect");
        IReadOnlyList<CardInstance> initialDeck = active.Deck.GetCards();
        CardInstance top = initialDeck[^1];

        Assert.True(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(top, Assert.Single(choice.VisibleCards));
        Assert.Same(top, Assert.Single(choice.SelectableCards));
        AgentObservation activeView = game.GetAgentObservationFor(active, AgentDecisionKind.PendingCardChoice);
        Assert.NotNull(activeView.PendingCardChoice);
        Assert.Equal(top.GetInstanceID(), Assert.Single(activeView.PendingCardChoice.Cards).InstanceId);
        Assert.Null(game.GetAgentObservationFor(opponent, AgentDecisionKind.ResponsePriority).PendingCardChoice);
        Assert.False(game.SubmitPendingCardChoice(opponent, top));
        Assert.False(game.SubmitPendingCardChoice(active, initialDeck[0]));

        Assert.True(game.SubmitPendingCardChoice(active, putOnBottom ? top : null));
        IEnumerable<CardInstance> expectedDeck = putOnBottom ? initialDeck.Take(initialDeck.Count - 1).Prepend(top) : initialDeck;
        Assert.Equal(expectedDeck, active.Deck.GetCards());
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void ForagingInstinctResolvesWithoutAChoiceOnAnEmptyDeck()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState active, out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Attach(game, active, host, "foraging-instinct-effect");
        Assert.True(active.TryMillTopCardsToTarpits(active.Deck.Size(), out _));

        Assert.True(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Null(game.GetPendingCardChoice(active));
        Assert.False(game.HasPendingEffects());
        Assert.Equal(GameInstance.GameStatus.active, game.GetCurrentGameStatus);
    }
    private static CardInstance CreateInstant(string abilityKey)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(abilityKey, TestCardIDs.FromInt((int)id), 0, -1, CardType.Instant)
        {
            AbilityKeys = new[] { abilityKey }
        };
        return new CardInstance(data, id);
    }
}
