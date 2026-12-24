using System.Reflection;
using System.Text.Json;
using Xunit;

[Collection("Console output tests")]
public sealed class DatabaseCatalogTests
{
    private static readonly Guid FirstID = TestCardIDs.FromInt(1);
    private static readonly Guid SecondID = TestCardIDs.FromInt(2);

    [Fact(DisplayName = "Database definitions preserve GUID identity")]
    public void DatabaseDefinitionsPreserveGuidIdentity()
    {
        var first = Definition(FirstID, "first");
        var second = Definition(SecondID, "second");

        Assert.Equal(FirstID, first.CardID);
        Assert.NotEqual(first.CardID, second.CardID);
        Assert.Throws<ArgumentException>(() => new CardCatalog(new[]
        {
            first,
            first with { Name = "duplicate" }
        }));
    }

    [Fact(DisplayName = "CardCatalog looks up definitions by GUID")]
    public void CardCatalogLooksUpDefinitionsByGuid()
    {
        var first = Definition(FirstID, "first");
        var second = Definition(SecondID, "second");
        var catalog = new CardCatalog(new[] { first, second });

        Assert.True(catalog.TryGetDefinition(SecondID, out DatabaseCardDefinition? found));
        Assert.Same(second, found);
        Assert.False(catalog.TryGetDefinition(TestCardIDs.FromInt(999), out _));
        Assert.Null(catalog.GetDefinition(TestCardIDs.FromInt(999)));
        Assert.Throws<ArgumentException>(() => new CardCatalog(new[]
        {
            Definition(Guid.Empty, "empty")
        }));
    }

    [Fact(DisplayName = "Deck pipeline preserves GUID identity and physical copies")]
    public void DeckPipelinePreservesGuidIdentityAndPhysicalCopies()
    {
        var definitions = Enumerable.Range(1, 15)
            .Select(number => Definition(TestCardIDs.FromInt(number), $"card-{number}"))
            .ToList();
        var catalog = new CardCatalog(definitions);
        var deckList = new DeckList();
        foreach (DatabaseCardDefinition definition in definitions)
        {
            Assert.True(deckList.AddCard(definition.CardID, 4));
        }

        Assert.True(deckList.AddCard(FirstID, 0) == false);
        Assert.True(deckList.AddCard(FirstID, 1));
        Assert.Equal(5, deckList.GetQuantity(FirstID));
        Assert.False(deckList.AddCard(Guid.Empty, 1));
        Assert.Equal(0, deckList.GetQuantity(TestCardIDs.FromInt(999)));

        var sixtyCards = new DeckList();
        foreach (DatabaseCardDefinition definition in definitions)
        {
            Assert.True(sixtyCards.AddCard(definition.CardID, 4));
        }

        Assert.True(DeckValidation.Validate(sixtyCards, catalog).IsValid);
        var builder = DeckBuilder.Build(
            sixtyCards,
            catalog,
            new CardInstanceIDGenerator());
        Assert.True(builder.IsSuccess);
        Assert.NotNull(builder.Deck);
        Assert.Equal(60, builder.Deck!.Size());

        CardInstance[] copies = builder.Deck.GetCards()
            .Where(card => CardDataID(card) == FirstID)
            .ToArray();
        Assert.Equal(4, copies.Length);
        Assert.All(copies, card => Assert.Equal(FirstID, CardDataID(card)));
        Assert.Equal(4, copies.Select(card => card.GetInstanceID()).Distinct().Count());
        Assert.All(copies, card => Assert.NotEqual(Guid.Empty, CardDataID(card)));

        var tooMany = new DeckList();
        Assert.True(tooMany.AddCard(FirstID, 5));
        Assert.False(DeckValidation.Validate(tooMany, catalog).IsValid);
        var unknown = new DeckList();
        Assert.True(unknown.AddCard(TestCardIDs.FromInt(999), 60));
        Assert.Contains(
            DeckValidation.Validate(unknown, catalog).Errors,
            error => error.Contains("unknown CardID", StringComparison.OrdinalIgnoreCase));
    }

