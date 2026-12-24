public sealed class CardAbilityEffectFactory
{
    private readonly Dictionary<string, Func<CardInstance, PlayerState, CardInstance?, CardInstance?, InstantEffect?>>
        _factories = new Dictionary<string, Func<CardInstance, PlayerState, CardInstance?, CardInstance?, InstantEffect?>>(StringComparer.OrdinalIgnoreCase);
    // Keeps existing three-argument registrations working.
    // Those effects reject a selected card because they do not use one.
    public void Register(string abilityKey, Func<CardInstance, PlayerState, CardInstance?, InstantEffect?> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        Register(abilityKey, (card, controller, target, selectedCard) =>
            {
                if (selectedCard != null)
                {
                    return null;
                }
                return factory(card, controller, target);
            });
    }

    // Use this overload for effects that need both a target and a selected card.
    public void Register(
        string abilityKey,
        Func<CardInstance, PlayerState, CardInstance?, CardInstance?, InstantEffect?> factory)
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

    // Keeps existing TryCreate callers working.
    public bool TryCreate(CardInstance card, PlayerState controller, CardInstance? target, out InstantEffect? effect)
    {
        return TryCreate(card, controller, target, null, out effect);
    }

    public bool TryCreate(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard, out InstantEffect? effect)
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
            if (!_factories.TryGetValue(normalizedKey, out Func<CardInstance, PlayerState, CardInstance?, CardInstance?, InstantEffect?>? factory))
            {
                continue;
            }
            InstantEffect? createdEffect = factory(card, controller, target, selectedCard);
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