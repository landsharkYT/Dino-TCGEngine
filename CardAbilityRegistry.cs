public sealed record CardAbilityMapping
{
    public Guid CardID { get; init; }
    public IReadOnlyList<string> AbilityKeys { get; init; } = Array.Empty<string>();
}

public sealed class CardAbilityRegistry
{
    private readonly HashSet<string> _registeredAbilityKeys;
    private readonly Dictionary<Guid, IReadOnlyList<string>> _abilitiesByCardID;

    public CardAbilityRegistry(IReadOnlyList<string> registeredAbilityKeys, IReadOnlyList<CardAbilityMapping> mappings)
    {
        ArgumentNullException.ThrowIfNull(registeredAbilityKeys);
        ArgumentNullException.ThrowIfNull(mappings);
        _registeredAbilityKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string key in registeredAbilityKeys)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Ability keys cannot be empty.");
            }
            _registeredAbilityKeys.Add(key.Trim());
        }

        _abilitiesByCardID = new Dictionary<Guid, IReadOnlyList<string>>();
        foreach (CardAbilityMapping mapping in mappings)
        {
            if (mapping.CardID == Guid.Empty)
            {
                throw new ArgumentException("A card ability mapping cannot use an empty GUID.");
            }
            if (_abilitiesByCardID.ContainsKey(mapping.CardID))
            {
                throw new ArgumentException($"Duplicate ability mapping for card {mapping.CardID}.");
            }
            List<string> normalizedKeys = new List<string>();
            foreach (string key in mapping.AbilityKeys)
            {
                if (string.IsNullOrWhiteSpace(key))
                {
                    throw new ArgumentException("Ability mappings cannot contain empty keys.");
                }
                string normalizedKey = key.Trim();
                if (!_registeredAbilityKeys.Contains(normalizedKey))
                {
                    throw new ArgumentException($"Unregistered ability key: {normalizedKey}");
                }
                if (normalizedKeys.Contains(normalizedKey, StringComparer.OrdinalIgnoreCase))
                {
                    throw new ArgumentException($"Duplicate ability key on card: {normalizedKey}");
                }
                normalizedKeys.Add(normalizedKey);
            }
            _abilitiesByCardID.Add(mapping.CardID, normalizedKeys.AsReadOnly());
        }
    }

    public CardAbilityRegistry(IReadOnlyList<CardAbilityMapping> mappings) : this(GetMappedAbilityKeys(mappings), mappings){}
    private static IReadOnlyList<string> GetMappedAbilityKeys(IReadOnlyList<CardAbilityMapping> mappings)
    {
        ArgumentNullException.ThrowIfNull(mappings);
        return mappings.SelectMany(mapping => mapping.AbilityKeys).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public bool TryGetAbilities(Guid cardID, out IReadOnlyList<string> abilities)
    {
        if (_abilitiesByCardID.TryGetValue(cardID, out IReadOnlyList<string>? found))
        {
            abilities = found;
            return true;
        }
        abilities = Array.Empty<string>();
        return false;
    }

    public bool HasAbility(Guid cardID, string abilityKey)
    {
        if (string.IsNullOrWhiteSpace(abilityKey))
        {
            return false;
        }
        if (!TryGetAbilities(cardID, out IReadOnlyList<string> abilities))
        {
            return false;
        }
        return abilities.Contains(abilityKey.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Guid> GetMappedCardIDs()
    {
        return _abilitiesByCardID.Keys.ToList().AsReadOnly();
    }
}