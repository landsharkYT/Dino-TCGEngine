public sealed record EffectCardData : cardData
{
    public IReadOnlyList<string> Traits { get; init; } = Array.Empty<string>();

    public EffectCardData(string name, Guid cardId, int biomassCost, int abilityId, CardType cardType)
        : base(name, cardId, biomassCost, abilityId, cardType)
    {
    }
}
