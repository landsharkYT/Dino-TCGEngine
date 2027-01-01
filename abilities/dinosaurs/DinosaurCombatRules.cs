public sealed class DinosaurCombatRules
{
    private const string AegisuchusAbilityKey = "aegisuchus-effect";
    private const string BasilosaurusAbilityKey = "basilosaurus-effect";
    private const string CarbonemysAbilityKey = "carbonemys-effect";
    private const string ChasmosaurusAbilityKey = "chasmosaurus-effect";
    private const string DiplocaulusAbilityKey = "diplocaulus-effect";
    private const string DreadnoughtusAbilityKey = "dreadnoughtus-effect";
    private const string DryosaurusAbilityKey = "dryosaurus-effect";
    private const string EdmontosaurusAbilityKey = "edmontosaurus-effect";
    private const string GiganotosaurusAbilityKey = "giganotosaurus-effect";
    private const string GigantspinosaurusAbilityKey = "gigantspinosaurus-effect";
    private const string KaprosuchusAbilityKey = "kaprosuchus-effect";
    private const string KronosaurusAbilityKey = "kronosaurus-effect";
    private const string LeedsichthysAbilityKey = "leedsichthys-effect";
    private const string OpisthomyzonAbilityKey = "opisthomyzon-effect";
    private const string OxalaiaAbilityKey = "oxalaia-effect";
    private const string TitanoboaAbilityKey = "titanoboa-effect";

    private readonly BoardState _board;

    public DinosaurCombatRules(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public bool CanBlockFearsomeAlone(CardInstance blocker)
    {
        return HasAbilityKey(blocker, ChasmosaurusAbilityKey) || HasAbilityKey(blocker, DreadnoughtusAbilityKey) || HasAbilityKey(blocker, LeedsichthysAbilityKey);
    }
    public bool RequiresHunterChoice(CardInstance dinosaur)
    {
        return HasAbilityKey(dinosaur, AegisuchusAbilityKey) || HasAbilityKey(dinosaur, EdmontosaurusAbilityKey) || HasAbilityKey(dinosaur, LeedsichthysAbilityKey);
    }
    public bool IgnoresIntimidate(CardInstance dinosaur)
    {
        return HasAbilityKey(dinosaur, DreadnoughtusAbilityKey) || HasAbilityKey(dinosaur, LeedsichthysAbilityKey);
    }
    public bool IgnoresApexWhileBlocking(CardInstance blocker)
    {
        return HasAbilityKey(blocker, GiganotosaurusAbilityKey);
    }
    public bool HasOxalaiaReach(CardInstance dinosaur)
    {
        if (dinosaur == null || !HasAbilityKey(dinosaur, OxalaiaAbilityKey))
        {
            return false;
        }
        return _board.GetBiomeEnvironment(dinosaur.GetCurrentBiome()).AppliesAquaticCombatRestrictions;
    }
    public bool IsProtectedFromHasteOrProwler(CardInstance source, CardInstance target)
    {
        if (source == null || target == null)
        {
            return false;
        }

        if (source.GetCardType() != CardType.Dino || target.GetCardType() != CardType.Dino)
        {
            return false;
        }

        PlayerState? sourceController = _board.GetController(source);
        PlayerState? targetController = _board.GetController(target);

        if (sourceController == null || targetController == null)
        {
            return false;
        }

        if (sourceController == targetController)
        {
            return false;
        }

        if (!HasAbilityKey(target, BasilosaurusAbilityKey))
        {
            return false;
        }

        return source.HasKeyword(Keywords.Haste.Name) || source.HasKeyword(Keywords.Prowler.Name);
    }
    public bool PreventsStampedeDamage(CardInstance attacker, List<CardInstance> blockers, CombatState combatState)
    {
        if (attacker == null || blockers == null || combatState == null)
        {
            return false;
        }

        foreach (CardInstance blocker in blockers)
        {
            if (!HasAbilityKey(blocker, ChasmosaurusAbilityKey))
            {
                continue;
            }

            if (!_board.IsCardInPlay(blocker))
            {
                continue;
            }

            if (combatState.IsRemovedFromCombat(blocker))
            {
                continue;
            }

            if (blocker.GetCurrentBiome() != attacker.GetCurrentBiome())
            {
                continue;
            }

            if (combatState.CombatBiomes.TryGetValue(blocker, out BiomeType declaredBiome) && blocker.GetCurrentBiome() != declaredBiome)
            {
                continue;
            }

            return true;
        }

        return false;
    }
    public bool CannotBeGrappled(CardInstance target)
    {
        if (target == null)
        {
            return false;
        }
        if (HasAbilityKey(target, CarbonemysAbilityKey) || HasAbilityKey(target, DiplocaulusAbilityKey) || HasAbilityKey(target, GigantspinosaurusAbilityKey) || HasAbilityKey(target, OpisthomyzonAbilityKey))
        {
            return true;
        }
        if (!HasAbilityKey(target, DryosaurusAbilityKey))
        {
            return false;
        }
        PlayerState? controller = _board.GetController(target);
        if (controller == null)
        {
            return false;
        }
        foreach (CardInstance otherCard in _board.GetCardsControlledBy(controller))
        {
            if (otherCard == target || !otherCard.IsInPlay() || otherCard.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (otherCard.HasTrait(Traits.Herbivore))
            {
                return true;
            }
        }
        return false;
    }
    public bool CanGrapple(CardInstance source, CardInstance target)
    {
        if (source == null || target == null)
        {
            return false;
        }
        long sourceID = source.GetInstanceID();
        if (sourceID <= 0 || sourceID == target.GetInstanceID())
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.Grappler.Name))
        {
            return false;
        }
        if (!_board.AreOpposingCardsInSameBiome(source, target))
        {
            return false;
        }
        if (CannotBeGrappled(target))
        {
            return false;
        }
        int sizeDifference = source.GetCurrentSize() - target.GetCurrentSize();
        if (HasAbilityKey(source, KaprosuchusAbilityKey))
        {
            return sizeDifference >= 1;
        }
        if (HasAbilityKey(source, TitanoboaAbilityKey))
        {
            return sizeDifference >= -1;
        }
        return sizeDifference >= 2;
    }
    public bool IsKronosaurus(CardInstance dinosaur)
    {
        return HasAbilityKey(dinosaur, KronosaurusAbilityKey);
    }
    public bool CannotBeSwallowedWhole(CardInstance target)
    {
        return HasAbilityKey(target, DiplocaulusAbilityKey);
    }
    private bool HasAbilityKey(CardInstance dinosaur, string abilityKey)
    {
        if (dinosaur == null)
        {
            return false;
        }

        foreach (string currentKey in dinosaur.GetCurrentAbilityKeys())
        {
            if (string.Equals(currentKey, abilityKey, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
