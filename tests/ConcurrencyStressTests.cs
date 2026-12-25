using System.Collections.Concurrent;
using Xunit;

public sealed class ConcurrencyStressTests
{
    private const int WaveCount = 10;
    private const int GamesPerWave = 100;

    [Fact(DisplayName = "Parallel independent games remain isolated")]
    public void ParallelIndependentGamesRemainIsolated()
    {
        CardCatalog catalog = CreateCatalog();
        DeckList deckList = CreateDeckList();
        var failures = new ConcurrentBag<string>();
        var snapshots = new ConcurrentBag<GameSnapshot>();

        for (int wave = 0; wave < WaveCount; wave++)
        {
            int currentWave = wave;
            Parallel.For(
                0,
                GamesPerWave,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = Environment.ProcessorCount
                },
                gameIndex =>
                {
                    try
                    {
                        GameSnapshot snapshot = BuildAndStartGame(
                            catalog,
                            deckList,
                            currentWave,
                            gameIndex);
                        snapshots.Add(snapshot);
                    }
                    catch (Exception exception)
                    {
                        failures.Add(
                            $"wave={currentWave}, game={gameIndex}: " +
                            $"{exception.GetType().Name}: {exception.Message}");
                    }
                });
        }

        Assert.True(
            failures.IsEmpty,
            "Independent-game stress failures:\n" +
            string.Join("\n", failures.Take(20)));
        Assert.Equal(WaveCount * GamesPerWave, snapshots.Count);

