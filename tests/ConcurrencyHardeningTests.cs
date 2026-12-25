using System.Collections.Concurrent;
using Xunit;

public sealed class ConcurrencyHardeningTests
{
    private const int StormSize = 100;

    [Fact(DisplayName = "A shared ID generator produces unique IDs under storm load")]
    public void SharedIDGeneratorProducesUniqueIDsUnderStormLoad()
    {
        var generator = new CardInstanceIDGenerator();
        var ids = new ConcurrentBag<long>();

        Parallel.For(
            0,
            StormSize,
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
            _ =>
            {
                for (int call = 0; call < 1_000; call++)
                {
                    ids.Add(generator.GetNextID());
                }
            });

        Assert.Equal(100_000, ids.Count);
        Assert.Equal(100_000, ids.Distinct().Count());
        Assert.Equal(1, ids.Min());
        Assert.Equal(100_000, ids.Max());
    }

    [Fact(DisplayName = "A StartGame storm has one accepted transition")]
    public async Task StartGameStormHasOneAcceptedTransition()
    {
        GameFixture fixture = CreateGame();
        StormResult result = await RunStorm(
            StormSize,
            () => fixture.Game.StartGame());

        Assert.Empty(result.Exceptions);
        Assert.Equal(1, result.Successes);
        Assert.Equal(GameInstance.GameStatus.mulligan, fixture.Game.GetCurrentGameStatus);
        Assert.True(fixture.Game.KeepOpeningHand(fixture.First));
        Assert.True(fixture.Game.KeepOpeningHand(fixture.Second));
        Assert.Equal(GameInstance.GameStatus.active, fixture.Game.GetCurrentGameStatus);
        Assert.Equal(7, fixture.First.Hand.Size());
        Assert.Equal(7, fixture.Second.Hand.Size());
        Assert.Equal(53, fixture.First.Deck.Size());
        Assert.Equal(53, fixture.Second.Deck.Size());
    }

    [Fact(DisplayName = "A phase storm serializes valid phase transitions")]
    public async Task PhaseStormSerializesValidPhaseTransitions()
    {
        GameFixture fixture = CreateGame();
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(
            fixture.Game, fixture.First, fixture.Second));

        StormResult result = await RunStorm(
            StormSize,
            () => fixture.Game.AdvancePhase());

