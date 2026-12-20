public sealed record DinoCardData : cardData
{
    public DinoCardData(string name, Guid cardId, int biomassCost, int maxHealth, int attack, int maxDefense, int size, int abilityID, string? speciesKey, int tribeID, List<string> traits, List<KeywordType> keywords)
        : base(name, cardId, biomassCost, abilityID, CardType.Dino)
    {
        MaxHealth = maxHealth;
        Attack = attack;
        MaxDefense = maxDefense;
        Size = size;
        SpeciesKey = speciesKey;
        TribeID = tribeID;
        Traits = new List<string>(traits);
        Keywords = new List<KeywordType>(keywords);
    }

    public int MaxHealth { get; init; }
    public int Attack { get; init; }
    public int MaxDefense { get; init; }
    public int Size { get; init; }
    public string? SpeciesKey { get; init; }
    public List<string> Traits { get; init; }
    public List<KeywordType> Keywords { get; init; }
    public int TribeID { get; init; }
}
