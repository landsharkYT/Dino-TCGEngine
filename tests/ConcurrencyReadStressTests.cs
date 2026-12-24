using System.Collections.Concurrent;
using System.Text.Json;
using Xunit;

public sealed class ConcurrencyReadStressTests
{
    [Fact(DisplayName = "Shared CardCatalog reads remain stable during parallel deck builds")]
    public void SharedCardCatalogReadsRemainStableDuringParallelDeckBuilds()
    {
        CardCatalog catalog = CreateCatalog();
        DeckList deckList = CreateDeckList();
        var failures = new ConcurrentBag<string>();

        Parallel.For(
            0,
            250,
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
            index =>
            {
                try
                {
                    IReadOnlyList<DatabaseCardDefinition> definitions =
                        catalog.GetAllDefinitions();
                    if (definitions.Count != 15 ||
                        definitions.Select(definition => definition.CardID).Distinct().Count() != 15)
                    {
                        failures.Add($"read={index}: catalog snapshot was inconsistent");
                        return;
                    }

                    foreach (DatabaseCardDefinition definition in definitions)
                    {
                        if (!catalog.TryGetDefinition(definition.CardID, out DatabaseCardDefinition? found) ||
                            !ReferenceEquals(definition, found))
                        {
                            failures.Add($"read={index}: lookup did not return the catalog definition");
                            return;
                        }
                    }

                    DeckBuildResult result = DeckBuilder.Build(
                        deckList,
                        catalog,
                        new CardInstanceIDGenerator());
                    if (!result.IsSuccess || result.Deck == null || result.Deck.Size() != 60)
                    {
                        failures.Add($"read={index}: deck build failed");
                    }
                }
                catch (Exception exception)
                {
                    failures.Add(
                        $"read={index}: {exception.GetType().Name}: {exception.Message}");
                }
            });

        Assert.Empty(failures);
    }

    [Fact(DisplayName = "Concurrent database file reads return identical catalogs")]
    public void ConcurrentDatabaseFileReadsReturnIdenticalCatalogs()
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            $"dino-concurrent-catalog-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, CreateCatalogJson());

        try
        {
            var failures = new ConcurrentBag<string>();
            var counts = new ConcurrentBag<int>();
            var IDs = new ConcurrentBag<string>();
            var reader = new DatabaseCardReader();

            Parallel.For(
                0,
                100,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
                index =>
                {
                    try
                    {
                        IReadOnlyList<DatabaseCardDefinition> definitions =
                            reader.LoadFromFile(path);
                        counts.Add(definitions.Count);
                        IDs.Add(string.Join(
                            ",",
                            definitions
                                .Select(definition => definition.CardID)
                                .OrderBy(id => id)));
                    }
                    catch (Exception exception)
                    {
                        failures.Add(
                            $"read={index}: {exception.GetType().Name}: {exception.Message}");
                    }
                });

            Assert.Empty(failures);
            Assert.Equal(100, counts.Count);
            Assert.All(counts, count => Assert.Equal(15, count));
            Assert.Single(IDs.Distinct());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact(DisplayName = "Shared catalog reads remain isolated from game mutations")]
    public async Task SharedCatalogReadsRemainIsolatedFromGameMutations()
    {
        CardCatalog catalog = CreateCatalog();
        DeckList deckList = CreateDeckList();
        var failures = new ConcurrentBag<string>();

        Task[] tasks = Enumerable.Range(0, 100)
            .Select(index => Task.Run(() =>
            {
                try
                {
                    var generator = new CardInstanceIDGenerator();
                    Deck firstDeck = DeckBuilder.Build(deckList, catalog, generator).Deck!;
                    Deck secondDeck = DeckBuilder.Build(deckList, catalog, generator).Deck!;
                    var first = new PlayerState(firstDeck);
                    var second = new PlayerState(secondDeck);
                    var game = new GameInstance(first, second, generator);

                    if (!game.StartGame() || first.Hand.Size() != 7 || second.Hand.Size() != 7)
                    {
                        failures.Add($"game={index}: game did not start correctly");
                        return;
                    }

                    if (catalog.Count() != 15 ||
                        catalog.GetAllDefinitions().Any(definition => definition.CardID == Guid.Empty))
                    {
                        failures.Add($"game={index}: shared catalog changed during game mutation");
                    }
                }
                catch (Exception exception)
                {
                    failures.Add(
                        $"game={index}: {exception.GetType().Name}: {exception.Message}");
                }
            }))
            .ToArray();

        await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Empty(failures);
    }

    private static CardCatalog CreateCatalog()
    {
        var definitions = Enumerable.Range(1, 15)
            .Select(number => new DatabaseCardDefinition
            {
                CardID = TestCardIDs.FromInt(number),
                Name = $"Concurrency Read Dinosaur {number}",
                CardType = "dinosaur",
                BiomassCost = 1,
                MaxHealth = 5,
                Attack = 3,
                Defense = 2,
                Size = 2,
                SpeciesName = $"Concurrency Read Species {number}",
                TribeName = "Tyrannosaurs",
                Features = new List<DatabaseFeatureDefinition>()
            })
            .ToArray();
        return new CardCatalog(definitions);
    }

    private static DeckList CreateDeckList()
    {
        var deckList = new DeckList();
        for (int number = 1; number <= 15; number++)
        {
            Assert.True(deckList.AddCard(TestCardIDs.FromInt(number), 4));
        }

        return deckList;
    }

    private static string CreateCatalogJson()
    {
        var cards = Enumerable.Range(1, 15)
            .Select(number => new
            {
                id = TestCardIDs.FromInt(number),
                slug = $"concurrent-read-{number}",
                name = $"Concurrent Read {number}",
                biomassCost = 1,
                cardType = "dinosaur",
                status = "active",
                boosterPackNumbers = Array.Empty<int>(),
                dinosaur = new
                {
                    hp = 5,
                    atk = 3,
                    def = 2,
                    size = 2,
                    species = $"Concurrent Read Species {number}"
                },
                features = Array.Empty<object>()
            })
            .ToArray();

        var species = Enumerable.Range(1, 15)
            .Select(number => new
            {
                name = $"Concurrent Read Species {number}",
                speciesFamily = "Tyrannosaurs"
            })
            .ToArray();

        return JsonSerializer.Serialize(new
        {
            schemaVersion = 3,
            exportedAt = "2026-01-01T00:00:00Z",
            features = Array.Empty<object>(),
            speciesFamilies = new[] { new { name = "Tyrannosaurs" } },
            species,
            cards
        });
    }
}
