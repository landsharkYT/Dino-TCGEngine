public abstract record cardData
{
    protected cardData(string name, int cardId, int biomassCost, int abilityId, CardType cardType)
    {
        Name = name;
        CardID = cardId;
        BiomassCost = biomassCost;
        AbilityID = abilityId;
        CardType = cardType;
    }

    public string Name { get; init; }
    public int CardID { get; init; }
    public int BiomassCost { get; init; }
    public int AbilityID { get; init; }
    public CardType CardType { get; init; }
}
public enum CardType
{
    Dino,
    Instant,
    Adaptation,
    Phenomenon
}
