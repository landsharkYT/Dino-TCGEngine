using System.Reflection;

internal static partial class SmokeTests
{
    private static DatabaseCardDefinition DeckDinosaur(
        int id,
        string name = "Deck Dinosaur",
        List<DatabaseFeatureDefinition>? features = null)
    {
        return new DatabaseCardDefinition
        {
            CardID = TestCardIDs.FromInt(id),
            Name = name,
            CardType = "dinosaur",
            BiomassCost = 2,
            MaxHealth = 5,
            Attack = 3,
            Defense = 2,
            Size = 2,
            SpeciesName = $"Species {id}",
            TribeName = "Tyrannosaurs",
            Features = features ?? new List<DatabaseFeatureDefinition>()
        };
    }

    private static DatabaseCardDefinition DeckEffect(
        int id,
        string cardType,
        string name)
    {
        return new DatabaseCardDefinition
        {
            CardID = TestCardIDs.FromInt(id),
            Name = name,
            CardType = cardType,
            BiomassCost = 1
        };
    }

    private static List<DatabaseCardDefinition> LegalDeckCatalog()
    {
        var catalog = new List<DatabaseCardDefinition>();
        for (int id = 1; id <= 15; id++)
        {
            catalog.Add(DeckDinosaur(id));
        }
        return catalog;
    }

    private static DeckList SixtyDinosaurDeckList(int firstID = 1, int count = 15)
    {
        var deckList = new DeckList();
        for (int id = firstID; id < firstID + count; id++)
        {
            deckList.AddCard(TestCardIDs.FromInt(id), 4);
        }
        return deckList;
    }

    private static List<DatabaseCardDefinition> MixedCatalog()
    {
        var catalog = new List<DatabaseCardDefinition>();
        for (int id = 1; id <= 14; id++)
        {
            catalog.Add(DeckDinosaur(id));
        }
        catalog.Add(DeckDinosaur(
            15,
            "Featured Dinosaur",
            new List<DatabaseFeatureDefinition>
            {
                new DatabaseFeatureDefinition { Slug = "carnivore" },
                new DatabaseFeatureDefinition { Slug = "thick-hide" },
                new DatabaseFeatureDefinition { Slug = "venomous", Value = 2 }
            }));
        catalog.Add(DeckEffect(100, "instant", "Test Instant"));
        catalog.Add(DeckEffect(101, "adaptation", "Test Adaptation"));
        catalog.Add(DeckEffect(102, "phenomenon", "Test Phenomenon"));
        return catalog;
    }

    private static DeckList MixedDeckList()
    {
        var deckList = new DeckList();
        for (int id = 1; id <= 14; id++)
        {
            deckList.AddCard(TestCardIDs.FromInt(id), 4);
        }
        deckList.AddCard(TestCardIDs.FromInt(15), 1);
        deckList.AddCard(TestCardIDs.FromInt(100), 1);
        deckList.AddCard(TestCardIDs.FromInt(101), 1);
        deckList.AddCard(TestCardIDs.FromInt(102), 1);
        return deckList;
    }

    private static void DeckListSmoke()
    {
        var deckList = new DeckList();
        Check(deckList.AddCard(TestCardIDs.FromInt(12), 2) && deckList.GetQuantity(TestCardIDs.FromInt(12)) == 2,
            "Adding a card should store its quantity.");
        Check(deckList.AddCard(TestCardIDs.FromInt(12), 3) && deckList.GetQuantity(TestCardIDs.FromInt(12)) == 5,
            "Adding the same card should combine quantities.");
        Check(!deckList.AddCard(Guid.Empty, 1) && !deckList.AddCard(TestCardIDs.FromInt(13), 0) && !deckList.AddCard(TestCardIDs.FromInt(13), -2),
            "Invalid GUID identities and non-positive quantities should be rejected.");
        Check(deckList.GetQuantity(TestCardIDs.FromInt(999)) == 0 && deckList.GetTotalCards() == 5,
            "Unknown quantities should be zero and total cards should sum all quantities.");
        Check(new DeckList().GetTotalCards() == 0,
            "An empty deck list should report zero cards.");
        var entries = deckList.GetEntries();
        Check(entries.Count == 1 && entries.ContainsKey(TestCardIDs.FromInt(12)) && entries[TestCardIDs.FromInt(12)] == 5,
            "GetEntries should expose the expected card IDs and quantities.");
    }

