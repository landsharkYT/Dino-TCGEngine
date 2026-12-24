public sealed class CardAbilityEffectFactory
{
    private readonly Dictionary<string, Func<
        CardInstance,
        PlayerState,
        CardInstance?,
        CardInstance?,
        BiomeType?,
        IReadOnlyList<DinosaurMigrationChoice>?,
        InstantEffect?>>
        _factories = new(StringComparer.OrdinalIgnoreCase);

    public void Register(string abilityKey, Func<CardInstance, PlayerState, CardInstance?, InstantEffect?> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        Register(abilityKey, (card, controller, target, selectedCard, selectedBiome, migrationChoices) =>
        {
            if (selectedCard != null || selectedBiome != null || migrationChoices != null)
            {
                return null;
            }
            return factory(card, controller, target);
        });
    }

    public void Register(
        string abilityKey,
        Func<CardInstance, PlayerState, CardInstance?, CardInstance?, InstantEffect?> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        Register(abilityKey, (card, controller, target, selectedCard, selectedBiome, migrationChoices) =>
        {
            if (selectedBiome != null || migrationChoices != null)
            {
                return null;
            }
            return factory(card, controller, target, selectedCard);
        });
    }

    public void Register(
        string abilityKey,
        Func<CardInstance, PlayerState, CardInstance?, CardInstance?, BiomeType?, InstantEffect?> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        Register(abilityKey, (card, controller, target, selectedCard, selectedBiome, migrationChoices) =>
        {
            if (migrationChoices != null)
            {
                return null;
            }
            return factory(card, controller, target, selectedCard, selectedBiome);
        });
    }

    public void Register(
        string abilityKey,
        Func<CardInstance, PlayerState, CardInstance?, CardInstance?, BiomeType?, IReadOnlyList<DinosaurMigrationChoice>?, InstantEffect?> factory)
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
        return TryCreate(card, controller, target, null, null, null, out effect);
    }

    public bool TryCreate(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard, out InstantEffect? effect)
    {
        return TryCreate(card, controller, target, selectedCard, null, null, out effect);
    }

    public bool TryCreate(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard, BiomeType? selectedBiome,  out InstantEffect? effect)
    {
        return TryCreate(card, controller, target, selectedCard, selectedBiome, null, out effect);
    }

    public bool TryCreate(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard, BiomeType? selectedBiome, IReadOnlyList<DinosaurMigrationChoice>? migrationChoices, out InstantEffect? effect)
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
            if (!_factories.TryGetValue(normalizedKey, out Func<
                    CardInstance,
                    PlayerState,
                    CardInstance?,
                    CardInstance?,
                    BiomeType?,
                    IReadOnlyList<DinosaurMigrationChoice>?,
                    InstantEffect?>? factory))
            {
                continue;
            }
            InstantEffect? createdEffect = factory(card, controller, target, selectedCard, selectedBiome, migrationChoices);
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