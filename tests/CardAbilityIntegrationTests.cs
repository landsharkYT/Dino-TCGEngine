using System.Reflection;
using System.Text.Json;
using Xunit;

[Collection("Console output tests")]
public sealed class CardAbilityIntegrationTests
{
    private static readonly Guid FirstCardID = TestCardIDs.FromInt(62201);
    private static readonly Guid SecondCardID = TestCardIDs.FromInt(62202);
    private static readonly object ConsoleLock = new object();

    [Fact]
    public void CardCatalogRejectsMappingForUnknownCardGuid()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(TestCardIDs.FromInt(62299), "repair") });

        Assert.Throws<ArgumentException>(() => new CardCatalog(
            new[] { Definition(FirstCardID, 1) },
            registry));
    }

    [Fact]
    public void CardCatalogAcceptsMappingsForKnownCards()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(FirstCardID, "repair") });
        var catalog = new CardCatalog(
            new[] { Definition(FirstCardID, 1) },
            registry);

        Assert.True(catalog.TryGetAbilities(FirstCardID, out var abilities));
        Assert.Equal(new[] { "repair" }, abilities);
        Assert.True(catalog.CardHasAbility(FirstCardID, "REPAIR"));
    }

    [Fact]
    public void CardAbilityRegistryReturnsAllMappedCardIds()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair", "runner" },
            new[]
            {
                Mapping(FirstCardID, "repair"),
                Mapping(SecondCardID, "runner")
            });

        Assert.Equal(new[] { FirstCardID, SecondCardID }, registry.GetMappedCardIDs());
    }

    [Fact]
    public void MappedCardIdsAreReadOnly()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(FirstCardID, "repair") });
        IReadOnlyList<Guid> ids = registry.GetMappedCardIDs();

        Assert.Throws<NotSupportedException>(() => ((IList<Guid>)ids).Add(SecondCardID));
        Assert.Single(registry.GetMappedCardIDs());
    }

    [Fact]
    public void MappingOrderIsPreserved()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair", "runner", "scavenge" },
            new[]
            {
                Mapping(SecondCardID, "runner", "repair"),
                Mapping(FirstCardID, "scavenge")
            });

        Assert.Equal(new[] { SecondCardID, FirstCardID }, registry.GetMappedCardIDs());
        Assert.True(registry.TryGetAbilities(SecondCardID, out var firstAbilities));
        Assert.Equal(new[] { "runner", "repair" }, firstAbilities);
    }

    [Fact]
    public void MappingKeysAreNormalizedCaseInsensitively()
    {
        var registry = new CardAbilityRegistry(
            new[] { "Repair" },
            new[] { Mapping(FirstCardID, "  repair  ") });

        Assert.True(registry.TryGetAbilities(FirstCardID, out var abilities));
        Assert.Equal(new[] { "repair" }, abilities);
        Assert.True(registry.HasAbility(FirstCardID, "REPAIR"));
        Assert.True(registry.HasAbility(FirstCardID, " repair "));
    }

    [Fact]
    public void MappedAbilityKeysReachCreatedCardInstance()
    {
        var (catalog, deckList) = MappedDeckFixture();

        DeckBuildResult result = DeckBuilder.Build(
            deckList,
            catalog,
            new CardInstanceIDGenerator());

        Assert.True(result.IsSuccess);
        CardInstance card = result.Deck!.GetCards()
            .First(candidate => CardDataID(candidate) == FirstCardID);
        Assert.Equal(new[] { "repair", "runner" }, card.GetCurrentAbilityKeys());
    }

    [Fact]
    public void EveryDeckCopyReceivesTheSameAbilityKeys()
    {
        var (catalog, deckList) = MappedDeckFixture();

        Deck deck = Assert.IsType<Deck>(DeckBuilder.Build(
            deckList,
            catalog,
            new CardInstanceIDGenerator()).Deck);
        CardInstance[] copies = deck.GetCards()
            .Where(card => CardDataID(card) == FirstCardID)
            .ToArray();

        Assert.Equal(4, copies.Length);
        Assert.All(copies, card => Assert.Equal(new[] { "repair", "runner" }, card.GetCurrentAbilityKeys()));
    }

    [Fact]
    public void DeckCopiesStillReceiveUniqueInstanceIds()
    {
        var (catalog, deckList) = MappedDeckFixture();

        Deck deck = Assert.IsType<Deck>(DeckBuilder.Build(
            deckList,
            catalog,
            new CardInstanceIDGenerator()).Deck);
        CardInstance[] copies = deck.GetCards()
            .Where(card => CardDataID(card) == FirstCardID)
            .ToArray();

        Assert.Equal(4, copies.Select(card => card.GetInstanceID()).Distinct().Count());
    }

    [Fact]
    public void UnmappedCardsReceiveNoAbilityKeys()
    {
        var (catalog, deckList) = MappedDeckFixture();

        Deck deck = Assert.IsType<Deck>(DeckBuilder.Build(
            deckList,
            catalog,
            new CardInstanceIDGenerator()).Deck);
        CardInstance unmapped = deck.GetCards()
            .First(card => CardDataID(card) == SecondCardID);

        Assert.Empty(unmapped.GetCurrentAbilityKeys());
    }

    [Fact]
    public void CardFactoryCopiesAbilityKeysWithoutSharingMutableLists()
    {
        var sourceKeys = new List<string> { "repair", "runner" };
        CardInstance card = CardFactory.Create(
            Definition(FirstCardID, 1),
            1,
            FirstCardID,
            abilityKeys: sourceKeys);

        sourceKeys.Clear();
        sourceKeys.Add("scavenge");

        Assert.Equal(new[] { "repair", "runner" }, card.GetCurrentAbilityKeys());
    }

    [Fact]
    public void MutatingTheOriginalAbilityKeyListDoesNotChangeTheCard()
    {
        var sourceKeys = new List<string> { "repair" };
        CardInstance card = CardFactory.Create(
            Definition(FirstCardID, 1),
            2,
            FirstCardID,
            abilityKeys: sourceKeys);

        sourceKeys[0] = "runner";

        Assert.Equal(new[] { "repair" }, card.GetCurrentAbilityKeys());
    }

    [Fact]
    public void GameEngineStartsWithCatalogAndMappings()
    {
        RunWithCatalogFiles(includeMappings: true, mappingCardID: TestCardIDs.FromInt(1), output =>
        {
            Assert.Contains("Loaded 15 card definitions.", output);
            Assert.Contains("Game started.", output);
        });
    }

    [Fact]
    public void GameEngineRejectsMissingMappingsFile()
    {
        RunWithCatalogFiles(includeMappings: false, mappingCardID: null, output =>
        {
            string missingPath = Path.Combine(
                Path.GetTempPath(),
                $"missing-dino-tcg-mappings-{Guid.NewGuid():N}.json");
            string catalogPath = WriteCatalogFile();
            try
            {
                string result = RunEngine(new[] { catalogPath, missingPath });
                Assert.Contains("Catalog loading failed", result);
            }
            finally
            {
                File.Delete(catalogPath);
            }
        });
    }

    [Fact]
    public void GameEngineRejectsMalformedMappingsFile()
    {
        string catalogPath = WriteCatalogFile();
        string mappingPath = WriteFile("{not-json", "dino-tcg-malformed-mappings");
        try
        {
            string output = RunEngine(new[] { catalogPath, mappingPath });
            Assert.Contains("Catalog loading failed", output);
        }
        finally
        {
            File.Delete(catalogPath);
            File.Delete(mappingPath);
        }
    }

    [Fact]
    public void GameEngineRejectsMappingsFromAnotherCatalogSnapshot()
    {
        string catalogPath = WriteCatalogFile();
        string mappingPath = WriteFile(
            $"{{\"{TestCardIDs.FromInt(62999)}\":[\"repair\"]}}",
            "dino-tcg-foreign-mappings");
        try
        {
            string output = RunEngine(new[] { catalogPath, mappingPath });
            Assert.Contains("Catalog loading failed", output);
        }
        finally
        {
            File.Delete(catalogPath);
            File.Delete(mappingPath);
        }
    }

    [Fact]
    public void CatalogOnlyStartupStillWorksForExistingTests()
    {
        string catalogPath = WriteCatalogFile();
        try
        {
            string output = RunEngine(new[] { catalogPath });
            Assert.Contains("Loaded 15 card definitions.", output);
            Assert.Contains("Game started.", output);
        }
        finally
        {
            File.Delete(catalogPath);
        }
    }

    [Fact]
    public void AbilityKeysAreExposedReadOnly()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(FirstCardID, "repair") });
        Assert.True(registry.TryGetAbilities(FirstCardID, out var abilities));

        Assert.Throws<NotSupportedException>(() => ((IList<string>)abilities).Add("runner"));
        Assert.Equal(new[] { "repair" }, abilities);
    }

    [Fact]
    public void UnknownCardReturnsNoAbilities()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(FirstCardID, "repair") });

        Assert.False(registry.TryGetAbilities(SecondCardID, out var abilities));
        Assert.Empty(abilities);
    }

    [Fact]
    public void UnknownAbilityKeyReturnsFalse()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(FirstCardID, "repair") });

        Assert.False(registry.HasAbility(FirstCardID, "runner"));
    }

    [Fact]
    public void MappingValidationDoesNotExecuteAnyAbility()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(FirstCardID, "repair") });
        var catalog = new CardCatalog(
            new[] { Definition(FirstCardID, 1) },
            registry);

        Assert.True(catalog.CardHasAbility(FirstCardID, "repair"));
        CardInstance card = CardFactory.Create(
            Definition(FirstCardID, 1),
            3,
            FirstCardID);

        Assert.Equal(5, card.GetCurrentHealth());
        Assert.Equal("deck", card.GetCurrentZoneName());
        Assert.Empty(card.GetCurrentAbilityKeys());
    }

    private static CardAbilityMapping Mapping(Guid cardID, params string[] keys)
    {
        return new CardAbilityMapping
        {
            CardID = cardID,
            AbilityKeys = keys
        };
    }

    private static DatabaseCardDefinition Definition(Guid cardID, int number)
    {
        return new DatabaseCardDefinition
        {
            CardID = cardID,
            Slug = $"dinosaur-{number}",
            Name = $"Dinosaur {number}",
            CardType = "dinosaur",
            BiomassCost = 1,
            MaxHealth = 5,
            Attack = 3,
            Defense = 2,
            Size = 2,
            SpeciesName = $"Species {number}",
            TribeName = "Tyrannosaurs"
        };
    }

    private static (CardCatalog Catalog, DeckList DeckList) MappedDeckFixture()
    {
        DatabaseCardDefinition[] definitions = Enumerable.Range(1, 15)
            .Select(number => Definition(TestCardIDs.FromInt(62200 + number), number))
            .ToArray();
        var registry = new CardAbilityRegistry(
            new[] { "repair", "runner" },
            new[]
            {
                Mapping(definitions[0].CardID, "repair", "runner")
            });
        var catalog = new CardCatalog(definitions, registry);
        var deckList = new DeckList();
        foreach (DatabaseCardDefinition definition in definitions)
        {
            Assert.True(deckList.AddCard(definition.CardID, 4));
        }
        return (catalog, deckList);
    }

    private static void RunWithCatalogFiles(
        bool includeMappings,
        Guid? mappingCardID,
        Action<string> assertion)
    {
        string catalogPath = WriteCatalogFile();
        string? mappingPath = null;
        try
        {
            if (includeMappings)
            {
                mappingPath = WriteFile(
                    $"{{\"{mappingCardID!.Value}\":[\"repair\"]}}",
                    "dino-tcg-valid-mappings");
            }
            string[] args = mappingPath is null
                ? new[] { catalogPath }
                : new[] { catalogPath, mappingPath };
            assertion(RunEngine(args));
        }
        finally
        {
            File.Delete(catalogPath);
            if (mappingPath is not null)
            {
                File.Delete(mappingPath);
            }
        }
    }

    private static string RunEngine(string[] args)
    {
        lock (ConsoleLock)
        {
            var output = new StringWriter();
            TextWriter previous = Console.Out;
            try
            {
                Console.SetOut(output);
                new GameEngine().Run(args);
                return output.ToString();
            }
            finally
            {
                Console.SetOut(previous);
            }
        }
    }

    private static string WriteCatalogFile()
    {
        var species = Enumerable.Range(1, 15)
            .Select(number => new
            {
                name = $"Species {number}",
                speciesFamily = "Tyrannosaurs"
            })
            .ToArray();
        var cards = Enumerable.Range(1, 15)
            .Select(number => new
            {
                id = TestCardIDs.FromInt(number),
                slug = $"dinosaur-{number}",
                name = $"Dinosaur {number}",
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
                    species = $"Species {number}"
                },
                features = Array.Empty<object>()
            })
            .ToArray();
        string json = JsonSerializer.Serialize(new
        {
            schemaVersion = 3,
            exportedAt = "2026-01-01T00:00:00Z",
            features = Array.Empty<object>(),
            speciesFamilies = new[] { new { name = "Tyrannosaurs" } },
            species,
            cards
        });
        return WriteFile(json, "dino-tcg-catalog");
    }

    private static string WriteFile(string contents, string prefix)
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            $"{prefix}-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, contents);
        return path;
    }

    private static Guid CardDataID(CardInstance card)
    {
        FieldInfo field = typeof(CardInstance).GetField(
            "_cardData",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        return ((cardData)field.GetValue(card)!).CardID;
    }
}
