using System.Collections.Concurrent;
using Xunit;

public sealed class ConcurrencyApiAuditTests
{
    [Fact(DisplayName = "All public GameInstance mutators reject invalid concurrent commands safely")]
    public async Task AllPublicMutatorsRejectInvalidConcurrentCommandsSafely()
    {
        GameFixture fixture = CreateStartedGame();
        PlayerState player = fixture.Game.GetActivePlayer()!;
        var calls = new Dictionary<string, Func<bool>>
        {
            ["PlayUnearthed"] = () => fixture.Game.PlayUnearthed(null!, null!, BiomeType.None),
            ["MigrateCard"] = () => fixture.Game.MigrateCard(null!, null!, BiomeType.None),
            ["PlayBiomassCard"] = () => fixture.Game.PlayBiomassCard(null!, null!, BiomeType.None),
            ["DeclareAttackers"] = () => fixture.Game.DeclareAttackers(null!, null!),
            ["DeclareBlocker"] = () => fixture.Game.DeclareBlocker(null!, null!, null!),
            ["FinishBlockerDeclaration"] = fixture.Game.FinishBlockerDeclaration,
            ["ResolveCombat"] = fixture.Game.ResolveCombat,
            ["UseRepair"] = () => fixture.Game.UseRepair(null!, null!, null!),
            ["UseRunner"] = () => fixture.Game.UseRunner(null!, null!, BiomeType.None),
            ["UseScavenge"] = () => fixture.Game.UseScavenge(null!, null!, null!),
            ["AddPendingEffect"] = () => fixture.Game.AddPendingEffect(null!, null!),
            ["OpenResponseWindow"] = () => fixture.Game.OpenResponseWindow(null!),
            ["PlayInstant"] = () => fixture.Game.PlayInstant(null!, null!, null!)
        };

        foreach ((string name, Func<bool> call) in calls)
        {
            ConcurrentCallResult result = await RunConcurrentCalls(call, 100);
            Assert.Empty(result.Exceptions);
            Assert.Equal(
                0,
                result.Successes);
            Assert.True(
                fixture.Game.GetCurrentGameStatus == GameInstance.GameStatus.active,
                $"{name} should not end the game when called with invalid inputs.");
        }

        Assert.NotNull(player);
    }

    [Fact(DisplayName = "Concurrent response-window opening has one stable result")]
    public async Task ConcurrentResponseWindowOpeningHasOneStableResult()
    {
        GameFixture fixture = CreateStartedGame();
        PlayerState active = fixture.Game.GetActivePlayer()!;

        ConcurrentCallResult result = await RunConcurrentCalls(
            () => fixture.Game.OpenResponseWindow(active),
            100);

        Assert.Empty(result.Exceptions);
        Assert.Equal(1, result.Successes);
        Assert.True(fixture.Game.IsResponseWindowOpen());
        Assert.Same(active, fixture.Game.GetPriorityPlayer());
    }

    private static async Task<ConcurrentCallResult> RunConcurrentCalls(
        Func<bool> call,
        int count)
    {
        var ready = 0;
        var allReady = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = new Task<CallResult>[count];

        for (int index = 0; index < count; index++)
        {
            tasks[index] = Task.Run(async () =>
            {
                if (Interlocked.Increment(ref ready) == count)
                {
                    allReady.SetResult(true);
                }

                await release.Task;
                try
                {
                    return new CallResult(call(), null);
                }
                catch (Exception exception)
                {
                    return new CallResult(false, exception);
                }
            });
        }

        await allReady.Task.WaitAsync(TimeSpan.FromSeconds(10));
        release.SetResult(true);
        CallResult[] results = await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(20));
        return new ConcurrentCallResult(
            results.Count(result => result.Success),
            results
                .Where(result => result.Exception != null)
                .Select(result => result.Exception!)
                .ToList());
    }

    private static GameFixture CreateStartedGame()
    {
        var definitions = new List<DatabaseCardDefinition>();
        for (int cardID = 1; cardID <= 15; cardID++)
        {
            definitions.Add(new DatabaseCardDefinition
            {
                CardID = TestCardIDs.FromInt(cardID),
                Name = $"API Audit Dinosaur {cardID}",
                CardType = "dinosaur",
                BiomassCost = 1,
                MaxHealth = 5,
                Attack = 3,
                Defense = 2,
                Size = 2,
                SpeciesName = $"API Audit Species {cardID}",
                TribeName = "Tyrannosaurs",
                Features = new List<DatabaseFeatureDefinition>()
            });
        }

        var deckList = new DeckList();
        for (int cardID = 1; cardID <= 15; cardID++)
        {
            deckList.AddCard(TestCardIDs.FromInt(cardID), 4);
        }

        var catalog = new CardCatalog(definitions);
        var generator = new CardInstanceIDGenerator();
        Deck firstDeck = DeckBuilder.Build(deckList, catalog, generator).Deck!;
        Deck secondDeck = DeckBuilder.Build(deckList, catalog, generator).Deck!;
        var first = new PlayerState(firstDeck);
        var second = new PlayerState(secondDeck);
        var game = new GameInstance(first, second, generator);
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        return new GameFixture(game, first, second);
    }

    private sealed record GameFixture(
        GameInstance Game,
        PlayerState First,
        PlayerState Second);

    private sealed record CallResult(bool Success, Exception? Exception);

    private sealed record ConcurrentCallResult(
        int Successes,
        List<Exception> Exceptions);
}
