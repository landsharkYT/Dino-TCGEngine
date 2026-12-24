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
        factory.Register("herding-call-effect", CreateHerdingCallEffect);
        factory.Register("crushing-weight-effect", CreateCrushingWeightEffect);
        factory.Register("adrenaline-surge-effect", CreateAdrenalineSurgeEffect);
        factory.Register("cornered-beast-effect", CreateCorneredBeastEffect);
        factory.Register("feeding-frenzy-effect", CreateFeedingFrenzyEffect);
        factory.Register("ambush-effect", CreateAmbushEffect);
        factory.Register("shatter-armor-effect", CreateShatterArmorEffect);
        factory.Register("thick-skull-effect", CreateThickSkullEffect);
        factory.Register("shedding-effect", CreateSheddingEffect);
        factory.Register("overpopulation-effect", CreateOverpopulationEffect);
        factory.Register("meteor-shower-effect", CreateMeteorShowerEffect);
        factory.Register("tectonic-shift-effect", CreateTectonicShiftEffect);
        factory.Register("metabolic-overdrive-effect", CreateMetabolicOverdriveEffect);
        factory.Register("marrow-extraction-effect", CreateMarrowExtractionEffect);
        factory.Register("emergency-composting-effect", CreateEmergencyCompostingEffect);
        factory.Register("consume-the-weak-effect", CreateConsumeTheWeakEffect);
        factory.Register("scent-on-the-wind-effect", CreateScentOnTheWindEffect);
        return factory;
    }

    private static InstantEffect? CreateTargetedEffect(CardInstance card, PlayerState controller, CardInstance? target, Func<CardInstance, PlayerState, CardInstance, InstantEffect> createEffect)
    {
        if (target == null)
        {
            return null;
        }

        return createEffect(card, controller, target);
    }
    private static InstantEffect? CreateReinforceEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect( card, controller, target, (instantCard, effectController, chosenTarget) => new ReinforceInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateStarvationEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new StarvationInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateTarPitSinkholeEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new TarPitSinkholeInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateShrinkBackEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTemporaryStatModifierEffect(card, controller, target, TemporaryStat.Size, -2);
    }

    private static InstantEffect? CreateThreatDisplayEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTemporaryStatModifierEffect(card, controller, target, TemporaryStat.Size, 2);
    }

    private static InstantEffect? CreateTemporaryStatModifierEffect(CardInstance card, PlayerState controller, CardInstance? target, TemporaryStat stat, int amount)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new TemporaryStatModifierInstantEffect(instantCard, effectController, chosenTarget, stat, amount));
    }

    private static InstantEffect? CreateHerdingCallEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new HerdingCallInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateCrushingWeightEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new CrushingWeightInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateAdrenalineSurgeEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new AdrenalineSurgeInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateCorneredBeastEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new CorneredBeastInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateFeedingFrenzyEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new FeedingFrenzyInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateAmbushEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new AmbushInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateShatterArmorEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new TemporaryStatModifierInstantEffect(instantCard, effectController, chosenTarget, TemporaryStat.Defense, 0, TemporaryStatModifierOperation.Set));
    }

    private static InstantEffect? CreateThickSkullEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new ThickSkullInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateSheddingEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new SheddingInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateOverpopulationEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target != null)
        {
            return null;
        }
        return new OverpopulationInstantEffect(card, controller);
    }

    private static InstantEffect? CreateMeteorShowerEffect(CardInstance card, PlayerState controller,  CardInstance? target)
    {
        if (target != null)
        {
            return null;
        }
        return new MeteorShowerInstantEffect(card, controller);
    }

    private static InstantEffect? CreateTectonicShiftEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new TectonicShiftInstantEffect(instantCard, effectController, chosenTarget));
    }
    
    private static InstantEffect? CreateMetabolicOverdriveEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new MetabolicOverdriveInstantEffect(instantCard, effectController, chosenTarget));
    }

    private static InstantEffect? CreateMarrowExtractionEffect( CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard)
    {
        if (target == null || selectedCard == null)
        {
            return null;
        }
        return new MarrowExtractionInstantEffect(card, controller, target, selectedCard);
    }

    private static InstantEffect? CreateEmergencyCompostingEffect(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard)
    {
        if (target != null || selectedCard == null || selectedCard == card)
        {
            return null;
        }
        return new EmergencyCompostingInstantEffect(card, controller, selectedCard);
    }

    private static InstantEffect? CreateConsumeTheWeakEffect(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard)
    {
        if (target == null || selectedCard == null || target == selectedCard)
        {
            return null;
        }
        return new ConsumeTheWeakInstantEffect(card, controller, target, selectedCard);
    }

    private static InstantEffect? CreateScentOnTheWindEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target != null)
        {
            return null;
        }
        return new ScentOnTheWindInstantEffect(card, controller);
    }
}