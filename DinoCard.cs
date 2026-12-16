public sealed record DinoCardData(string name, int cardID, int biomassCost, int maxHealth, int attack, int maxDefense, int size, int abilityID, int speciesID, List<string> traits, List<KeywordType> Keywords) : cardData(name, cardID, biomassCost, abilityID, CardType.Dino)
{
    public int maxHealth { get; init; } = maxHealth;
    public int attack { get; init; } = attack;
    public int maxDefense { get; init; } = maxDefense;
    public int size { get; init; } = size;
    public int speciesID { get; init; } = speciesID;
    public List<string> traits { get; init; } = new List<string>(traits);
    public List<KeywordType> Keywords { get; init; } = new List<KeywordType>(Keywords);
}