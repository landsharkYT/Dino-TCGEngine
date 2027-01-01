public class AttachmentResolver
{
    private readonly BoardState _board;

    public AttachmentResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public bool AttachAdaptation(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        if(!IsValidAdaptationAttachment(owner, host, adaptation))
        {
            return false;
        }
        int previousMaxHealth = host.GetMaxHealth();
        if (!owner.Hand.Remove(adaptation))
        {
            return false;
        }
        if (!adaptation.SendToAttached())
        {
            owner.Hand.Push(adaptation);
            return false;
        }
        if (!host.AttachCard(adaptation))
        {
            adaptation.SendToHand();
            owner.Hand.Push(adaptation);
            return false;
        }
        _board.SetController(adaptation, owner);
        ApplyMaxHealthIncrease(host, previousMaxHealth);
        return true;
    }
    public bool CanDestroyAttachedAdaptations(CardInstance host)
    {
        if (host == null || !_board.CardsInPlay.Contains(host))
        {
            return false;
        }

        HashSet<long> seenInstanceIDs = new HashSet<long>();
        foreach (CardInstance card in host.GetAttachedCards())
        {
            if (card == null || !seenInstanceIDs.Add(card.GetInstanceID()))
            {
                return false;
            }

            if (card.GetCardType() != CardType.Adaptation)
            {
                continue;
            }

            foreach (CardInstance otherHost in _board.CardsInPlay)
            {
                if (otherHost == host)
                {
                    continue;
                }

                foreach (CardInstance otherAttachment in otherHost.GetAttachedCards())
                {
                    if (otherAttachment != null && otherAttachment.GetInstanceID() == card.GetInstanceID())
                    {
                        return false;
                    }
                }
            }

            if (card.GetCurrentZoneName() != CardZones.Attached || _board.GetController(card) == null)
            {
                return false;
            }
        }

        return true;
    }
    public bool DestroyAttachedAdaptations(CardInstance host, bool hostDied = false)
    {
        if (!CanDestroyAttachedAdaptations(host))
        {
            return false;
        }
        List<CardInstance> adaptations = host.GetAttachedCards().Where(card => card.GetCardType() == CardType.Adaptation).ToList();
        PlayerState? hostController = _board.GetController(host);
        foreach (CardInstance adaptation in adaptations)
        {
            PlayerState owner = _board.GetController(adaptation)!;
            CardInstance? detached = host.DetachSpecificCard(adaptation.GetInstanceID());
            if (detached == null)
            {
                return false;
            }

            if (hostDied && hostController != null && HasAbilityKey(adaptation, "archimylacris-effect"))
            {
                if (!detached.HoldAttachedCardForReturnChoice())
                {
                    host.AttachCard(detached);
                    return false;
                }

                _board.QueueArchimylacrisEffects(new PendingEffect[] { new ArchimylacrisHostDeathChoiceEffect(detached, hostController, owner) });
                continue;
            }

            if (!detached.SendToTarpits() || !owner.AddCardToTarpits(detached))
            {
                return false;
            }
            _board.RemoveController(detached);
        }
        return true;
    }
    public bool SacrificeAttachedAdaptation(CardInstance host, CardInstance adaptation)
    {
        if (host == null || adaptation == null || !_board.IsCardInPlay(host))
        {
            return false;
        }

        if (!host.GetAttachedCards().Contains(adaptation) ||
            adaptation.GetCardType() != CardType.Adaptation ||
            adaptation.GetCurrentZoneName() != CardZones.Attached)
        {
            return false;
        }

        PlayerState? owner = _board.GetController(adaptation);
        if (owner == null || owner.Tarpits.Contains(adaptation))
        {
            return false;
        }

        CardInstance? detached = host.DetachSpecificCard(adaptation.GetInstanceID());
        if (detached == null)
        {
            return false;
        }
        if (!detached.SendToTarpits())
        {
            host.AttachCard(detached);
            return false;
        }

        owner.AddCardToTarpits(detached);
        _board.RemoveController(detached);
        return true;
    }
    public bool CompleteArchimylacrisReturn(CardInstance adaptation, PlayerState owner, bool returnToHand)
    {
        if (adaptation == null || owner == null ||
            adaptation.GetCurrentZoneName() != CardZones.PendingReturn ||
            _board.GetController(adaptation) != owner ||
            owner.Hand.Contains(adaptation) ||
            owner.Tarpits.Contains(adaptation))
        {
            return false;
        }

        if (returnToHand)
        {
            if (!adaptation.SendToHand() || !owner.Hand.Push(adaptation))
            {
                return false;
            }
        }
        else
        {
            if (!adaptation.SendToTarpits() || !owner.AddCardToTarpits(adaptation))
            {
                return false;
            }
        }

        _board.RemoveController(adaptation);
        return true;
    }
    public bool TransferPseudopulex(CardInstance originalHost, CardInstance blocker, CardInstance adaptation)
    {
        if (originalHost == null || blocker == null || adaptation == null ||
            !_board.IsCardInPlay(originalHost) ||
            !_board.IsCardInPlay(blocker) ||
            !originalHost.GetAttachedCards().Contains(adaptation) ||
            adaptation.GetCurrentZoneName() != CardZones.Attached ||
            !HasAbilityKey(adaptation, "pseudopulex-effect") ||
            _board.GetController(adaptation) == null ||
            !CanAttachToThisHost(blocker, adaptation))
        {
            return false;
        }

        CardInstance? detached = originalHost.DetachSpecificCard(adaptation.GetInstanceID());
        if (detached == null)
        {
            return false;
        }

        if (!blocker.AttachCard(detached))
        {
            originalHost.AttachCard(detached);
            return false;
        }

        adaptation.ResetPseudopulexDamage();
        return true;
    }
    private bool IsValidAdaptationAttachment(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        if(owner == null || host == null || adaptation == null)
        {
            return false;
        }
        if (!_board.IsCardInPlay(host))
        {
            return false;
        }
        if (host.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (adaptation.GetCardType() != CardType.Adaptation)
        {
            return false;
        }
        if (!owner.Hand.Contains(adaptation))
        {
            return false;
        }
        return IsAllowedHost(owner, host, adaptation) && CanAttachToThisHost(host, adaptation);
    }
    private bool IsAllowedHost(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        PlayerState? hostController = _board.GetController(host);
        if (hostController == null)
        {
            return false;
        }

        bool enemyHost = hostController != owner;
        bool allowsEitherHost =
            HasAbilityKey(adaptation, "archimylacris-effect") ||
            HasAbilityKey(adaptation, "haidomyrmex-effect") ||
            HasAbilityKey(adaptation, "pseudopulex-effect");
        bool requiresEnemyHost =
            HasAbilityKey(adaptation, "mazothairos-effect") ||
            HasAbilityKey(adaptation, "titanomyrma-effect");

        if (requiresEnemyHost && !enemyHost)
        {
            return false;
        }
        if (!requiresEnemyHost && !allowsEitherHost && enemyHost)
        {
            return false;
        }
        return !enemyHost || !host.IsCamoActive() || HasKeenEyesInBiome(owner, host.GetCurrentBiome());
    }
    private bool HasKeenEyesInBiome(PlayerState owner, BiomeType biome)
    {
        foreach (CardInstance dinosaur in _board.CardsInPlay)
        {
            if (_board.GetController(dinosaur) == owner &&
                dinosaur.IsInPlay() &&
                dinosaur.GetCurrentBiome() == biome &&
                dinosaur.HasKeyword(Keywords.KeenEyes.Name))
            {
                return true;
            }
        }
        return false;
    }
    private static bool HasAbilityKey(CardInstance card, string abilityKey)
    {
        return card.GetCurrentAbilityKeys().Contains(abilityKey, StringComparer.OrdinalIgnoreCase);
    }
    private static bool CanAttachToThisHost(CardInstance host, CardInstance adaptation)
    {
        foreach (string abilityKey in adaptation.GetCurrentAbilityKeys())
        {
            if ((abilityKey.Equals("herd-charge-effect", StringComparison.OrdinalIgnoreCase) ||
                 abilityKey.Equals("follow-the-matriarch-effect", StringComparison.OrdinalIgnoreCase) ||
                 abilityKey.Equals("bombus-cerdanyensis-effect", StringComparison.OrdinalIgnoreCase)) &&
                !host.HasTrait(Traits.Herbivore))
            {
                return false;
            }
            if (abilityKey.Equals("carrion-cache-effect", StringComparison.OrdinalIgnoreCase) && !host.HasTrait(Traits.Carnivore))
            {
                return false;
            }
            if (abilityKey.Equals("pseudopulex-effect", StringComparison.OrdinalIgnoreCase) && host.HasKeyword(Keywords.ThickHide.Name))
            {
                return false;
            }
        }

        return true;
    }
    public bool AttachAdaptationFromStack(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        if (!IsValidAdaptationAttachmentFromStack(owner, host, adaptation))
        {
            return false;
        }
        int previousMaxHealth = host.GetMaxHealth();
        if (!host.AttachCard(adaptation))
        {
            return false;
        }
        if (!adaptation.SendToAttachedFromStack())
        {
            host.DetachSpecificCard(adaptation.GetInstanceID());
            return false;
        }
        _board.SetController(adaptation, owner);
        ApplyMaxHealthIncrease(host, previousMaxHealth);
        return true;
    }
    private bool IsValidAdaptationAttachmentFromStack(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        if (owner == null || host == null || adaptation == null)
        {
            return false;
        }
        if (!_board.IsCardInPlay(host) || host.GetCardType() != CardType.Dino)
        {
            return false;
        }
        return adaptation.GetCardType() == CardType.Adaptation &&
               adaptation.IsOnStack() &&
               IsAllowedHost(owner, host, adaptation) &&
               CanAttachToThisHost(host, adaptation);
    }
    public bool CanAttachAdaptation(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        return IsValidAdaptationAttachment(owner, host, adaptation);
    }
    private void ApplyMaxHealthIncrease(CardInstance host, int previousMaxHealth)
    {
        int maxHealthIncrease = host.GetMaxHealth() - previousMaxHealth;
        if (maxHealthIncrease <= 0)
        {
            return;
        }
        host.ModifyCurrentHealth(maxHealthIncrease, allowExceedingMax: false);
    }
}