    private static void DeckValidationSizeAndCopyLimitsSmoke()
    {
        var catalog = LegalDeckCatalog();
        var exactlySixty = SixtyDinosaurDeckList();
        var fewer = new DeckList();
        fewer.AddCard(TestCardIDs.FromInt(1), 59);
        var more = new DeckList();
        more.AddCard(TestCardIDs.FromInt(1), 61);

        Check(DeckValidation.Validate(exactlySixty, new CardCatalog(catalog)).IsValid,
            "A deck with exactly 60 cards should be valid.");
        Check(!DeckValidation.Validate(fewer, new CardCatalog(catalog)).IsValid &&
            !DeckValidation.Validate(more, new CardCatalog(catalog)).IsValid,
            "Decks with fewer or more than 60 cards should be rejected.");

        var four = new DeckList();
        four.AddCard(TestCardIDs.FromInt(1), 4);
        for (int id = 2; id <= 15; id++) four.AddCard(TestCardIDs.FromInt(id), 4);
        Check(DeckValidation.Validate(four, new CardCatalog(catalog)).IsValid,
            "Four copies of one Dinosaur and independent four-copy limits should be valid.");

        var five = new DeckList();
        five.AddCard(TestCardIDs.FromInt(1), 5);
        for (int id = 2; id <= 14; id++) five.AddCard(TestCardIDs.FromInt(id), 4);
        five.AddCard(TestCardIDs.FromInt(15), 3);
        Check(!DeckValidation.Validate(five, new CardCatalog(catalog)).IsValid,
            "Five copies of the same Dinosaur should be rejected.");
    }

    private static void DeckValidationNonDinosaurLimitsSmoke()
    {
        var catalog = new List<DatabaseCardDefinition>
        {
            DeckEffect(100, "instant", "Instant"),
            DeckEffect(101, "adaptation", "Adaptation"),
            DeckEffect(102, "phenomenon", "Phenomenon")
        };
        for (int id = 1; id <= 15; id++)
        {
            catalog.Add(DeckDinosaur(id));
        }

        var valid = new DeckList();
        for (int id = 1; id <= 14; id++) valid.AddCard(TestCardIDs.FromInt(id), 4);
        valid.AddCard(TestCardIDs.FromInt(15), 1);
        valid.AddCard(TestCardIDs.FromInt(100), 1);
        valid.AddCard(TestCardIDs.FromInt(101), 1);
        valid.AddCard(TestCardIDs.FromInt(102), 1);
        Check(DeckValidation.Validate(valid, new CardCatalog(catalog)).IsValid,
            "One copy of each non-Dinosaur card should be valid in a legal 60-card deck.");

        foreach (int cardID in new[] { 100, 101, 102 })
        {
            var invalid = new DeckList();
            for (int id = 1; id <= 14; id++) invalid.AddCard(TestCardIDs.FromInt(id), 4);
            invalid.AddCard(TestCardIDs.FromInt(15), 2);
            invalid.AddCard(TestCardIDs.FromInt(cardID), 2);
            Check(!DeckValidation.Validate(invalid, new CardCatalog(catalog)).IsValid,
                $"Two copies of non-Dinosaur CardID {cardID} should be rejected.");
        }
    }