    [Fact(DisplayName = "Reader accepts valid schema 3 and maps dinosaur data")]
    public void ReaderAcceptsSchema3AndMapsDinosaurData()
    {
        string json = Snapshot(
            new[]
            {
                Card(
                    FirstID,
                    "acrocanthosaurus",
                    "Acrocanthosaurus",
                    "dinosaur",
                    dinosaur: new { hp = 12, atk = 7, def = 4, size = 3, species = "Acrocanthosaurus" },
                    features: new object[]
                    {
                        new { slug = "apex", value = (int?)null },
                        new { slug = "carnivore", value = (int?)null },
                        new { slug = "hunter", value = (int?)null }
                    })
            },
            species: new[] { new { name = "Acrocanthosaurus", speciesFamily = "Allosaurs" } },
            families: new[] { new { name = "Allosaurs" } },
            features: FeatureDefinitions());

        IReadOnlyList<DatabaseCardDefinition> definitions = new DatabaseCardReader().LoadFromJson(json);
        DatabaseCardDefinition definition = Assert.Single(definitions);
        Assert.Equal(FirstID, definition.CardID);
        Assert.Equal(12, definition.MaxHealth);
        Assert.Equal(7, definition.Attack);
        Assert.Equal(4, definition.Defense);
        Assert.Equal(3, definition.Size);
        Assert.Equal("Acrocanthosaurus", definition.SpeciesName);
        Assert.Equal("Allosaurs", definition.TribeName);
        Assert.Contains(definition.Features, feature => feature.Name == "Apex");
    }

