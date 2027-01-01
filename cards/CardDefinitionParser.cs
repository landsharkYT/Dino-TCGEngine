public static class CardDefinitionParser
{
    public static cardData Parse(DatabaseCardDefinition definition, Guid cardID, int abilityID = -1, int tribeID = -1)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.Name))
        {
            throw new ArgumentException("Card must have a name");
        }

        return definition.CardType.Trim().ToLowerInvariant() switch
        {
            "dinosaur" => ParseDinosaur(definition,cardID,abilityID, tribeID),
            "instant" => ParseEffect(definition, cardID, abilityID, CardType.Instant),
            "adaptation" => ParseEffect(definition, cardID, abilityID, CardType.Adaptation),
            "phenomenon" => ParseEffect(definition, cardID, abilityID, CardType.Phenomenon),
            _ => throw new ArgumentException($"Unknown database card type: {definition.CardType}")
        };
    }
    private static EffectCardData ParseEffect(DatabaseCardDefinition definition, Guid cardID, int abilityID, CardType cardType)
    {
        List<string> traits = new List<string>();

        foreach (DatabaseFeatureDefinition feature in definition.Features)
        {
            string trait = NormalizeFeatureName(feature.Slug);
            if (!Traits.IsValidTrait(trait))
            {
                throw new ArgumentException($"Unknown feature on {definition.Name}: {trait}");
            }

            traits.Add(trait);
        }

        return new EffectCardData(definition.Name, cardID, definition.BiomassCost, abilityID, cardType)
        {
            Traits = traits.AsReadOnly()
        };
    }
    private static DinoCardData ParseDinosaur(DatabaseCardDefinition definition, Guid cardID, int abilityID, int tribeID)
    {
        if(definition.MaxHealth is null || definition.Attack is null || definition.Defense is null || definition.Size is null)
        {
            throw new ArgumentException("A dinosaur must have health, attack, defense, and size.");
        }

        if (string.IsNullOrWhiteSpace(definition.SpeciesName))
        {
            throw new ArgumentException("A dinosaur must have a species name");
        }

        string speciesKey = definition.SpeciesName.Trim().ToLowerInvariant();

        if(tribeID < 0)
        {
            throw new ArgumentException("A dinosaur must have a mapped tribeID");
        }

        List<string> traits = new List<string>();
        List<KeywordType> keywords = new List<KeywordType>();
        foreach(DatabaseFeatureDefinition feature in definition.Features)
        {
            string featureName = NormalizeFeatureName(feature.Slug);
            bool isTrait = Traits.IsValidTrait(featureName);
            bool isKeyword = Keywords.IsValidKeyword(featureName);
            if(!isTrait && !isKeyword)
            {
                throw new ArgumentException($"Unknown feature on {definition.Name}: {featureName}");
            }
            if (isTrait)
            {
                traits.Add(featureName);
            }
            if (isKeyword)
            {
                int level;

                if (feature.Value is null)
                {
                    level = 1;
                }
                else
                {
                    level = feature.Value.Value;
                }

                keywords.Add(new KeywordType(featureName, level));
            }
        }
        return new DinoCardData(definition.Name, cardID, definition.BiomassCost, definition.MaxHealth.Value, definition.Attack.Value, definition.Defense.Value, definition.Size.Value, abilityID, speciesKey, tribeID, traits, keywords);
    }
    private static string NormalizeFeatureName(string slug)
    {
        return slug.Trim().ToLowerInvariant().Replace("-", " ");
    }
}
