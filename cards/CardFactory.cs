public static class CardFactory
{
    public static CardInstance Create(DatabaseCardDefinition definition, long instanceID, Guid cardID, int abilityID = -1, IReadOnlyList<string>? abilityKeys = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        int tribeID = -1;
        if(definition.CardType.Equals("dinosaur", StringComparison.OrdinalIgnoreCase))
        {
            if(definition.TribeName is null || !TribeRegistry.TryGetTribeID(definition.TribeName, out tribeID))
            {
                throw new ArgumentException($"Unknown tribe: {definition.TribeName}");
            }
        }
        cardData data = CardDefinitionParser.Parse(definition, cardID, abilityID, tribeID);
        string rulesText = string.Empty;
        if (definition.RulesText != null)
        {
            rulesText = definition.RulesText;
        }
        data = data with { RulesText = rulesText };
        if(abilityKeys != null)
        {
            data = data with {AbilityKeys = abilityKeys.ToList().AsReadOnly()};
        }
        return new CardInstance(data, instanceID);
    }
}
