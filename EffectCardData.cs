public sealed record EffectCardData : cardData
{
    public EffectCardData(string name, int cardId, int biomassCost, int abilityId, CardType cardType)
        : base(name, cardId, biomassCost, abilityId, cardType)
    {
    }
}
