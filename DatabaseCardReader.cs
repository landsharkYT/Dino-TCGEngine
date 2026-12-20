using System.Text.Json;
public sealed class DatabaseCardReader
{
    private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions{PropertyNameCaseInsensitive = true};
    public IReadOnlyList<DatabaseCardDefinition> LoadFromFile(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        string json = File.ReadAllText(filePath);
        return LoadFromJson(json);
    }

    public IReadOnlyList<DatabaseCardDefinition> LoadFromJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        CatalogSnapshotDto? snapshot;
        try
        {
            snapshot = JsonSerializer.Deserialize<CatalogSnapshotDto>(json, _jsonOptions);
        }
        catch(JsonException exception)
        {
            throw new InvalidDataException("The database catalog is not valid JSON", exception);
        }
        if(snapshot == null)
        {
            throw new InvalidDataException("The database catalog could not be deserialized.");
        }
        if(snapshot.SchemaVersion != 3)
        {
            throw new InvalidDataException($"Unsupported catalog schema version: {snapshot.SchemaVersion}");
        }
        if(snapshot.Cards.Count == 0)
        {
            throw new InvalidDataException("The database catalog contains no cards.");
        }
        ValidateCardIDs(snapshot);
        Dictionary<string, string> speciesTribeByName = BuildSpeciesTribeLookup(snapshot);
        Dictionary<string, FeatureDto> featuresBySlug = BuildFeatureLookup(snapshot);
        return BuildDefinitions(snapshot, speciesTribeByName, featuresBySlug);
    }
    private sealed class CatalogSnapshotDto
    {
        public int SchemaVersion { get; init; }
        public string ExportedAt { get; init; } = "";
        public List<FeatureDto> Features { get; init; } = new();
        public List<SpeciesFamilyDto> SpeciesFamilies { get; init; } = new();
        public List<SpeciesDto> Species { get; init; } = new();
        public List<CardDto> Cards { get; init; } = new();
    }

    private sealed class FeatureDto
    {
        public string Slug { get; init; } = "";
        public string Name { get; init; } = "";
        public string Kind { get; init; } = "";
        public string? Group { get; init; }
        public string? BehaviorText { get; init; }
        public bool ValueSupported { get; init; }
        public List<string> Aliases { get; init; } = new();
    }

    private sealed class SpeciesFamilyDto
    {
        public string Name { get; init; } = "";
    }

    private sealed class SpeciesDto
    {
        public string Name { get; init; } = "";
        public string SpeciesFamily { get; init; } = "";
    }

    private sealed class CardDto
    {
        public Guid Id {get; init;}
        public string Slug { get; init; } = "";
        public string Name { get; init; } = "";
        public int BiomassCost { get; init; }
        public string CardType { get; init; } = "";
        public string Status { get; init; } = "";
        public string? RulesText { get; init; }
        public string? FlavorText { get; init; }
        public string? ArtUrl { get; init; }
        public string? Artist { get; init; }
        public List<int> BoosterPackNumbers { get; init; } = new();
        public DinosaurDto? Dinosaur { get; init; }
        public List<CardFeatureDto> Features { get; init; } = new();
    }

    private sealed class DinosaurDto
    {
        public int Hp { get; init; }
        public int Atk { get; init; }
        public int Def { get; init; }
        public int Size { get; init; }
        public string Species { get; init; } = "";
    }

    private sealed class CardFeatureDto
    {
        public string Slug { get; init; } = "";
        public int? Value { get; init; }
    }

    private Dictionary<string, string> BuildSpeciesTribeLookup(CatalogSnapshotDto snapshot)
    {
        HashSet<string> knownFamilies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(SpeciesFamilyDto family in snapshot.SpeciesFamilies)
        {
            if (string.IsNullOrWhiteSpace(family.Name))
            {
                throw new InvalidDataException("The catalog contains a spcies family with no name.");
            }
            string familyName = family.Name.Trim();
            if (!knownFamilies.Add(familyName))
            {
                throw new InvalidDataException($"Duplicate species family: {familyName}");
            }
        }
        Dictionary<string, string> speciesTribeByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach(SpeciesDto species in snapshot.Species)
        {
            if (string.IsNullOrWhiteSpace(species.Name))
            {
                throw new InvalidDataException("The catalog contain a species with no name");
            }
            if (string.IsNullOrWhiteSpace(species.SpeciesFamily))
            {
                throw new InvalidDataException($"Species has no family: {species.Name}");
            }
            string speciesName = species.Name.Trim();
            string tribeName = species.SpeciesFamily.Trim();
            if (!knownFamilies.Contains(tribeName))
            {
                throw new InvalidDataException($"Species references an unknown family: {tribeName}");
            }
            if (speciesTribeByName.ContainsKey(speciesName))
            {
                throw new InvalidDataException($"Duplicate species: {speciesName}");
            }
            speciesTribeByName.Add(speciesName, tribeName);
        }
        return speciesTribeByName;
    }

    private static Dictionary<string, FeatureDto> BuildFeatureLookup(CatalogSnapshotDto snapshot)
    {
        Dictionary<string, FeatureDto> featuresBySlug =new Dictionary<string, FeatureDto>(StringComparer.OrdinalIgnoreCase);
        foreach (FeatureDto feature in snapshot.Features)
        {
            if (string.IsNullOrWhiteSpace(feature.Slug))
            {
                throw new InvalidDataException("The catalog contains a feature with no slug.");
            }
            if (string.IsNullOrWhiteSpace(feature.Name))
            {
                throw new InvalidDataException($"Feature has no name: {feature.Slug}");
            }
            if (feature.Kind != "trait" && feature.Kind != "keyword" && feature.Kind != "both")
            {
                throw new InvalidDataException($"Feature has an invalid kind: {feature.Slug}");
            }
            string featureSlug = feature.Slug.Trim();
            if (featuresBySlug.ContainsKey(featureSlug))
            {
                throw new InvalidDataException($"Duplicate feature slug: {featureSlug}");
            }
            featuresBySlug.Add(featureSlug, feature);
        }
        return featuresBySlug;
    }

    private static void ValidateCardIDs(CatalogSnapshotDto snapshot)
    {
        HashSet<Guid> cardIDs = new HashSet<Guid>();
        foreach(CardDto card in snapshot.Cards)
        {
            if(card.Id == Guid.Empty)
            {
                throw new InvalidDataException($"Card has no valid database ID: {card.Slug}");
            }
            if (!cardIDs.Add(card.Id))
            {
                throw new InvalidDataException($"Duplicate database card ID: {card.Id}");
            }
        }
    }

    private static List<DatabaseCardDefinition> BuildDefinitions(CatalogSnapshotDto snapshot, Dictionary<string, string> speciesTribeByName, Dictionary<string, FeatureDto> featuresBySlug)
    {
        List<DatabaseCardDefinition> definitions = new List<DatabaseCardDefinition>();
        foreach(CardDto card in snapshot.Cards)
        {
            definitions.Add(MapCard(card, speciesTribeByName, featuresBySlug));
        }
        return definitions;
    }

    private static DatabaseCardDefinition MapCard(CardDto card, Dictionary<string, string> speciesTribeByName, Dictionary<string, FeatureDto> featuresBySlug)
    {
        if (string.IsNullOrWhiteSpace(card.Slug))
        {
            throw new InvalidDataException("A card must have a slug.");
        }
        if (string.IsNullOrWhiteSpace(card.Name))
        {
            throw new InvalidDataException($"Card '{card.Slug}' must have a name.");
        }
        if (string.IsNullOrWhiteSpace(card.CardType))
        {
            throw new InvalidDataException($"Card '{card.Slug}' must have a card type.");
        }
        bool validCardType = card.CardType.Equals("dinosaur", StringComparison.OrdinalIgnoreCase) || card.CardType.Equals("instant", StringComparison.OrdinalIgnoreCase) || card.CardType.Equals("adaptation", StringComparison.OrdinalIgnoreCase) || card.CardType.Equals("phenomenon", StringComparison.OrdinalIgnoreCase);
        if (!validCardType)
        {
            throw new InvalidDataException($"Card '{card.Slug}' has an unknown type: {card.CardType}");
        }
        bool isDinosaur = card.CardType.Equals( "dinosaur", StringComparison.OrdinalIgnoreCase);
        if (isDinosaur && card.Dinosaur == null)
        {
            throw new InvalidDataException($"Dinosaur has no stats: {card.Slug}");
        }
        if (!isDinosaur && card.Dinosaur != null)
        {
            throw new InvalidDataException($"Non-dinosaur contains dinosaur stats: {card.Slug}");
        }
        string? speciesName = null;
        string? tribeName = null;
        int? maxHealth = null;
        int? attack = null;
        int? defense = null;
        int? size = null;
        if (isDinosaur)
        {
            DinosaurDto dinosaur = card.Dinosaur!;
            if (string.IsNullOrWhiteSpace(dinosaur.Species))
            {
                throw new InvalidDataException($"Dinosaur has no species: {card.Slug}");
            }
            speciesName = dinosaur.Species.Trim();
            if (!speciesTribeByName.TryGetValue(speciesName, out string? mappedTribeName))
            {
                throw new InvalidDataException($"No tribe mapping exists for species: {speciesName}");
            }
            tribeName = mappedTribeName;
            maxHealth = dinosaur.Hp;
            attack = dinosaur.Atk;
            defense = dinosaur.Def;
            size = dinosaur.Size;
        }
        return new DatabaseCardDefinition
        {
            CardID = card.Id,
            Slug = card.Slug,
            Name = card.Name,
            CardType = card.CardType,
            Status = card.Status,
            BiomassCost = card.BiomassCost,
            MaxHealth = maxHealth,
            Attack = attack,
            Defense = defense,
            Size = size,
            BoosterPackNumbers = new List<int>(card.BoosterPackNumbers),
            SpeciesName = speciesName,
            TribeName = tribeName,
            RulesText = card.RulesText,
            FlavorText = card.FlavorText,
            ArtUrl = card.ArtUrl,
            Artist = card.Artist,
            Features = MapFeatures(card, featuresBySlug)
        };
    }

    private static List<DatabaseFeatureDefinition> MapFeatures(CardDto card, Dictionary<string, FeatureDto> featuresBySlug)
    {
        List<DatabaseFeatureDefinition> features = new List<DatabaseFeatureDefinition>();

        HashSet<string> seenSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (CardFeatureDto cardFeature in card.Features)
        {
            if (string.IsNullOrWhiteSpace(cardFeature.Slug))
            {
                throw new InvalidDataException($"Card has a feature with no slug: {card.Slug}");
            }
            if (!featuresBySlug.TryGetValue(cardFeature.Slug, out FeatureDto? feature))
            {
                throw new InvalidDataException($"Card references unknown feature '{cardFeature.Slug}': {card.Slug}");
            }
            if (!seenSlugs.Add(cardFeature.Slug))
            {
                throw new InvalidDataException( $"Card contains duplicate feature '{cardFeature.Slug}': {card.Slug}");
            }
            features.Add(new DatabaseFeatureDefinition{Slug = feature.Slug, Name = feature.Name, Value = cardFeature.Value});
        }
        return features;
    }
}

