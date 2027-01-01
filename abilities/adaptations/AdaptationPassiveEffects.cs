public static class AdaptationPassiveEffects
{
    private const string BombusAbilityKey = "bombus-cerdanyensis-effect";

    public static int GetStatBonus(CardInstance host, TemporaryStat stat)
    {
        if (host == null)
        {
            return 0;
        }
        int totalBonus = 0;
        foreach (CardInstance adaptation in host.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation)
            {
                continue;
            }
            foreach (string abilityKey in adaptation.GetCurrentAbilityKeys())
            {
                if (!TryGetPassiveEffect(abilityKey, out AdaptationPassiveDefinition? definition))
                {
                    continue;
                }
                if (definition == null)
                {
                    continue;
                }
                foreach (AdaptationStatBonus bonus in definition.StatBonuses)
                {
                    if (bonus.Stat == stat)
                    {
                        totalBonus += bonus.Amount;
                    }
                }
            }
        }

        return totalBonus;
    }
    public static int GetMaxHealthBonus(CardInstance host)
    {
        if (host == null)
        {
            return 0;
        }
        int totalBonus = 0;
        foreach (CardInstance adaptation in host.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation)
            {
                continue;
            }
            foreach (string abilityKey in adaptation.GetCurrentAbilityKeys())
            {
                if (!TryGetPassiveEffect(abilityKey, out AdaptationPassiveDefinition? definition))
                {
                    continue;
                }
                if (definition == null)
                {
                    continue;
                }
                totalBonus += definition.MaxHealthBonus;
            }
        }
        return totalBonus;
    }
    public static int GetGrantedKeywordLevel(CardInstance host, string keyword)
    {
        if (host == null || string.IsNullOrWhiteSpace(keyword))
        {
            return 0;
        }
        int highestLevel = 0;
        foreach (CardInstance adaptation in host.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation)
            {
                continue;
            }
            foreach (string abilityKey in adaptation.GetCurrentAbilityKeys())
            {
                if (!TryGetPassiveEffect(abilityKey, out AdaptationPassiveDefinition? definition))
                {
                    continue;
                }
                if (definition == null)
                {
                    continue;
                }
                foreach (KeywordType grantedKeyword in definition.GrantedKeywords)
                {
                    if (grantedKeyword.Name.Equals(keyword, StringComparison.OrdinalIgnoreCase))
                    {
                        highestLevel = Math.Max(highestLevel, grantedKeyword.Level);
                    }
                }
            }
        }
        if (keyword.Equals(Keywords.Feeder.Name, StringComparison.OrdinalIgnoreCase) && CountAttachedAbilityKey(host, BombusAbilityKey) > 0)
        {
            highestLevel = Math.Max(highestLevel, 1);
        }
        return highestLevel;
    }
    public static int GetBombusFeederBonus(CardInstance host)
    {
        int bombusCount = CountAttachedAbilityKey(host, BombusAbilityKey);
        if (bombusCount == 0)
        {
            return 0;
        }

        return host.HasFeederFromNonBombusSource() ? bombusCount : bombusCount - 1;
    }
    public static bool HasGrantedTrait(CardInstance host, string trait)
    {
        if (host == null || string.IsNullOrWhiteSpace(trait))
        {
            return false;
        }
        foreach (CardInstance adaptation in host.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation)
            {
                continue;
            }
            foreach (string abilityKey in adaptation.GetCurrentAbilityKeys())
            {
                if (!TryGetPassiveEffect(abilityKey, out AdaptationPassiveDefinition? definition))
                {
                    continue;
                }
                if (definition == null)
                {
                    continue;
                }
                foreach (string grantedTrait in definition.GrantedTraits)
                {
                    if (grantedTrait.Equals(trait, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }
    private static bool TryGetPassiveEffect(string abilityKey, out AdaptationPassiveDefinition? definition)
    {
        return BuiltInAdaptationEffectRegistry.TryGetPassiveEffect(abilityKey, out definition);
    }
    public static bool HasFreeMigrationOncePerTurn(CardInstance host)
    {
        if (host == null)
        {
            return false;
        }
        foreach (CardInstance adaptation in host.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation)
            {
                continue;
            }
            foreach (string abilityKey in adaptation.GetCurrentAbilityKeys())
            {
                if (!TryGetPassiveEffect(abilityKey, out AdaptationPassiveDefinition? definition))
                {
                    continue;
                }
                if (definition == null)
                {
                    continue;
                }
                if (definition.GrantsFreeMigrationOncePerTurn)
                {
                    return true;
                }
            }
        }
        return false;
    }
    public static int CountAttachedAbilityKey(CardInstance host, string abilityKey)
    {
        if (host == null || string.IsNullOrWhiteSpace(abilityKey))
        {
            return 0;
        }

        int count = 0;
        foreach (CardInstance adaptation in host.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation || adaptation.GetCurrentZoneName() != CardZones.Attached)
            {
                continue;
            }

            if (adaptation.GetCurrentAbilityKeys().Contains(abilityKey, StringComparer.OrdinalIgnoreCase))
            {
                count++;
            }
        }

        return count;
    }
}
