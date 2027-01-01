using Xunit;

public sealed class RiverbankErosionTests
{
    [Fact]
    public void EachUpkeepPlayerCanDeclineAnErosionAttachedToTheSameHost()
    {
        GameInstance game = StartGame(out PlayerState firstUpkeep, out PlayerState secondUpkeep, out CardInstance erosion);

        DeclineMill(game, firstUpkeep, secondUpkeep, erosion);
        GameTestSetup.AdvanceEmptyTurns(game, game.GetTurnCount + 1);
        Assert.Same(secondUpkeep, game.GetActivePlayer());
        DeclineMill(game, secondUpkeep, firstUpkeep, erosion);
    }
    [Fact]
    public void MillingTheLastTwoCardsWithNoEligibleReturnEndsTheEffect()
    {
        GameInstance game = StartGame(out PlayerState player, out _, out CardInstance erosion);
        TrimDeck(player, 2);
        CardInstance[] expectedMilled = player.Deck.GetCards().Reverse().ToArray();

        BeginMillChoice(game, player, erosion);
        Assert.True(game.SubmitPendingCardChoice(player, erosion));

        Assert.Equal(0, player.Deck.Size());
        Assert.Equal(expectedMilled, player.Tarpits.GetCards());
        Assert.Null(game.GetPendingCardChoice(player));
        Assert.False(game.HasPendingEffects());
        Assert.Equal(GameInstance.GameStatus.active, game.GetCurrentGameStatus);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UpkeepPlayerCanReturnAnAdaptationMilledByErosionOrDecline(bool returnAdaptation)
    {
        GameInstance game = StartGame(out PlayerState player, out _, out CardInstance erosion);
        CardInstance eligible = AddAdaptationToDeck(player, 2);
        CardInstance expensive = AddAdaptationToDeck(player, 3);
        int deckCount = player.Deck.Size();

        BeginMillChoice(game, player, erosion);
        Assert.True(game.SubmitAgentAction(player, new AgentAction
        {
            Type = AgentActionKind.SubmitPendingCardChoice,
            SelectedCardInstanceId = erosion.GetInstanceID()
        }));

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(player));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(eligible, Assert.Single(choice.SelectableCards));
        Assert.True(game.SubmitAgentAction(player, new AgentAction
        {
            Type = AgentActionKind.SubmitPendingCardChoice,
            SelectedCardInstanceId = returnAdaptation ? eligible.GetInstanceID() : null
        }));

        Assert.Equal(deckCount - 2, player.Deck.Size());
        Assert.Contains(expensive, player.Tarpits.GetCards());
        Assert.Equal(!returnAdaptation, player.Tarpits.Contains(eligible));
        Assert.Equal(returnAdaptation, player.Hand.Contains(eligible));
        Assert.Equal(returnAdaptation ? CardZones.Hand : CardZones.Tarpits, eligible.GetCurrentZoneName());
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void DeckWithFewerThanTwoCardsAtUpkeepDoesNotQueueErosion(int deckSize)
    {
        GameInstance game = StartGame(out PlayerState player, out _, out _);
        TrimDeck(player, deckSize);

        Assert.True(game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.False(game.HasPendingEffects());
        Assert.Null(game.GetPendingCardChoice(player));
        Assert.Equal(deckSize, player.Deck.Size());
    }
    private static GameInstance StartGame(out PlayerState upkeepPlayer, out PlayerState opponent, out CardInstance erosion)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out upkeepPlayer, out opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        erosion = AdaptationAbilityTestFixtures.Attach(game, opponent, host, "riverbank-erosion-effect");
        return game;
    }
    private static void DeclineMill(GameInstance game, PlayerState player, PlayerState otherPlayer, CardInstance erosion)
    {
        int deckCount = player.Deck.Size();
        BeginMillChoice(game, player, erosion);
        Assert.Null(game.GetPendingCardChoice(otherPlayer));
        Assert.False(game.SubmitPendingCardChoice(otherPlayer, erosion));

        Assert.True(game.SubmitPendingCardChoice(player, null));
        Assert.Equal(deckCount, player.Deck.Size());
        Assert.Empty(player.Tarpits.GetCards());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    private static void BeginMillChoice(GameInstance game, PlayerState player, CardInstance erosion)
    {
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(player));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(erosion, Assert.Single(choice.SelectableCards));
    }
    private static CardInstance AddAdaptationToDeck(PlayerState player, int printedCost)
    {
        long id = AdaptationAbilityTestFixtures.NextInstanceId();
        CardInstance adaptation = new CardInstance(new EffectCardData("Test Adaptation", TestCardIDs.FromInt((int)id), printedCost, -1, CardType.Adaptation), id);
        Assert.True(player.Deck.Push(adaptation));
        return adaptation;
    }
    private static void TrimDeck(PlayerState player, int size)
    {
        while (player.Deck.Size() > size)
        {
            player.Deck.Pop();
        }
    }
}
