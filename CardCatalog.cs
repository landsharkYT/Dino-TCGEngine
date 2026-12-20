public sealed class CardCatalog
{
    private readonly Dictionary<int, DatabaseCardDefinition> _definitionsByID;
    public CardCatalog(IReadOnlyList<DatabaseCardDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        _definitionsByID = new Dictionary<int, DatabaseCardDefinition>();
        foreach(DatabaseCardDefinition definition in definitions)
        {
            if(definition == null)
            {
                throw new ArgumentException("The card catalogue cannot contain null definitions.");
            }
            if (_definitionsByID.ContainsKey(definition.CardID))
            {
                throw new ArgumentException($"Duplicate CardID in catalog: {definition.CardID}");
            }
            _definitionsByID.Add(definition.CardID, definition);
        }
    }

    public bool TryGetDefinition(int cardID, out DatabaseCardDefinition? definition)
    {
        return _definitionsByID.TryGetValue(cardID, out definition);
    }

    public DatabaseCardDefinition? GetDefinition(int cardID)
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