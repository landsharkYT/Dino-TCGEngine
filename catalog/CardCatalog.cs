public sealed class CardCatalog
{
    private readonly Dictionary<Guid, DatabaseCardDefinition> _definitionsByID;
    private readonly CardAbilityRegistry? _abilityRegistry;
    public CardCatalog(IReadOnlyList<DatabaseCardDefinition> definitions, CardAbilityRegistry? abilityRegistry = null)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        _definitionsByID = new Dictionary<Guid, DatabaseCardDefinition>();
        foreach(DatabaseCardDefinition definition in definitions)
        {
            if(definition == null)
            {
                throw new ArgumentException("The card catalogue cannot contain null definitions.");
            }
            if (definition.CardID == Guid.Empty)
            {
                throw new ArgumentException(
                    "A card definition cannot have an empty CardID.");
            }
            if (_definitionsByID.ContainsKey(definition.CardID))
            {
                throw new ArgumentException($"Duplicate CardID in catalog: {definition.CardID}");
            }
            _definitionsByID.Add(definition.CardID, definition);
        }
        if (abilityRegistry != null)
        {
            foreach (Guid mappedCardID in abilityRegistry.GetMappedCardIDs())
            {
                if (!_definitionsByID.ContainsKey(mappedCardID))
                {
                    throw new ArgumentException($"Ability mapping references a card missing from the catalog: {mappedCardID}");
                }
            }
        }
        _abilityRegistry = abilityRegistry;
    }

    public bool TryGetDefinition(Guid cardID, out DatabaseCardDefinition? definition)
    {
        return _definitionsByID.TryGetValue(cardID, out definition);
    }

    public DatabaseCardDefinition? GetDefinition(Guid cardID)
    {
        return _definitionsByID.GetValueOrDefault(cardID);
    }

    public IReadOnlyList<DatabaseCardDefinition> GetAllDefinitions()
    {
        return _definitionsByID.Values.ToList().AsReadOnly();
    }

    public int Count()
    {
        return _definitionsByID.Count();
    }

    public bool TryGetAbilities(Guid cardID, out IReadOnlyList<string> abilities)
    {
        if(_abilityRegistry == null)
        {
            abilities = Array.Empty<string>();
            return false;
        }
        return _abilityRegistry.TryGetAbilities(cardID, out abilities);
    }

    public bool CardHasAbility(Guid cardID, string abilityKey)
    {
        if(_abilityRegistry == null)
        {
            return false;
        }
        return _abilityRegistry.HasAbility(cardID, abilityKey);
    }
}