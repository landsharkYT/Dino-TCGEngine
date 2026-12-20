using System.Reflection;

internal static partial class SmokeTests
{
    private static DatabaseCardDefinition FactoryDinosaur(
        string? speciesName = "Tyrannosaurus Rex",
        string? tribeName = "Tyrannosaurs",
        int? health = 6,
        int? attack = 4,
        int? defense = 3,
        int? size = 3,
        List<DatabaseFeatureDefinition>? features = null)
    {
        return new DatabaseCardDefinition
        {
            Name = "Factory Dinosaur",
            CardType = "dinosaur",
            BiomassCost = 3,
            MaxHealth = health,
            Attack = attack,
            Defense = defense,
            Size = size,
            SpeciesName = speciesName,
            TribeName = tribeName,
            Features = features ?? new List<DatabaseFeatureDefinition>()
        };
    }

    private static DatabaseFeatureDefinition Feature(string slug, int? value = null)
    {
        return new DatabaseFeatureDefinition { Slug = slug, Value = value };
    }

    private static bool Throws<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }

    private static Guid GetCardDataID(CardInstance card)
    {
        var field = typeof(CardInstance).GetField(
            "_cardData",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var data = field?.GetValue(card) as cardData;
        return data?.CardID ?? Guid.Empty;
    }

    private static void CardFactoryCreatesDinosaurSmoke()
    {
        var card = CardFactory.Create(FactoryDinosaur(), 71000, TestCardIDs.FromInt(321), 654);

        Check(card.GetCardType() == CardType.Dino &&
            card.GetInstanceID() == 71000 &&
            GetCardDataID(card) == TestCardIDs.FromInt(321) &&
            card.GetCurrentAbilityID() == 654,
            "The factory should create a Dinosaur card and preserve instance, card, and ability IDs.");
        Check(card.GetSpeciesKey() == "tyrannosaurus rex" &&
            card.GetTribeID() == (int)TribeType.Tyrannosaurs,
            "The factory should normalize SpeciesName and preserve the mapped TribeID.");
    }

    private static void CardFactoryCreatesEffectCardsSmoke()
    {
        var instant = CardFactory.Create(
            new DatabaseCardDefinition { Name = "Instant", CardType = "instant", BiomassCost = 1 },
            71001,
            TestCardIDs.FromInt(322),
            11);
        var adaptation = CardFactory.Create(
            new DatabaseCardDefinition { Name = "Adaptation", CardType = "adaptation", BiomassCost = 2 },
            71002,
            TestCardIDs.FromInt(323),
            12);
        var phenomenon = CardFactory.Create(
            new DatabaseCardDefinition { Name = "Phenomenon", CardType = "phenomenon", BiomassCost = 3 },
            71003,
            TestCardIDs.FromInt(324),
            13);

        Check(instant.GetCardType() == CardType.Instant &&
            adaptation.GetCardType() == CardType.Adaptation &&
            phenomenon.GetCardType() == CardType.Phenomenon,
            "The factory should create Instant, Adaptation, and Phenomenon EffectCardData instances.");
        Check(instant.GetCurrentAbilityID() == 11 &&
            adaptation.GetCurrentAbilityID() == 12 &&
            phenomenon.GetCurrentAbilityID() == 13,
            "Effect cards should preserve their supplied ability IDs.");
    }

    private static void CardFactoryValidationSmoke()
    {
        Check(Throws<ArgumentException>(() => CardFactory.Create(
                FactoryDinosaur(tribeName: null), 71010, TestCardIDs.FromInt(330))) &&
            Throws<ArgumentException>(() => CardFactory.Create(
                FactoryDinosaur(tribeName: "Unknown Tribe"), 71011, TestCardIDs.FromInt(331))) &&
            Throws<ArgumentException>(() => CardFactory.Create(
                FactoryDinosaur(speciesName: null), 71012, TestCardIDs.FromInt(332))),
            "Dinosaur creation should reject missing or unknown tribe names and missing species names.");

        Check(Throws<ArgumentException>(() => CardFactory.Create(
                FactoryDinosaur(health: null), 71013, TestCardIDs.FromInt(333))) &&
            Throws<ArgumentException>(() => CardFactory.Create(
                FactoryDinosaur(attack: null), 71014, TestCardIDs.FromInt(334))) &&
            Throws<ArgumentException>(() => CardFactory.Create(
                FactoryDinosaur(defense: null), 71015, TestCardIDs.FromInt(335))) &&
            Throws<ArgumentException>(() => CardFactory.Create(
                FactoryDinosaur(size: null), 71016, TestCardIDs.FromInt(336))),
            "Dinosaur creation should require health, attack, defense, and size.");

        Check(Throws<ArgumentNullException>(() => CardFactory.Create(null!, 71017, TestCardIDs.FromInt(337))) &&
            Throws<ArgumentException>(() => CardFactory.Create(
                new DatabaseCardDefinition { Name = "Unknown", CardType = "unknown" },
                71018,
                TestCardIDs.FromInt(338))),
            "The factory should reject null definitions and unknown card types.");
    }

    private static void CardFactoryFeatureMappingSmoke()
    {
        var card = CardFactory.Create(
            FactoryDinosaur(
                features: new List<DatabaseFeatureDefinition>
                {
                    Feature("carnivore"),
                    Feature("thick-hide"),
                    Feature("venomous", 2),
                    Feature("crush", 5)
                }),
            71020,
            TestCardIDs.FromInt(340));

        Check(card.HasTrait(Traits.Carnivore) &&
            card.HasKeyword(Keywords.ThickHide.Name) &&
            card.GetKeywordLevel(Keywords.Venomous.Name) == 2 &&
            card.GetKeywordLevel(Keywords.Crush.Name) == 5,
            "The factory should preserve traits, normalize feature slugs, and preserve explicit keyword levels.");

        var defaultLevel = CardFactory.Create(
            FactoryDinosaur(features: new List<DatabaseFeatureDefinition> { Feature("bleed") }),
            71021,
            TestCardIDs.FromInt(341));
        Check(defaultLevel.GetKeywordLevel(Keywords.Bleed.Name) == 1,
            "A keyword without a database value should default to level 1.");

        Check(Throws<ArgumentException>(() => CardFactory.Create(
                FactoryDinosaur(features: new List<DatabaseFeatureDefinition> { Feature("not-a-feature") }),
                71022,
                TestCardIDs.FromInt(342))),
            "Unknown database features should be rejected.");
    }

    private static void CardFactoryAllowsNonDinosaurWithoutDinoDataSmoke()
    {
        var card = CardFactory.Create(
            new DatabaseCardDefinition { Name = "Data-Free Instant", CardType = "instant" },
            71030,
            TestCardIDs.FromInt(350),
            99);

        Check(card.GetCardType() == CardType.Instant &&
            card.GetSpeciesKey() == null &&
            card.GetTribeID() == -1,
            "Non-dinosaur cards should not require species or tribe data.");
    }

    private static void CardFactoryCreatesIndependentInstancesSmoke()
    {
        var definition = FactoryDinosaur();
        var first = CardFactory.Create(definition, 71040, TestCardIDs.FromInt(360));
        var second = CardFactory.Create(definition, 71041, TestCardIDs.FromInt(360));

        Check(!ReferenceEquals(first, second) &&
            first.GetInstanceID() == 71040 &&
            second.GetInstanceID() == 71041,
            "Separate factory calls should create separate CardInstance objects with distinct instance IDs.");
    }

    private static void CardFactoryGameplayCompatibilitySmoke()
    {
        var card = CardFactory.Create(
            FactoryDinosaur(features: new List<DatabaseFeatureDefinition> { Feature("bleed", 2) }),
            71050,
            TestCardIDs.FromInt(370),
            77);

        Check(card.GetSpeciesKey() == "tyrannosaurus rex" &&
            card.GetTribeID() == (int)TribeType.Tyrannosaurs &&
            card.HasKeyword(Keywords.Bleed.Name, 2),
            "Factory-created cards should work with species, tribe, and keyword gameplay APIs.");
    }
}