        Assert.Empty(result.Exceptions);
        Assert.Equal(4, result.Successes);
        Assert.Equal(GameInstance.GamePhases.Combat, fixture.Game.GetCurrentPhase);
        Assert.Equal(1, fixture.Game.GetTurnCount);
        Assert.Equal(GameInstance.GameStatus.active, fixture.Game.GetCurrentGameStatus);
    }

    [Fact(DisplayName = "Concurrent play of one card is atomic")]
    public async Task ConcurrentPlayOfOneCardIsAtomic()
    {
        GameFixture fixture = CreateGame();
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(
            fixture.Game, fixture.First, fixture.Second));
        AdvanceToMain(fixture.Game);

        PlayerState player = fixture.Game.GetActivePlayer()!;
        CardInstance card = player.Hand.GetCards()[0];
        player.AddBiomass(100);

        StormResult result = await RunStorm(
            StormSize,
            () => fixture.Game.PlayCard(player, card, BiomeType.Plains));

        Assert.Empty(result.Exceptions);
        Assert.Equal(1, result.Successes);
        Assert.False(player.Hand.Contains(card));
        Assert.Equal(1, fixture.Game.Board.GetCardsInPlay().Count(item => item == card));
        Assert.Equal(99, player.GetCurrentBiomass());
    }

    [Fact(DisplayName = "Concurrent Biomass placement of one card is atomic")]
    public async Task ConcurrentBiomassPlacementOfOneCardIsAtomic()
    {
        GameFixture fixture = CreateGame();
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(
            fixture.Game, fixture.First, fixture.Second));
        AdvanceToMain(fixture.Game);

        PlayerState player = fixture.Game.GetActivePlayer()!;
        CardInstance card = player.Hand.GetCards()[0];

        StormResult result = await RunStorm(
            StormSize,
            () => fixture.Game.BiomassCard(player, card));

        Assert.Empty(result.Exceptions);
        Assert.Equal(1, result.Successes);
        Assert.False(player.Hand.Contains(card));
        Assert.Equal(1, player.Biomass.GetCards().Count(item => item == card));
    }

    [Fact(DisplayName = "Concurrent draws do not duplicate or lose cards")]
    public async Task ConcurrentDrawsDoNotDuplicateOrLoseCards()
    {
        GameFixture fixture = CreateGame();
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(
            fixture.Game, fixture.First, fixture.Second));
        PlayerState player = fixture.First;

        StormResult result = await RunStorm(
            StormSize,
            () => player.DrawCard());

        Assert.Empty(result.Exceptions);
        Assert.Equal(53, result.Successes);
        Assert.Equal(0, player.Deck.Size());
        Assert.Equal(60, player.Hand.Size());
        Assert.Equal(
            player.Hand.GetCards().Count,
            player.Hand.GetCards().Select(card => card.GetInstanceID()).Distinct().Count());
    }

    [Fact(DisplayName = "Concurrent priority passes resolve an effect at most once")]
    public async Task ConcurrentPriorityPassesResolveAnEffectAtMostOnce()
    {
        GameFixture fixture = CreateGame();
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(
            fixture.Game, fixture.First, fixture.Second));
        PlayerState active = fixture.Game.GetActivePlayer()!;
        PlayerState opponent = active == fixture.First ? fixture.Second : fixture.First;
        var effect = new CountingEffect(active);

        Assert.True(fixture.Game.AddPendingEffect(effect, active));
        StormResult result = await RunStorm(
            StormSize,
            () => fixture.Game.PassPriority(
                effect.ResolveCount % 2 == 0 ? opponent : active));

        Assert.Empty(result.Exceptions);
        Assert.InRange(effect.ResolveCount, 0, 1);
        Assert.True(effect.ResolveCount == 0 || !fixture.Game.HasPendingEffects());
    }

    private static async Task<StormResult> RunStorm(int count, Func<bool> action)
    {
        var readyCount = 0;
        var allReady = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = new Task<StormOutcome>[count];

        for (int index = 0; index < count; index++)
        {
            tasks[index] = Task.Run(async () =>
            {
                if (Interlocked.Increment(ref readyCount) == count)
                {
                    allReady.SetResult(true);
                }

                await release.Task;
                try
                {
                    return new StormOutcome(action(), null);
                }
                catch (Exception exception)
                {
                    return new StormOutcome(false, exception);
                }
            });
        }

        await allReady.Task.WaitAsync(TimeSpan.FromSeconds(10));
        release.SetResult(true);
        StormOutcome[] outcomes = await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(20));
        return new StormResult(
            outcomes.Count(outcome => outcome.Success),
            outcomes
                .Where(outcome => outcome.Exception != null)
                .Select(outcome => outcome.Exception!)
                .ToList());
    }

    private static void AdvanceToMain(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
    }

    private static GameFixture CreateGame()
    {
        CardCatalog catalog = CreateCatalog();
        DeckList deckList = CreateDeckList();
        var generator = new CardInstanceIDGenerator();
        Deck firstDeck = DeckBuilder.Build(deckList, catalog, generator).Deck!;
        Deck secondDeck = DeckBuilder.Build(deckList, catalog, generator).Deck!;
        var first = new PlayerState(firstDeck);
        var second = new PlayerState(secondDeck);
        return new GameFixture(
            new GameInstance(first, second, generator),
            first,
            second);
    }

    private static CardCatalog CreateCatalog()
    {
        var definitions = new List<DatabaseCardDefinition>();
        for (int cardID = 1; cardID <= 15; cardID++)
        {
            definitions.Add(new DatabaseCardDefinition
            {
                CardID = TestCardIDs.FromInt(cardID),
                Name = $"Concurrency Dinosaur {cardID}",
                CardType = "dinosaur",
                BiomassCost = 1,
                MaxHealth = 5,
                Attack = 3,
                Defense = 2,
                Size = 2,
                SpeciesName = $"Concurrency Species {cardID}",
                TribeName = "Tyrannosaurs",
                Features = new List<DatabaseFeatureDefinition>()
            });
        }

        return new CardCatalog(definitions);
    }

    private static DeckList CreateDeckList()
    {
        var deckList = new DeckList();
        for (int cardID = 1; cardID <= 15; cardID++)
        {
            deckList.AddCard(TestCardIDs.FromInt(cardID), 4);
        }

        return deckList;
    }

    private sealed record GameFixture(
        GameInstance Game,
        PlayerState First,
        PlayerState Second);

    private sealed record StormOutcome(bool Success, Exception? Exception);

    private sealed record StormResult(int Successes, List<Exception> Exceptions);

    private sealed class CountingEffect : PendingEffect
    {
        private int _resolveCount;

        public CountingEffect(PlayerState controller)
            : base(null, controller)
        {
        }

        public int ResolveCount => Volatile.Read(ref _resolveCount);

        public override bool Resolve(GameInstance game)
        {
            Interlocked.Increment(ref _resolveCount);
            return true;
        }
    }
}