    [Fact(DisplayName = "Reader rejects malformed schema and card identity")]
    public void ReaderRejectsMalformedSchemaAndCardIdentity()
    {
        var reader = new DatabaseCardReader();
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson("{not-json"));
        Assert.Throws<ArgumentException>(() => reader.LoadFromJson(""));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(Array.Empty<object>(), schemaVersion: 2)));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(Array.Empty<object>(), schemaVersion: 99)));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(Array.Empty<object>())));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(new[]
        {
            Card(Guid.Empty, "empty-id", "Empty ID", "instant")
        })));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(new[]
        {
            Card(FirstID, "first", "First", "instant"),
            Card(FirstID, "duplicate", "Duplicate", "instant")
        })));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(SnapshotWithRawCardID("not-a-guid")));
    }

    [Fact(DisplayName = "Reader rejects malformed card and dinosaur definitions")]
    public void ReaderRejectsMalformedCardAndDinosaurDefinitions()
    {
        var reader = new DatabaseCardReader();
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(new[]
        {
            Card(FirstID, "", "Named", "instant")
        })));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(new[]
        {
            Card(FirstID, "slug", "", "instant")
        })));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(new[]
        {
            Card(FirstID, "unknown-type", "Unknown Type", "mystery")
        })));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(new[]
        {
            Card(FirstID, "dino", "Dino", "dinosaur")
        })));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(new[]
        {
            Card(FirstID, "instant", "Instant", "instant", dinosaur: new { hp = 1, atk = 1, def = 1, size = 1, species = "Unknown" })
        })));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(
            new[] { Card(FirstID, "dino", "Dino", "dinosaur", dinosaur: new { hp = 1, atk = 1, def = 1, size = 1, species = "Missing" }) },
            species: new[] { new { name = "Missing", speciesFamily = "Unknown" } },
            families: new[] { new { name = "Known" } })));
    }

    [Fact(DisplayName = "Reader maps and validates feature definitions")]
    public void ReaderMapsAndValidatesFeatures()
    {
        string valid = Snapshot(
            new[]
            {
                Card(
                    FirstID,
                    "features",
                    "Features",
                    "instant",
                    features: new object[]
                    {
                        new { slug = "bleed", value = 2 },
                        new { slug = "carnivore", value = (int?)null }
                    })
            },
            features: FeatureDefinitions());
        DatabaseCardDefinition definition = Assert.Single(new DatabaseCardReader().LoadFromJson(valid));
        Assert.Equal("Bleed", definition.Features[0].Name);
        Assert.Equal(2, definition.Features[0].Value);
        Assert.Null(definition.Features[1].Value);

        Assert.Throws<InvalidDataException>(() => new DatabaseCardReader().LoadFromJson(Snapshot(
            new[] { Card(FirstID, "unknown", "Unknown", "instant", features: new[] { new { slug = "missing", value = (int?)null } }) },
            features: FeatureDefinitions())));
        Assert.Throws<InvalidDataException>(() => new DatabaseCardReader().LoadFromJson(Snapshot(
            new[] { Card(FirstID, "duplicate", "Duplicate", "instant", features: new[] { new { slug = "bleed", value = 1 }, new { slug = "bleed", value = 2 } }) },
            features: FeatureDefinitions())));
        Assert.Throws<InvalidDataException>(() => new DatabaseCardReader().LoadFromJson(Snapshot(
            new[] { Card(FirstID, "bad-kind", "Bad Kind", "instant") },
            features: new[] { new { slug = "bad", name = "Bad", kind = "invalid", valueSupported = false } })));
    }

    [Fact(DisplayName = "GUID deck validation preserves size, copy, and card-type rules")]
    public void GuidDeckValidationPreservesSizeCopyAndCardTypeRules()
    {
        var dinosaur = Definition(FirstID, "Dinosaur");
        var instant = dinosaur with
        {
            CardID = SecondID,
            Name = "Instant",
            CardType = "instant",
            MaxHealth = null,
            Attack = null,
            Defense = null,
            Size = null,
            SpeciesName = null,
            TribeName = null
        };
        var catalog = new CardCatalog(new[] { dinosaur, instant });

        var exactlySixty = new DeckList();
        Assert.True(exactlySixty.AddCard(FirstID, 4));
        var fillerDefinitions = Enumerable.Range(3, 14)
            .Select(number => Definition(TestCardIDs.FromInt(number), $"Dinosaur {number}"))
            .ToArray();
        var fullCatalog = new CardCatalog(new[] { dinosaur, instant }.Concat(fillerDefinitions).ToArray());
        foreach (DatabaseCardDefinition filler in fillerDefinitions)
        {
            Assert.True(exactlySixty.AddCard(filler.CardID, 4));
        }

        Assert.Equal(60, exactlySixty.GetTotalCards());
        Assert.True(DeckValidation.Validate(exactlySixty, fullCatalog).IsValid);

        var shortDeck = new DeckList();
        Assert.True(shortDeck.AddCard(FirstID, 4));
        Assert.False(DeckValidation.Validate(shortDeck, fullCatalog).IsValid);

        var longDeck = new DeckList();
        Assert.True(longDeck.AddCard(FirstID, 5));
        Assert.False(DeckValidation.Validate(longDeck, fullCatalog).IsValid);

        var instantCopies = new DeckList();
        Assert.True(instantCopies.AddCard(SecondID, 2));
        Assert.Contains(DeckValidation.Validate(instantCopies, fullCatalog).Errors,
            error => error.Contains("at most 1", StringComparison.OrdinalIgnoreCase));
    }

    [Fact(DisplayName = "Reader feature mappings survive CardFactory creation")]
    public void ReaderFeatureMappingsSurviveCardFactoryCreation()
    {
        string json = Snapshot(
            new[]
            {
                Card(
                    FirstID,
                    "feature-dino",
                    "Feature Dino",
                    "dinosaur",
                    dinosaur: new { hp = 6, atk = 4, def = 2, size = 2, species = "Species" },
                    features: new object[]
                    {
                        new { slug = "carnivore", value = (int?)null },
                        new { slug = "bleed", value = (int?)2 }
                    })
            },
            features: FeatureDefinitions());
        DatabaseCardDefinition definition = Assert.Single(new DatabaseCardReader().LoadFromJson(json));
        CardInstance card = CardFactory.Create(definition, 1, definition.CardID);

        Assert.True(card.HasTrait(Traits.Carnivore));
        Assert.True(card.HasKeyword(Keywords.Bleed.Name, 2));
        Assert.Equal(2, card.GetKeywordLevel(Keywords.Bleed.Name));
        Assert.Equal("species", card.GetSpeciesKey());
        Assert.Equal((int)TribeType.Tyrannosaurs, card.GetTribeID());
    }

    [Fact(DisplayName = "Reader rejects duplicate species and family mappings")]
    public void ReaderRejectsDuplicateSpeciesAndFamilyMappings()
    {
        var reader = new DatabaseCardReader();
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(
            new[] { Card(FirstID, "dino", "Dino", "dinosaur", dinosaur: new { hp = 1, atk = 1, def = 1, size = 1, species = "Species" }) },
            species: new[]
            {
                new { name = "Species", speciesFamily = "Tyrannosaurs" },
                new { name = "Species", speciesFamily = "Tyrannosaurs" }
            })));
        Assert.Throws<InvalidDataException>(() => reader.LoadFromJson(Snapshot(
            new[] { Card(FirstID, "instant", "Instant", "instant") },
            families: new[]
            {
                new { name = "Tyrannosaurs" },
                new { name = "Tyrannosaurs" }
            })));
    }

    [Fact(DisplayName = "Two GUID-built decks contain independent physical cards")]
    public void TwoGuidBuiltDecksContainIndependentPhysicalCards()
    {
        var definitions = Enumerable.Range(1, 15)
            .Select(number => Definition(TestCardIDs.FromInt(number), $"Dinosaur {number}"))
            .ToArray();
        var catalog = new CardCatalog(definitions);
        var list = new DeckList();
        foreach (DatabaseCardDefinition definition in definitions)
        {
            Assert.True(list.AddCard(definition.CardID, 4));
        }

        var generator = new CardInstanceIDGenerator();
        DeckBuildResult first = DeckBuilder.Build(list, catalog, generator);
        DeckBuildResult second = DeckBuilder.Build(list, catalog, generator);
        Assert.True(first.IsSuccess && second.IsSuccess);
        Assert.NotNull(first.Deck);
        Assert.NotNull(second.Deck);

        var firstIDs = first.Deck!.GetCards().Select(card => card.GetInstanceID()).ToHashSet();
        var secondIDs = second.Deck!.GetCards().Select(card => card.GetInstanceID()).ToHashSet();
        Assert.Empty(firstIDs.Intersect(secondIDs));
        var definitionIDs = definitions.Select(definition => definition.CardID).ToHashSet();
        Assert.All(first.Deck.GetCards().Concat(second.Deck.GetCards()),
            card => Assert.Contains(CardDataID(card), definitionIDs));

        var game = new GameInstance(new PlayerState(first.Deck), new PlayerState(second.Deck), generator);
        Assert.True(game.StartGame());
    }

    [Fact(DisplayName = "GameEngine handles catalog startup boundaries")]
    public void GameEngineHandlesCatalogStartupBoundaries()
    {
        var output = new StringWriter();
        TextWriter previous = Console.Out;
        try
        {
            Console.SetOut(output);
            new GameEngine().Run(Array.Empty<string>());
            Assert.Contains("Usage:", output.ToString());

            output.GetStringBuilder().Clear();
            new GameEngine().Run(new[] { "/path/that/does/not/exist.json" });
            Assert.Contains("Catalog loading failed", output.ToString());

            string malformedPath = Path.Combine(Path.GetTempPath(), $"dino-invalid-{Guid.NewGuid():N}.json");
            File.WriteAllText(malformedPath, "not-json");
            try
            {
                output.GetStringBuilder().Clear();
                new GameEngine().Run(new[] { malformedPath });
                Assert.Contains("Catalog loading failed", output.ToString());
            }
            finally
            {
                File.Delete(malformedPath);
            }
        }
        finally
        {
            Console.SetOut(previous);
        }
    }

    [Fact(DisplayName = "GameEngine starts from a valid database-backed catalog")]
    public void GameEngineStartsFromValidDatabaseBackedCatalog()
    {
        string path = Path.Combine(Path.GetTempPath(), $"dino-catalog-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, Snapshot(
            Enumerable.Range(1, 15).Select(number =>
                Card(
                    TestCardIDs.FromInt(number),
                    $"dinosaur-{number}",
                    $"Dinosaur {number}",
                    "dinosaur",
                    dinosaur: new { hp = 5, atk = 3, def = 2, size = 2, species = $"Species {number}" }))
                .ToArray(),
            species: Enumerable.Range(1, 15).Select(number => new { name = $"Species {number}", speciesFamily = "Tyrannosaurs" }).ToArray(),
            families: new[] { new { name = "Tyrannosaurs" } }));

        try
        {
            var output = new StringWriter();
            TextWriter previous = Console.Out;
            try
            {
                Console.SetOut(output);
                new GameEngine().Run(new[] { path });
            }
            finally
            {
                Console.SetOut(previous);
            }

            Assert.Contains("Loaded 15 card definitions.", output.ToString());
            Assert.Contains("Game started.", output.ToString());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [CatalogSnapshotFact]
    public void RealSchema3SnapshotLoads192Definitions()
    {
        string path = Environment.GetEnvironmentVariable("DINO_TCG_CATALOG_PATH")
            ?? throw new InvalidOperationException("Set DINO_TCG_CATALOG_PATH to run this integration test.");
        IReadOnlyList<DatabaseCardDefinition> definitions = new DatabaseCardReader().LoadFromFile(path);
        Assert.Equal(192, definitions.Count);
        Assert.Equal(definitions.Count, definitions.Select(definition => definition.CardID).Distinct().Count());
        var catalog = new CardCatalog(definitions);
        Assert.All(definitions, definition =>
        {
            Assert.True(catalog.TryGetDefinition(definition.CardID, out var found));
            Assert.Same(definition, found);
        });
    }

    private static DatabaseCardDefinition Definition(Guid id, string name)
    {
        return new DatabaseCardDefinition
        {
            CardID = id,
            Slug = name,
            Name = name,
            CardType = "dinosaur",
            BiomassCost = 1,
            MaxHealth = 5,
            Attack = 3,
            Defense = 2,
            Size = 2,
            SpeciesName = "Species",
            TribeName = "Tyrannosaurs"
        };
    }

    private static Guid CardDataID(CardInstance card)
    {
        FieldInfo field = typeof(CardInstance).GetField(
            "_cardData",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        return ((cardData)field.GetValue(card)!).CardID;
    }

    private static object Card(
        Guid id,
        string slug,
        string name,
        string cardType,
        object? dinosaur = null,
        object[]? features = null)
    {
        return new
        {
            id,
            slug,
            name,
            biomassCost = 1,
            cardType,
            status = "active",
            boosterPackNumbers = Array.Empty<int>(),
            dinosaur,
            features = features ?? Array.Empty<object>()
        };
    }

    private static string Snapshot(
        object[] cards,
        object[]? species = null,
        object[]? families = null,
        object[]? features = null,
        int schemaVersion = 3)
    {
        return JsonSerializer.Serialize(new
        {
            schemaVersion,
            exportedAt = "2026-01-01T00:00:00Z",
            features = features ?? FeatureDefinitions(),
            speciesFamilies = families ?? new[] { new { name = "Tyrannosaurs" } },
            species = species ?? new[] { new { name = "Species", speciesFamily = "Tyrannosaurs" } },
            cards
        });
    }

    private static string SnapshotWithRawCardID(string id)
    {
        return $"{{\"schemaVersion\":3,\"features\":[],\"speciesFamilies\":[],\"species\":[],\"cards\":[{{\"id\":\"{id}\",\"slug\":\"card\",\"name\":\"Card\",\"biomassCost\":1,\"cardType\":\"instant\",\"features\":[]}}]}}";
    }

    private static object[] FeatureDefinitions()
    {
        return new object[]
        {
            new { slug = "apex", name = "Apex", kind = "keyword", valueSupported = false },
            new { slug = "carnivore", name = "Carnivore", kind = "trait", valueSupported = false },
            new { slug = "hunter", name = "Hunter", kind = "keyword", valueSupported = false },
            new { slug = "bleed", name = "Bleed", kind = "keyword", valueSupported = true }
        };
    }
}

internal sealed class CatalogSnapshotFactAttribute : FactAttribute
{
    public CatalogSnapshotFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DINO_TCG_CATALOG_PATH")))
            Skip = "Set DINO_TCG_CATALOG_PATH to run the real catalog integration test.";
    }
}