    private static void DeckValidationCatalogAndErrorsSmoke()
    {
        var duplicateCatalog = new List<DatabaseCardDefinition>
        {
            DeckDinosaur(1),
            DeckDinosaur(1, "Duplicate")
        };
        var unknownCard = new DeckList();
        unknownCard.AddCard(TestCardIDs.FromInt(999), 60);
        Check(Throws<ArgumentException>(() => new CardCatalog(duplicateCatalog)),
            "A duplicate CardID should be rejected when the CardCatalog is constructed.");

        var unknownResult = DeckValidation.Validate(
            unknownCard,
            new CardCatalog(new List<DatabaseCardDefinition> { DeckDinosaur(1) }));
        Check(!unknownResult.IsValid &&
            unknownResult.Errors.Any(error => error.Contains("unknown CardID")),
            "An unknown card ID should be reported by deck validation.");

        var unknownTypeCatalog = new List<DatabaseCardDefinition>
        {
            DeckEffect(10, "", "Empty Type")
        };
        var unknownTypeList = new DeckList();
        unknownTypeList.AddCard(TestCardIDs.FromInt(10), 60);
        var unknownTypeResult = DeckValidation.Validate(unknownTypeList, new CardCatalog(unknownTypeCatalog));
        Check(!unknownTypeResult.IsValid && unknownTypeResult.Errors.Count > 0,
            "An empty or unknown card type should be rejected.");

        var allErrorsList = new DeckList();
        allErrorsList.AddCard(TestCardIDs.FromInt(999), 59);
        var allErrors = DeckValidation.Validate(allErrorsList, new CardCatalog(unknownTypeCatalog));
        Check(!allErrors.IsValid && allErrors.Errors.Count >= 2,
            "Validation should return all applicable errors together.");
        Check(DeckValidation.Validate(SixtyDinosaurDeckList(), new CardCatalog(LegalDeckCatalog())).IsValid &&
            DeckValidation.Validate(SixtyDinosaurDeckList(), new CardCatalog(LegalDeckCatalog())).Errors.Count == 0,
            "A valid deck should return an empty error list.");
        Check(Throws<ArgumentNullException>(() => DeckValidation.Validate(null!, new CardCatalog(LegalDeckCatalog()))) &&
            Throws<ArgumentNullException>(() => DeckValidation.Validate(SixtyDinosaurDeckList(), null!)),
            "Null deck lists and catalogs should be rejected.");
    }

    private static void DeckBuilderBasicSmoke()
    {
        var result = DeckBuilder.Build(
            SixtyDinosaurDeckList(),
            new CardCatalog(LegalDeckCatalog()),
            new CardInstanceIDGenerator());

        Check(result.IsSuccess && result.Deck != null && result.Deck.Size() == 60,
            "A valid deck list should produce a successful 60-card build result.");
        Check(result.Errors.Count == 0,
            "A successful deck build should have no validation errors.");
    }

    private static void DeckBuilderFailureAndNullSafetySmoke()
    {
        var invalid = new DeckList();
        invalid.AddCard(TestCardIDs.FromInt(1), 59);
        var result = DeckBuilder.Build(invalid, new CardCatalog(LegalDeckCatalog()), new CardInstanceIDGenerator());
        Check(!result.IsSuccess && result.Deck == null && result.Errors.Count > 0,
            "An invalid deck should not produce a Deck and should return validation errors.");

        Check(Throws<ArgumentNullException>(() => DeckBuilder.Build(
                null!, new CardCatalog(LegalDeckCatalog()), new CardInstanceIDGenerator())) &&
            Throws<ArgumentNullException>(() => DeckBuilder.Build(
                SixtyDinosaurDeckList(), null!, new CardInstanceIDGenerator())) &&
            Throws<ArgumentNullException>(() => DeckBuilder.Build(
                SixtyDinosaurDeckList(), new CardCatalog(LegalDeckCatalog()), null!)),
            "DeckBuilder should reject null deck lists, catalogs, and ID generators.");

        var invalidCatalog = LegalDeckCatalog();
        invalidCatalog[0] = DeckDinosaur(1, "Missing Tribe", features: null) with { TribeName = "No Tribe" };
        Check(Throws<ArgumentException>(() => DeckBuilder.Build(
                SixtyDinosaurDeckList(), new CardCatalog(invalidCatalog), new CardInstanceIDGenerator())),
            "A database definition with an unknown tribe should fail during building.");
    }

