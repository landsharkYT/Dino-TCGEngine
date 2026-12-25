public abstract record cardData
{
    protected cardData(string name, Guid cardId, int biomassCost, int abilityId, CardType cardType)
    {
        Name = name;
        CardID = cardId;
        BiomassCost = biomassCost;
        AbilityID = abilityId;
        CardType = cardType;
    }

    public string Name { get; init; }
    public string RulesText { get; init; } = string.Empty;
    public Guid CardID { get; init; }
    public int BiomassCost { get; init; }
    public int AbilityID { get; init; }
    public IReadOnlyList<string> AbilityKeys { get; init; } = Array.Empty<string>();
    public CardType CardType { get; init; }
}
public enum CardType
{
    Dino,
    Instant,
    Adaptation,
    Phenomenon
}
