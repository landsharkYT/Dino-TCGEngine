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
        factory.Register("primal-instinct-effect", CreatePrimalInstinctEffect);
        factory.Register("flash-flood-effect", CreateFlashFloodEffect);
        factory.Register("catastrophic-impact-effect", CreateCatastrophicImpactEffect);
        factory.Register("desperate-migration-effect", CreateDesperateMigrationEffect);
        factory.Register("territorial-dispute-effect", CreateTerritorialDisputeEffect);
        factory.Register("toxic-spores-effect", CreateToxicSporesEffect);
        factory.Register("evasive-maneuver-effect", CreateEvasiveManeuverEffect);
        factory.Register("bank-collapse-effect", CreateBankCollapseEffect);
        factory.Register("apex-roar-effect", CreateApexRoarEffect);
        factory.Register("buried-stratum-effect", CreateBuriedStratumEffect);
        factory.Register("lost-trail-effect", CreateLostTrailEffect);
        factory.Register("back-to-the-water-effect", CreateBackToTheWaterEffect);
        factory.Register("seeping-wound-effect", CreateSeepingWoundEffect);
        factory.Register("fossil-scour-effect", CreateFossilScourEffect);
        factory.Register("survey-the-terrain-effect", CreateSurveyTheTerrainEffect);
        factory.Register("hold-the-line-effect", CreateHoldTheLineEffect);
        factory.Register("bojophlebia-prokopi-effect", CreateBojophlebiaProkopiEffect);
        factory.Register("meganeura-effect", CreateMeganeuraEffect);
        return factory;
    }
    private static InstantEffect? CreateHoldTheLineEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new HoldTheLineInstantEffect(instantCard, effectController, chosenTarget));
    }
    private static InstantEffect? CreateSurveyTheTerrainEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target != null)
        {
            return null;
        }

        return new SurveyTheTerrainInstantEffect(card, controller);
    }
    private static InstantEffect? CreateFossilScourEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target != null)
        {
            return null;
        }

        return new FossilScourInstantEffect(card, controller);
    }
    private static InstantEffect? CreateBuriedStratumEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target != null)
        {
            return null;
        }

        return new BuriedStratumInstantEffect(card, controller);
    }
    private static InstantEffect? CreateLostTrailEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new LostTrailInstantEffect(instantCard, effectController, chosenTarget));
    }
    private static InstantEffect? CreateBackToTheWaterEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new BackToTheWaterInstantEffect(instantCard, effectController, chosenTarget));
    }
    private static InstantEffect? CreateSeepingWoundEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new SeepingWoundInstantEffect(instantCard, effectController, chosenTarget));
    }
    private static InstantEffect? CreateBojophlebiaProkopiEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new BojophlebiaProkopiInstantEffect(instantCard, effectController, chosenTarget));
    }
    private static InstantEffect? CreateMeganeuraEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new MeganeuraInstantEffect(instantCard, effectController, chosenTarget));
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
    private static InstantEffect? CreatePrimalInstinctEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target != null)
        {
            return null;
        }
        return new PrimalInstinctInstantEffect(card, controller);
    }
    private static InstantEffect? CreateFlashFloodEffect(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard, BiomeType? selectedBiome)
    {
        if (target != null || selectedCard != null || selectedBiome == null)
        {
            return null;
        }
        return new FlashFloodInstantEffect(card, controller, selectedBiome.Value);
    }
    private static InstantEffect? CreateCatastrophicImpactEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target, (instantCard, effectController, chosenTarget) => new CatastrophicImpactInstantEffect(instantCard,effectController, chosenTarget));
    }
    private static InstantEffect? CreateDesperateMigrationEffect(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard, BiomeType? selectedBiome, IReadOnlyList<DinosaurMigrationChoice>? migrationChoices)
    {
        if (target != null || selectedCard != null || selectedBiome != null || migrationChoices == null)
        {
            return null;
        }

        return new DesperateMigrationInstantEffect(card, controller, migrationChoices);
    }
    private static InstantEffect? CreateTerritorialDisputeEffect(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard)
    {
        if (target == null || selectedCard == null)
        {
            return null;
        }
        if (target == selectedCard)
        {
            return null;
        }
        return new TerritorialDisputeInstantEffect(card, controller, target, selectedCard);
    }
    private static InstantEffect? CreateToxicSporesEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        if (target != null)
        {
            return null;
        }
        return new ToxicSporesInstantEffect(card, controller);
    }
    private static InstantEffect? CreateEvasiveManeuverEffect(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard, BiomeType? selectedBiome)
    {
        if (target == null || selectedCard != null || selectedBiome == null)
        {
            return null;
        }
        return new EvasiveManeuverInstantEffect(card, controller, target, selectedBiome.Value);
    }
    private static InstantEffect? CreateBankCollapseEffect(CardInstance card, PlayerState controller, CardInstance? target, CardInstance? selectedCard, BiomeType? selectedBiome)
    {
        if (target == null || selectedCard != null || selectedBiome == null)
        {
            return null;
        }

        return new BankCollapseInstantEffect(card, controller, target, selectedBiome.Value);
    }
    private static InstantEffect? CreateApexRoarEffect(CardInstance card, PlayerState controller, CardInstance? target)
    {
        return CreateTargetedEffect(card, controller, target,  (instantCard, effectController, chosenTarget) => new ApexRoarInstantEffect(instantCard, effectController, chosenTarget));
    }
}
