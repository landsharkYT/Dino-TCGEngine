public sealed record DinoCardData : cardData
{
    public DinoCardData(string name, int cardId, int biomassCost, int maxHealth, int attack, int maxDefense, int size, int abilityId, int speciesId, List<string> traits, List<KeywordType> keywords)
        : base(name, cardId, biomassCost, abilityId, CardType.Dino)
    {
        MaxHealth = maxHealth;
        Attack = attack;
        MaxDefense = maxDefense;
        Size = size;
        SpeciesID = speciesId;
        Traits = new List<string>(traits);
        Keywords = new List<KeywordType>(keywords);
    }

    public int MaxHealth { get; init; }
    public int Attack { get; init; }
    public int MaxDefense { get; init; }
    public int Size { get; init; }
    public int SpeciesID { get; init; }
    public List<string> Traits { get; init; }
    public List<KeywordType> Keywords { get; init; }
}
