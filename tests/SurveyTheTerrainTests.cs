using System.Reflection;
using System.Text.Json;
using Xunit;

public sealed class SurveyTheTerrainTests
{
    [Theory]
    [InlineData(false, CardType.Instant)]
    [InlineData(true, CardType.Adaptation)]
    [InlineData(false, CardType.Phenomenon)]
    public void OnlyChooserSeesOptionsAndBothPlayersSeeExactlyOneReveal(bool secondPlayer, CardType selectedType)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        PlayerState chooser = secondPlayer ? fixture.Second : fixture.First;
        PlayerState observer = secondPlayer ? fixture.First : fixture.Second;
        CardInstance[] options = { GameEngineCliHarness.Effect(CardType.Instant), GameEngineCliHarness.Effect(CardType.Adaptation), GameEngineCliHarness.Effect(CardType.Phenomenon) };
        foreach (CardInstance option in options)
        {
            Assert.True(chooser.Deck.Push(option));
        }
        CardInstance chosen = options.Single(card => card.GetCardType() == selectedType);
        CardInstance dinosaur = chooser.Deck.GetCards().First(card => card.GetCardType() == CardType.Dino);
        CardInstance instant = PlaySurvey(game, chooser);
        ShuffleTrackingRandom random = TrackShuffle(game);

        BeachedTestFixtures.ResolveTopEffect(game);

        AgentObservation privateView = game.GetAgentObservationFor(chooser, AgentDecisionKind.PendingCardChoice);
        Assert.NotNull(privateView.PendingCardChoice);
        Assert.Equal(options.Select(card => card.GetInstanceID()), privateView.PendingCardChoice.Cards.Select(card => card.InstanceId));
        Assert.Null(game.GetAgentObservationFor(observer, AgentDecisionKind.ResponsePriority).PendingCardChoice);
        IReadOnlyList<PublicCardReveal> before = game.GetPublicCardReveals();
        Assert.Empty(before);
        Assert.Equal(0, random.Calls);
        Assert.False(game.SubmitPendingCardChoice(observer, chosen));
        Assert.False(game.SubmitPendingCardChoice(chooser, dinosaur));
        Assert.True(game.SubmitPendingCardChoice(chooser, chosen));

        Assert.Empty(before);
        Assert.Equal(CardZones.Hand, chosen.GetCurrentZoneName());
        Assert.Contains(chosen, chooser.Hand.GetCards());
        Assert.DoesNotContain(chosen, chooser.Deck.GetCards());
        Assert.Equal(chooser.Deck.Size() - 1, random.Calls);
        PublicCardReveal expected = new PublicCardReveal(game.GetTurnCount, secondPlayer ? 2 : 1, chosen.GetInstanceID(), chosen.GetCardName());
        foreach (PlayerState viewer in new[] { chooser, observer })
        {
            AgentObservation after = game.GetAgentObservationFor(viewer, AgentDecisionKind.ResponsePriority);
            Assert.Equal(expected, Assert.Single(after.PublicCardReveals));
            Assert.Null(after.PendingCardChoice);
            string view = new GameStatePrinter().RenderPlayerView(game, viewer, fixture.First, fixture.Second);
            Assert.Contains($"Revealed on turn {expected.Turn}: Player {expected.PlayerNumber} showed ID {expected.InstanceID} | {expected.CardName}", view);
        }

        AgentObservation observerView = game.GetAgentObservationFor(observer, AgentDecisionKind.ResponsePriority);
        using JsonDocument json = JsonDocument.Parse(JsonSerializer.Serialize(observerView, AgentProtocolJson.CreateOptions()));
        Assert.Equal(expected.CardName, Assert.Single(json.RootElement.GetProperty("publicCardReveals").EnumerateArray()).GetProperty("cardName").GetString());
        Assert.DoesNotContain(chosen.GetInstanceID(), observerView.Opponent.HandCards.Select(card => card.InstanceId));
        Assert.False(game.SubmitPendingCardChoice(chooser, chosen));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Single(game.GetPublicCardReveals());
        Assert.Single(chooser.Tarpits.GetCards(), card => card == instant);
        Assert.Equal(chooser.Deck.Size() - 1, random.Calls);
    }
    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void DecliningOrHavingNoEligibleCardStillFinishesTheSearch(bool emptyDeck, bool eligibleCard)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        PlayerState chooser = fixture.Active;
        if (emptyDeck)
        {
            Assert.True(chooser.TryMillTopCardsToTarpits(chooser.Deck.Size(), out _));
        }
        if (eligibleCard)
        {
            Assert.True(chooser.Deck.Push(GameEngineCliHarness.Effect(CardType.Adaptation)));
        }
        IReadOnlyList<CardInstance> before = chooser.Deck.GetCards();
        CardInstance instant = PlaySurvey(game, chooser);
        int handCount = chooser.Hand.Size();
        ShuffleTrackingRandom random = TrackShuffle(game);

        BeachedTestFixtures.ResolveTopEffect(game);

        if (eligibleCard)
        {
            Assert.True(Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(chooser)).AllowsNoSelection);
            Assert.True(game.SubmitPendingCardChoice(chooser, null));
        }

        IReadOnlyList<CardInstance> after = chooser.Deck.GetCards();
        Assert.Equal(before.Count, after.Count);
        Assert.Equal(before.OrderBy(card => card.GetInstanceID()), after.OrderBy(card => card.GetInstanceID()));
        Assert.Equal(Math.Max(0, before.Count - 1), random.Calls);
        Assert.Equal(handCount, chooser.Hand.Size());
        Assert.Empty(game.GetPublicCardReveals());
        Assert.Null(game.GetPendingCardChoice(chooser));
        Assert.False(game.HasPendingEffects());
        Assert.Contains(instant, chooser.Tarpits.GetCards());
    }
    private static CardInstance PlaySurvey(GameInstance game, PlayerState chooser)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Survey the Terrain", TestCardIDs.FromInt((int)id), 0, -1, CardType.Instant)
        {
            AbilityKeys = new[] { "survey-the-terrain-effect" }
        };
        CardInstance instant = GameEngineCliHarness.InHand(chooser, new CardInstance(data, id));
        Assert.True(game.OpenResponseWindow(chooser));
        Assert.True(game.PlayMappedInstant(chooser, instant));
        return instant;
    }
    private static ShuffleTrackingRandom TrackShuffle(GameInstance game)
    {
        ShuffleTrackingRandom random = new ShuffleTrackingRandom();
        FieldInfo? field = typeof(GameInstance).GetField("_random", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        field.SetValue(game, random);
        return random;
    }
    private sealed class ShuffleTrackingRandom : Random
    {
        public int Calls { get; private set; }

        public override int Next(int maxValue)
        {
            Calls++;
            return 0;
        }
    }
}