    private static void DeckBuilderIdentityAndMetadataSmoke()
    {
        var result = DeckBuilder.Build(
            MixedDeckList(),
            new CardCatalog(MixedCatalog()),
            new CardInstanceIDGenerator());
        var cards = result.Deck?.GetCards() ?? Array.Empty<CardInstance>();
        var featured = cards.Where(card => GetCardDataID(card) == TestCardIDs.FromInt(15)).ToList();
        var instant = cards.Single(card => GetCardDataID(card) == TestCardIDs.FromInt(100));
        var adaptation = cards.Single(card => GetCardDataID(card) == TestCardIDs.FromInt(101));
        var phenomenon = cards.Single(card => GetCardDataID(card) == TestCardIDs.FromInt(102));

        Check(result.IsSuccess && cards.Count == 60 &&
            cards.Select(card => card.GetInstanceID()).Distinct().Count() == 60,
            "Every physical copy should receive a unique instance ID and the deck should contain 60 cards.");
        Check(cards.Where(card => GetCardDataID(card) == TestCardIDs.FromInt(1))
                .Select(GetCardDataID)
                .Distinct()
                .Count() == 1 &&
            cards.Count(card => GetCardDataID(card) == TestCardIDs.FromInt(1)) == 4,
            "Copies of the same card should share its CardID.");
        Check(featured.Count == 1 && featured[0].GetCardName() == "Featured Dinosaur" &&
            featured[0].GetCardType() == CardType.Dino && featured[0].GetCurrentBiomassCost() == 2 &&
            featured[0].GetSpeciesKey() == "species 15" &&
            featured[0].GetTribeID() == (int)TribeType.Tyrannosaurs &&
            featured[0].HasTrait(Traits.Carnivore) &&
            featured[0].HasKeyword(Keywords.ThickHide.Name) &&
            featured[0].GetKeywordLevel(Keywords.Venomous.Name) == 2 &&
            featured[0].GetCurrentHealth() == 5 &&
            featured[0].GetCurrentAttack() == 3 &&
            featured[0].GetCurrentDefense() == 2 &&
            featured[0].GetCurrentSize() == 2,
            "Built Dinosaur metadata, traits, keywords, levels, and stats should survive the build.");
        Check(instant.GetCardType() == CardType.Instant &&
            adaptation.GetCardType() == CardType.Adaptation &&
            phenomenon.GetCardType() == CardType.Phenomenon,
            "Built non-Dinosaur definitions should become their corresponding EffectCardData types.");
        Check(cards.All(card => card.GetCurrentZoneName() == "deck") &&
            cards.All(card => card.GetCurrentZoneName() != CardZones.Hand && !card.IsInBiomass()),
            "Built cards should begin in the deck and not be placed in Hand or the Biomass Row.");
    }

    private static void DeckBuilderIdentityIsolationSmoke()
    {
        var list = SixtyDinosaurDeckList();
        var catalog = LegalDeckCatalog();
        var generator = new CardInstanceIDGenerator();
        var first = DeckBuilder.Build(list, new CardCatalog(catalog), generator).Deck!;
        var second = DeckBuilder.Build(list, new CardCatalog(catalog), generator).Deck!;
        var separate = DeckBuilder.Build(list, new CardCatalog(catalog), new CardInstanceIDGenerator()).Deck!;

        Check(first.GetCards().Select(card => card.GetInstanceID())
                .Intersect(second.GetCards().Select(card => card.GetInstanceID())).Count() == 0,
            "Two decks built with one generator should have non-overlapping instance IDs.");
        Check(separate.GetCards().Min(card => card.GetInstanceID()) == 1,
            "A separate ID generator should start IDs independently.");

        var rebuilt = DeckBuilder.Build(list, new CardCatalog(catalog), new CardInstanceIDGenerator()).Deck!;
        Check(!ReferenceEquals(first.GetCards()[0], rebuilt.GetCards()[0]) &&
            GetCardDataID(first.GetCards()[0]) == GetCardDataID(rebuilt.GetCards()[0]),
            "Rebuilding a deck list should create separate physical card instances with the same CardID.");
    }

