public class PhenomenonResolver
{
    private readonly BoardState _board;
    private readonly PhenomenonState _phenomenonState;

    public PhenomenonResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
        _phenomenonState = new PhenomenonState();
    }

    public CardInstance CurrentPhenomenon => _phenomenonState.CurrentPhenomenon;

    public bool IsCurrentPhenomenon(CardInstance? card)
    {
        return _phenomenonState.IsCurrentPhenomenon(card);
    }
    public bool HasCurrentPhenomenonAbility(string abilityKey)
    {
        if (string.IsNullOrWhiteSpace(abilityKey))
        {
            return false;
        }
        CardInstance phenomenon = CurrentPhenomenon;
        if (!IsCurrentPhenomenon(phenomenon))
        {
            return false;
        }
        foreach (string currentAbilityKey in phenomenon.GetCurrentAbilityKeys())
        {
            if (string.Equals(currentAbilityKey, abilityKey, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
    public bool AddPhenomenonToBoard(PlayerState player, CardInstance phenomenon)
    {
        if (player == null || !CanEnterPhenomenon(phenomenon))
        {
            return false;
        }
        if (phenomenon.GetCardType() != CardType.Phenomenon)
        {
            return false;
        }
        if (IsCurrentPhenomenon(CurrentPhenomenon))
        {
            if (!DestroyCurrentPhenomenon())
            {
                return false;
            }
        }
        if (!phenomenon.EffectEnterPlay())
        {
            return false;
        }
        if (!_phenomenonState.SetCurrentPhenomenon(phenomenon, player))
        {
            return false;
        }
        _board.SetController(phenomenon, player);
        foreach (CardInstance dinosaur in _board.GetCardsInPlay())
        {
            if (dinosaur.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (!ApplyPhenomenonModifiers(phenomenon, dinosaur))
            {
                return false;
            }
        }
        if (!ResolvePhenomenonEntryEffects(phenomenon))
        {
            return false;
        }
        return true;
    }
    public bool DestroyCurrentPhenomenon()
    {
        CardInstance phenomenon = CurrentPhenomenon;

        if (!IsCurrentPhenomenon(phenomenon))
        {
            return false;
        }
        PlayerState? controller = _phenomenonState.Controller;
        if (controller == null)
        {
            return false;
        }
        if (!phenomenon.SendToTarpits())
        {
            return false;
        }
        if (!controller.AddCardToTarpits(phenomenon))
        {
            return false;
        }
        if (!RemovePhenomenonModifiersFromBoard(phenomenon))
        {
            return false;
        }
        _board.RemoveController(phenomenon);
        _phenomenonState.ClearCurrentPhenomenon();
        return true;
    }
    public bool ApplyCurrentPhenomenonToDinosaur(CardInstance dinosaur)
    {
        if (dinosaur == null)
        {
            return false;
        }
        if (dinosaur.GetCardType() != CardType.Dino)
        {
            return true;
        }
        CardInstance phenomenon = CurrentPhenomenon;
        if (!IsCurrentPhenomenon(phenomenon))
        {
            return true;
        }
        return ApplyPhenomenonModifiers(phenomenon, dinosaur);
    }
    public bool RemoveCurrentPhenomenonFromDinosaur(CardInstance dinosaur)
    {
        if (dinosaur == null)
        {
            return false;
        }
        if (dinosaur.GetCardType() != CardType.Dino)
        {
            return true;
        }
        CardInstance phenomenon = CurrentPhenomenon;
        if (!IsCurrentPhenomenon(phenomenon))
        {
            return true;
        }
        bool removedStatModifiers = dinosaur.RemoveOngoingStatModifiers(phenomenon.GetInstanceID());
        bool removedAbilityGrants = dinosaur.RemoveOngoingAbilityGrants(phenomenon.GetInstanceID());
        return removedStatModifiers && removedAbilityGrants;
    }
    private bool ApplyPhenomenonModifiers(CardInstance phenomenon, CardInstance dinosaur)
    {
        if (!ApplyPhenomenonAbilityGrants(phenomenon, dinosaur))
        {
            return false;
        }
        return ApplyPhenomenonStatBonuses(phenomenon, dinosaur);
    }
    private bool ApplyPhenomenonAbilityGrants(CardInstance phenomenon, CardInstance dinosaur)
    {
        foreach (string abilityKey in phenomenon.GetCurrentAbilityKeys())
        {
            if (!BuiltInPhenomenonEffectRegistry.TryGetAbilityGrantEffect(abilityKey, out PhenomenonAbilityGrantDefinition? definition))
            {
                continue;
            }
            if (definition == null || !DoesAbilityGrantApplyToDinosaur(definition, dinosaur))
            {
                continue;
            }
            foreach (string trait in definition.GrantedTraits)
            {
                if (!dinosaur.AddOngoingTraitGrant(phenomenon.GetInstanceID(), trait))
                {
                    return false;
                }
            }
            foreach (KeywordType keyword in definition.GrantedKeywords)
            {
                if (!dinosaur.AddOngoingKeywordGrant(phenomenon.GetInstanceID(), keyword))
                {
                    return false;
                }
            }
        }
        return true;
    }
    private bool DoesAbilityGrantApplyToDinosaur(PhenomenonAbilityGrantDefinition definition, CardInstance dinosaur)
    {
        if (definition.RequiredTrait == null)
        {
            return true;
        }
        return dinosaur.HasTrait(definition.RequiredTrait);
    }
    private bool ApplyPhenomenonStatBonuses(CardInstance phenomenon, CardInstance dinosaur)
    {
        foreach (TemporaryStat stat in Enum.GetValues<TemporaryStat>())
        {
            int amount = GetPhenomenonStatBonus(phenomenon, dinosaur, stat);
            if (amount == 0)
            {
                continue;
            }
            if (!dinosaur.AddOngoingStatModifier(phenomenon.GetInstanceID(), stat, amount))
            {
                return false;
            }
        }
        if (dinosaur.GetCurrentHealth() <= 0)
        {
            return _board.ResolveLethalCard(dinosaur);
        }
        return true;
    }
    private bool RemovePhenomenonModifiersFromBoard(CardInstance phenomenon)
    {
        foreach (CardInstance dinosaur in _board.CardsInPlay)
        {
            if (dinosaur.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (!dinosaur.RemoveOngoingStatModifiers(phenomenon.GetInstanceID()))
            {
                return false;
            }
            if (!dinosaur.RemoveOngoingAbilityGrants(phenomenon.GetInstanceID()))
            {
                return false;
            }
        }
        return true;
    }
    private int GetPhenomenonStatBonus(CardInstance phenomenon, CardInstance dinosaur, TemporaryStat stat)
    {
        int totalBonus = 0;
        foreach (string abilityKey in phenomenon.GetCurrentAbilityKeys())
        {
            if (DinosaurPhenomenonImmunity.IgnoresEffect(dinosaur, abilityKey))
            {
                continue;
            }
            if (!BuiltInPhenomenonEffectRegistry.TryGetPassiveEffect(abilityKey, out PhenomenonPassiveDefinition? definition))
            {
                continue;
            }
            if (definition == null)
            {
                continue;
            }
            foreach (PhenomenonStatBonus bonus in definition.StatBonuses)
            {
                if (bonus.Stat != stat)
                {
                    continue;
                }
                if (!DoesStatBonusApplyToDinosaur(bonus, dinosaur))
                {
                    continue;
                }
                totalBonus += bonus.Amount;
            }
        }
        return totalBonus;
    }
    private bool DoesStatBonusApplyToDinosaur(PhenomenonStatBonus bonus, CardInstance dinosaur)
    {
        if (bonus.RequiredBiome.HasValue &&
            dinosaur.GetCurrentBiome() != bonus.RequiredBiome.Value)
        {
            return false;
        }
        if (bonus.ExcludedBiome.HasValue &&
            dinosaur.GetCurrentBiome() == bonus.ExcludedBiome.Value)
        {
            return false;
        }
        if (bonus.RequiredTrait != null && !dinosaur.HasTrait(bonus.RequiredTrait))
        {
            return false;
        }
        if (bonus.ExcludedTrait != null && dinosaur.HasTrait(bonus.ExcludedTrait))
        {
            return false;
        }
        return true;
    }
    private bool CanEnterPhenomenon(CardInstance phenomenon)
    {
        if (phenomenon == null)
        {
            return false;
        }
        if (phenomenon.GetCardType() != CardType.Phenomenon)
        {
            return false;
        }
        if (phenomenon.IsGone())
        {
            return false;
        }
        if (phenomenon.IsInPlay())
        {
            return false;
        }
        return true;
    }
    public bool CanUsePhenomenonBiomassBonus(PlayerState player)
    {
        if (player == null)
        {
            return false;
        }
        CardInstance phenomenon = CurrentPhenomenon;
        if (!IsCurrentPhenomenon(phenomenon))
        {
            return false;
        }
        if (_phenomenonState.Controller != player)
        {
            return false;
        }
        BiomeType requiredBiome = BiomeType.None;
        bool hasBiomassBonus = false;
        foreach (string abilityKey in phenomenon.GetCurrentAbilityKeys())
        {
            if (string.Equals(abilityKey, BuiltInPhenomenonEffectRegistry.OvergrowthAbilityKey, StringComparison.OrdinalIgnoreCase))
            {
                requiredBiome = BiomeType.Plains;
                hasBiomassBonus = true;
                break;
            }
            if (string.Equals(abilityKey, BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey, StringComparison.OrdinalIgnoreCase))
            {
                requiredBiome = BiomeType.Tundra;
                hasBiomassBonus = true;
                break;
            }
        }
        if (!hasBiomassBonus)
        {
            return false;
        }
        foreach (CardInstance dinosaur in _board.GetCardsInPlay())
        {
            if (dinosaur.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (_board.GetController(dinosaur) != player)
            {
                continue;
            }
            if (dinosaur.GetCurrentBiome() == requiredBiome)
            {
                return true;
            }
        }
        return false;
    }
    private bool ResolvePhenomenonEntryEffects(CardInstance phenomenon)
    {
        foreach (string abilityKey in phenomenon.GetCurrentAbilityKeys())
        {
            if (string.Equals(abilityKey, BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey, StringComparison.OrdinalIgnoreCase) &&
                !DestroyAttachedSwarmAdaptations())
            {
                return false;
            }

            if (string.Equals(abilityKey, BuiltInPhenomenonEffectRegistry.LavaEruptionAbilityKey, StringComparison.OrdinalIgnoreCase))
            {
                LavaEruptionPhenomenonEffect effect = new LavaEruptionPhenomenonEffect();
                if (!effect.Resolve(_board))
                {
                    return false;
                }
            }
        }

        return true;
    }
    private bool DestroyAttachedSwarmAdaptations()
    {
        List<(CardInstance Host, CardInstance Adaptation)> swarmAttachments = new();

        foreach (CardInstance host in _board.GetCardsInPlay())
        {
            foreach (CardInstance adaptation in host.GetAttachedCards())
            {
                if (adaptation.GetCardType() == CardType.Adaptation && adaptation.HasTrait(Traits.Swarm))
                {
                    swarmAttachments.Add((host, adaptation));
                }
            }
        }

        // Check every affected host before removing the first attachment.
        foreach (CardInstance host in swarmAttachments.Select(entry => entry.Host).Distinct())
        {
            if (!_board.CanDestroyAttachedAdaptations(host))
            {
                return false;
            }
        }

        foreach ((CardInstance host, CardInstance adaptation) in swarmAttachments)
        {
            if (!_board.SacrificeAttachedAdaptation(host, adaptation))
            {
                return false;
            }
        }

        return true;
    }
}
