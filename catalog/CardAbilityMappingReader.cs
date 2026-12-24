using System.Text.Json;

public sealed class CardAbilityMappingReader
{
    public IReadOnlyList<CardAbilityMapping> LoadFromFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("A mapping file path is required.", nameof(path));
        }
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The ability mapping file was not found.", path);
        }
        string json = File.ReadAllText(path);
        using JsonDocument document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("Ability mappings must be a JSON object.");
        }
        List<CardAbilityMapping> mappings = new List<CardAbilityMapping>();
        HashSet<Guid> seenCardIDs = new HashSet<Guid>();
        foreach (JsonProperty property in document.RootElement.EnumerateObject())
        {
            if (!Guid.TryParse(property.Name, out Guid cardID) || cardID == Guid.Empty)
            {
                throw new InvalidDataException($"Invalid card GUID in ability mappings: {property.Name}");
            }
            if (!seenCardIDs.Add(cardID))
            {
                throw new InvalidDataException($"Duplicate card GUID in ability mappings: {cardID}");
            }
            if (property.Value.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException($"Abilities for card {cardID} must be an array.");
            }
            List<string> abilityKeys = new List<string>();
            foreach (JsonElement abilityElement in property.Value.EnumerateArray())
            {
                if (abilityElement.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidDataException($"Ability keys for card {cardID} must be strings.");
                }
                string? abilityKey = abilityElement.GetString();
                if (string.IsNullOrWhiteSpace(abilityKey))
                {
                    throw new InvalidDataException($"Card {cardID} contains a blank ability key.");
                }
                string normalizedKey = abilityKey.Trim();
                if (abilityKeys.Contains(normalizedKey, StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException($"Card {cardID} contains duplicate ability key: " + normalizedKey);
                }
                abilityKeys.Add(normalizedKey);
            }
            if (abilityKeys.Count == 0)
            {
                throw new InvalidDataException($"Card {cardID} must have at least one ability key.");
            }
            mappings.Add(
                new CardAbilityMapping
                {
                    CardID = cardID,
                    AbilityKeys = abilityKeys.AsReadOnly()
                });
        }
        return mappings.AsReadOnly();
    }
}