public static class BuiltInInstantEffectRegistry
{
    public static CardAbilityEffectFactory Create()
    {
        CardAbilityEffectFactory factory = new CardAbilityEffectFactory();
        factory.Register("reinforce-effect", CreateReinforceEffect);
        factory.Register("starvation-effect", CreateStarvationEffect);
        factory.Register("tar-pit-sinkhole-effect", CreateTarPitSinkholeEffect);
        factory.Register("shrink-back-effect", CreateShrinkBackEffect);
        factory.Register("threat-display-effect", CreateThreatDisplayEffect);
        return factory;
    }

    private static InstantEffect? CreateReinforceEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target == null)
        {
            return null;
        }
        return new ReinforceInstantEffect(card, controller, target);
    }

    private static InstantEffect? CreateStarvationEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target == null)
        {
            return null;
        }

        return new StarvationInstantEffect(card, controller, target);
    }

    private static InstantEffect? CreateTarPitSinkholeEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target == null)
        {
            return null;
        }
        return new TarPitSinkholeInstantEffect(card, controller, target);
    }

    private static InstantEffect? CreateShrinkBackEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTemporaryStatModifierEffect(card, controller, target, TemporaryStat.Size, -2);
    }

    private static InstantEffect? CreateThreatDisplayEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTemporaryStatModifierEffect(card, controller, target, TemporaryStat.Size,2);
    }

    private static InstantEffect? CreateTemporaryStatModifierEffect(CardInstance card, PlayerState controller, CardInstance? target, TemporaryStat stat, int amount)
    {
        if (target == null)
        {
            return null;
        }
        return new TemporaryStatModifierInstantEffect(card, controller, target, stat, amount);
    }
}