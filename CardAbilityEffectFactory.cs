public sealed class CardAbilityEffectFactory
{
    private readonly Dictionary<string, Func<CardInstance, PlayerState, CardInstance?, InstantEffect?>>
        _factories = new Dictionary<string, Func<CardInstance, PlayerState, CardInstance?, InstantEffect?>>(StringComparer.OrdinalIgnoreCase);
    public void Register(
        string abilityKey, Func<CardInstance, PlayerState, CardInstance?, InstantEffect?> factory)
    {
        if (string.IsNullOrWhiteSpace(abilityKey))
        {
            throw new ArgumentException("Ability keys cannot be empty.", nameof(abilityKey));
        }
        ArgumentNullException.ThrowIfNull(factory);
        string normalizedKey = abilityKey.Trim();
        if (!_factories.TryAdd(normalizedKey, factory))
        {
            throw new ArgumentException($"Duplicate Instant effect factory: {normalizedKey}");
        }
    }

    public bool TryCreate(CardInstance card, PlayerState controller, CardInstance? target, out InstantEffect? effect)
    {
        effect = null;
        if (card == null || controller == null)
        {
            return false;
        }
        if (card.GetCardType() != CardType.Instant)
        {
            return false;
        }
        foreach (string abilityKey in card.GetCurrentAbilityKeys())
        {
            if (string.IsNullOrWhiteSpace(abilityKey))
            {
                continue;
            }
            string normalizedKey = abilityKey.Trim();

            if (!_factories.TryGetValue(normalizedKey, out Func<CardInstance, PlayerState, CardInstance?, InstantEffect?>? factory))
            {
                continue;
            }
            InstantEffect? createdEffect = factory(card, controller, target);
            if (createdEffect == null)
            {
                return false;
            }
            if (createdEffect.InstantCard != card)
            {
                return false;
            }
            if (createdEffect.Controller != controller)
            {
                return false;
            }
            effect = createdEffect;
            return true;
        }

        return false;
    }
}