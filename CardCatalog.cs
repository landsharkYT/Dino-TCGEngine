public sealed class CardCatalog
{
    private readonly Dictionary<Guid, DatabaseCardDefinition> _definitionsByID;
    public CardCatalog(IReadOnlyList<DatabaseCardDefinition> definitions)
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
}