        var allCardReferences = new HashSet<CardInstance>();
        foreach (GameSnapshot snapshot in snapshots)
        {
            Assert.Equal(120, snapshot.Cards.Count);
            Assert.Equal(120, snapshot.InstanceIDs.Count);
            Assert.All(snapshot.InstanceIDs, instanceID => Assert.True(instanceID > 0));

            foreach (CardInstance card in snapshot.Cards)
            {
                Assert.True(
                    allCardReferences.Add(card),
                    "A physical CardInstance was shared by two independent games.");
            }
        }
    }

    [Fact(DisplayName = "Shared CardCatalog supports concurrent deck builds")]
    public void SharedCardCatalogSupportsConcurrentDeckBuilds()
    {
        CardCatalog catalog = CreateCatalog();
        DeckList deckList = CreateDeckList();
        var failures = new ConcurrentBag<string>();
        var deckSizes = new ConcurrentBag<int>();

        Parallel.For(
            0,
            WaveCount * GamesPerWave,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount
            },
            buildIndex =>
            {
                try
                {
                    DeckBuildResult result = DeckBuilder.Build(
                        deckList,
                        catalog,
                        new CardInstanceIDGenerator());

                    if (!result.IsSuccess || result.Deck == null)
                    {
                        failures.Add($"build={buildIndex}: deck build failed");
                        return;
                    }

                    IReadOnlyList<CardInstance> cards = result.Deck.GetCards();
                    var instanceIDs = cards.Select(card => card.GetInstanceID()).ToList();
                    if (cards.Count != 60 || instanceIDs.Distinct().Count() != 60)
                    {
                        failures.Add(
                            $"build={buildIndex}: expected 60 cards with unique local IDs");
                        return;
                    }

                    if (cards.Any(card => card.GetSpeciesKey() == null || card.GetTribeID() < 0))
                    {
                        failures.Add($"build={buildIndex}: card metadata was corrupted");
                        return;
                    }

                    deckSizes.Add(cards.Count);
                }
                catch (Exception exception)
                {
                    failures.Add(
                        $"build={buildIndex}: " +
                        $"{exception.GetType().Name}: {exception.Message}");
                }
            });

        Assert.True(
            failures.IsEmpty,
            "Concurrent catalog-build failures:\n" +
            string.Join("\n", failures.Take(20)));
        Assert.Equal(WaveCount * GamesPerWave, deckSizes.Count);
        Assert.All(deckSizes, size => Assert.Equal(60, size));
    }

    [Fact(DisplayName = "Independent game deck mutations remain isolated")]
    public void IndependentGameDeckMutationsRemainIsolated()
    {
        CardCatalog catalog = CreateCatalog();
        DeckList deckList = CreateDeckList();
        var failures = new ConcurrentBag<string>();

        Parallel.For(
            0,
            WaveCount * GamesPerWave,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount
            },
            gameIndex =>
            {
                try
                {
                    GameSnapshot snapshot = BuildAndStartGame(
                        catalog,
                        deckList,
                        gameIndex / GamesPerWave,
                        gameIndex % GamesPerWave);

                    if (!snapshot.PlayerOne.DrawCard() || !snapshot.PlayerTwo.DrawCard())
                    {
                        failures.Add($"game={gameIndex}: independent draw failed");
                        return;
                    }

                    if (snapshot.PlayerOne.Hand.Size() != 8 ||
                        snapshot.PlayerTwo.Hand.Size() != 8 ||
                        snapshot.PlayerOne.Deck.Size() != 52 ||
                        snapshot.PlayerTwo.Deck.Size() != 52)
                    {
                        failures.Add($"game={gameIndex}: deck mutation counts were invalid");
                    }
                }
                catch (Exception exception)
                {
                    failures.Add(
                        $"game={gameIndex}: " +
                        $"{exception.GetType().Name}: {exception.Message}");
                }
            });

        Assert.True(
            failures.IsEmpty,
            "Independent mutation failures:\n" +
            string.Join("\n", failures.Take(20)));
    }

    [Fact(DisplayName = "Concurrent phase commands are serialized")]
    public async Task ConcurrentPhaseCommandsAreSerialized()
    {
        GameSnapshot snapshot = BuildAndStartGame(
            CreateCatalog(),
            CreateDeckList(),
            0,
            0);
        var firstReady = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var secondReady = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Task<bool> first = Task.Run(async () =>
        {
            firstReady.SetResult(true);
            await release.Task;
            return snapshot.Game.AdvancePhase();
        });
        Task<bool> second = Task.Run(async () =>
        {
            secondReady.SetResult(true);
            await release.Task;
            return snapshot.Game.AdvancePhase();
        });

        await Task.WhenAll(firstReady.Task, secondReady.Task)
            .WaitAsync(TimeSpan.FromSeconds(5));
        release.SetResult(true);
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10));

        int accepted = (await first ? 1 : 0) + (await second ? 1 : 0);
        Assert.Equal(2, accepted);
        Assert.Equal(GameInstance.GamePhases.Draw, snapshot.Game.GetCurrentPhase);
    }

    [Fact(DisplayName = "Concurrent StartGame calls have one accepted transition")]
    public async Task ConcurrentStartGameCallsHaveOneAcceptedTransition()
    {
        GameSnapshot snapshot = BuildGame(
            CreateCatalog(),
            CreateDeckList(),
            0,
            0);
        var firstReady = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var secondReady = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Task<bool> first = Task.Run(async () =>
        {
            firstReady.SetResult(true);
            await release.Task;
            return snapshot.Game.StartGame();
        });
        Task<bool> second = Task.Run(async () =>
        {
            secondReady.SetResult(true);
            await release.Task;
            return snapshot.Game.StartGame();
        });

        await Task.WhenAll(firstReady.Task, secondReady.Task)
            .WaitAsync(TimeSpan.FromSeconds(5));
        release.SetResult(true);
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10));

        int accepted = (await first ? 1 : 0) + (await second ? 1 : 0);
        Assert.Equal(1, accepted);
        Assert.Equal(GameInstance.GameStatus.mulligan, snapshot.Game.GetCurrentGameStatus);
        Assert.True(snapshot.Game.KeepOpeningHand(snapshot.PlayerOne));
        Assert.True(snapshot.Game.KeepOpeningHand(snapshot.PlayerTwo));
        Assert.Equal(GameInstance.GameStatus.active, snapshot.Game.GetCurrentGameStatus);
        Assert.Equal(7, snapshot.PlayerOne.Hand.Size());
        Assert.Equal(7, snapshot.PlayerTwo.Hand.Size());
    }

    private static GameSnapshot BuildAndStartGame(
        CardCatalog catalog,
        DeckList deckList,
        int wave,
        int gameIndex)
    {
        GameSnapshot snapshot = BuildGame(catalog, deckList, wave, gameIndex);
        if (!GameTestSetup.StartAndKeepOpeningHands(
            snapshot.Game, snapshot.PlayerOne, snapshot.PlayerTwo))
        {
            throw new InvalidOperationException(
                $"wave={wave}, game={gameIndex}: game start failed");
        }

        return snapshot with
        {
            Cards = CollectCards(snapshot.PlayerOne, snapshot.PlayerTwo),
            InstanceIDs = CollectCards(snapshot.PlayerOne, snapshot.PlayerTwo)
                .Select(card => card.GetInstanceID())
                .ToHashSet()
        };
    }

    private static GameSnapshot BuildGame(
        CardCatalog catalog,
        DeckList deckList,
        int wave,
        int gameIndex)
    {
        var generator = new CardInstanceIDGenerator();
        DeckBuildResult firstBuild = DeckBuilder.Build(deckList, catalog, generator);
        DeckBuildResult secondBuild = DeckBuilder.Build(deckList, catalog, generator);

        if (!firstBuild.IsSuccess || firstBuild.Deck == null ||
            !secondBuild.IsSuccess || secondBuild.Deck == null)
        {
            throw new InvalidOperationException(
                $"wave={wave}, game={gameIndex}: deck construction failed");
        }

        var playerOne = new PlayerState(firstBuild.Deck);
        var playerTwo = new PlayerState(secondBuild.Deck);
        var game = new GameInstance(playerOne, playerTwo, generator);

        List<CardInstance> cards = CollectCards(playerOne, playerTwo);

        return new GameSnapshot(
            game,
            playerOne,
            playerTwo,
            cards,
            cards.Select(card => card.GetInstanceID()).ToHashSet());
    }

    private static List<CardInstance> CollectCards(
        PlayerState playerOne,
        PlayerState playerTwo)
    {
        var cards = new List<CardInstance>();
        cards.AddRange(playerOne.Deck.GetCards());
        cards.AddRange(playerOne.Hand.GetCards());
        cards.AddRange(playerTwo.Deck.GetCards());
        cards.AddRange(playerTwo.Hand.GetCards());
        return cards;
    }

    private static CardCatalog CreateCatalog()
    {
        var definitions = new List<DatabaseCardDefinition>();
        for (int cardID = 1; cardID <= 15; cardID++)
        {
            definitions.Add(new DatabaseCardDefinition
            {
                CardID = TestCardIDs.FromInt(cardID),
                Name = $"Stress Dinosaur {cardID}",
                CardType = "dinosaur",
                BiomassCost = 2,
                MaxHealth = 5,
                Attack = 3,
                Defense = 2,
                Size = 2,
                SpeciesName = $"Stress Species {cardID}",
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

    private sealed record GameSnapshot(
        GameInstance Game,
        PlayerState PlayerOne,
        PlayerState PlayerTwo,
        List<CardInstance> Cards,
        HashSet<long> InstanceIDs);
}