    private static void DeckPipelineSmoke()
    {
        var catalog = LegalDeckCatalog();
        var generator = new CardInstanceIDGenerator();
        var firstDeck = DeckBuilder.Build(SixtyDinosaurDeckList(), new CardCatalog(catalog), generator).Deck!;
        var secondDeck = DeckBuilder.Build(SixtyDinosaurDeckList(), new CardCatalog(catalog), generator).Deck!;
        var first = new PlayerState(firstDeck);
        var second = new PlayerState(secondDeck);
        var game = new GameInstance(first, second, new CardInstanceIDGenerator());

        Check(game.StartGame() && first.Hand.Size() == 7 && second.Hand.Size() == 7 &&
            first.Deck.Size() == 53 && second.Deck.Size() == 53,
            "Two valid built decks should start a game and draw seven cards each, leaving 53 cards.");
        Check(first.Hand.GetCards().Select(card => card.GetInstanceID())
                .Intersect(second.Hand.GetCards().Select(card => card.GetInstanceID())).Count() == 0,
            "The two players' physical cards should not share instance IDs.");
    }

    private static void DeckPipelineDeckOperationsSmoke()
    {
        var deck = DeckBuilder.Build(SixtyDinosaurDeckList(), new CardCatalog(LegalDeckCatalog()), new CardInstanceIDGenerator()).Deck!;
        var beforeIDs = deck.GetCards().Select(card => card.GetInstanceID()).ToHashSet();
        var beforeOrder = deck.GetCards().Select(card => card.GetInstanceID()).ToList();
        Check(deck.Shuffle(new Random(1)) && deck.Size() == 60 &&
            deck.GetCards().Select(card => card.GetInstanceID()).ToHashSet().SetEquals(beforeIDs) &&
            !deck.GetCards().Select(card => card.GetInstanceID()).SequenceEqual(beforeOrder),
            "Shuffling a built deck should change order without changing card count or membership.");

        var expected = deck.Peek();
        var player = new PlayerState(deck);
        Check(player.DrawCard() && player.Hand.Contains(expected) &&
            expected.GetCurrentZoneName() == CardZones.Hand && deck.Size() == 59,
            "Drawing from a built deck should move the drawn card to the player's Hand.");
    }

    private static void DeckPipelineInvalidDefinitionsSmoke()
    {
        var missingSpecies = LegalDeckCatalog();
        missingSpecies[0] = DeckDinosaur(1) with { SpeciesName = null };
        Check(Throws<ArgumentException>(() => DeckBuilder.Build(
                SixtyDinosaurDeckList(), new CardCatalog(missingSpecies), new CardInstanceIDGenerator())),
            "A Dinosaur missing species data should fail before game creation.");

        var missingStats = LegalDeckCatalog();
        missingStats[0] = DeckDinosaur(1) with { MaxHealth = null };
        Check(Throws<ArgumentException>(() => DeckBuilder.Build(
                SixtyDinosaurDeckList(), new CardCatalog(missingStats), new CardInstanceIDGenerator())),
            "A Dinosaur missing required stats should fail during building.");

        var nonDinosaur = DeckEffect(50, "instant", "No Species Instant");
        var nonDinoCatalog = new List<DatabaseCardDefinition> { nonDinosaur };
        var nonDinoList = new DeckList();
        nonDinoList.AddCard(TestCardIDs.FromInt(50), 60);
        Check(!DeckValidation.Validate(nonDinoList, new CardCatalog(nonDinoCatalog)).IsValid,
            "A non-Dinosaur with 60 copies should still obey its non-Dinosaur copy limit.");
        Check(CardFactory.Create(nonDinosaur, 72000, TestCardIDs.FromInt(50)).GetCardType() == CardType.Instant,
            "A non-Dinosaur definition should not require species or tribe data.");

        var levelCatalog = LegalDeckCatalog();
        levelCatalog[0] = DeckDinosaur(
            1,
            features: new List<DatabaseFeatureDefinition>
            {
                new DatabaseFeatureDefinition { Slug = "crush", Value = 5 }
            });
        var levelDeck = DeckBuilder.Build(SixtyDinosaurDeckList(), new CardCatalog(levelCatalog), new CardInstanceIDGenerator()).Deck!;
        Check(levelDeck.GetCards().First(card => GetCardDataID(card) == TestCardIDs.FromInt(1))
                .GetKeywordLevel(Keywords.Crush.Name) == 5,
            "Explicit keyword levels should survive the full deck-building pipeline.");
    }
}
