public sealed class DinosaurCombatDamageCalculator
{
    private const string AcrocanthosaurusAbilityKey = "acrocanthosaurus-effect";
    private const string AquilopsAbilityKey = "aquilops-effect";
    private const string BeelzubufoAbilityKey = "beelzubufo-effect";
    private const string ElasmosaurusAbilityKey = "elasmosaurus-effect";
    private const string HatzegopteryxAbilityKey = "hatzegopteryx-effect";
    private const string HelicoprionAbilityKey = "helicoprion-effect";
    private const string IrritatorAbilityKey = "irritator-effect";
    private const string LiopleurodonAbilityKey = "liopleurodon-effect";
    private const string LivyatanAbilityKey = "livyatan-effect";
    private const string MachimosaurusAbilityKey = "machimosaurus-effect";
    private const string MeganeuropsisAbilityKey = "meganeuropsis-effect";
    private const string RhamphorhynchusAbilityKey = "rhamphorhynchus-effect";
    private const string RhamphosuchusAbilityKey = "rhamphosuchus-effect";
    private const string SaurophaganaxAbilityKey = "saurophaganax-effect";
    private const string ShastasaurusAbilityKey = "shastasaurus-effect";
    private const string SimosuchusAbilityKey = "simosuchus-effect";
    private const string SuchomimusAbilityKey = "suchomimus-effect";
    private const string TarbosaurusAbilityKey = "tarbosaurus-effect";
    private const string TropeognathusAbilityKey = "tropeognathus-effect";
    private const string TyrannosaurusRexAbilityKey = "tyrannosaurus-rex-effect";
    private const string TyrannotitanAbilityKey = "tyrannotitan-effect";

    private readonly BoardState _board;

    public DinosaurCombatDamageCalculator(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public int GetAttackingAttack(CardInstance attacker)
    {
        if (attacker == null || attacker.GetCardType() != CardType.Dino || !_board.IsCardInPlay(attacker))
        {
            return 0;
        }
        return Math.Max(0, _board.GetEffectiveAttack(attacker) + GetAquilopsAttackBonus(attacker));
    }
    private int GetAquilopsAttackBonus(CardInstance attacker)
    {
        if (!HasAbilityKey(attacker, AquilopsAbilityKey))
        {
            return 0;
        }
        PlayerState? controller = _board.GetController(attacker);
        if (controller == null)
        {
            return 0;
        }
        foreach (CardInstance otherDinosaur in _board.GetCardsControlledBy(controller))
        {
            if (otherDinosaur == attacker || otherDinosaur.GetCardType() != CardType.Dino || !_board.IsCardInPlay(otherDinosaur))
            {
                continue;
            }
            if (otherDinosaur.GetCurrentBiome() == attacker.GetCurrentBiome() && otherDinosaur.HasTrait(Traits.Herbivore))
            {
                return 1;
            }
        }
        return 0;
    }
    public int GetCombatAttackAgainstBlockers(CardInstance source, List<CardInstance> blockers)
    {
        if (source == null || blockers == null)
        {
            return 0;
        }
        int attack = GetAttackingAttack(source);
        foreach (CardInstance blocker in blockers)
        {
            if (!IsValidDinosaurPair(source, blocker))
            {
                continue;
            }
            if (!HasAbilityKey(blocker, TarbosaurusAbilityKey))
            {
                continue;
            }
            if (!source.WasGrappledBy(blocker.GetInstanceID()))
            {
                continue;
            }
            attack -= 2;
        }
        if (blockers.Any(blocker => HasMeganeuropsisMatchup(source, blocker)))
        {
            attack += 1;
        }
        return Math.Max(0, attack);
    }
    public int GetCombatAttackAgainst(CardInstance source, CardInstance opposingDinosaur)
    {
        if (!IsValidDinosaurPair(source, opposingDinosaur))
        {
            return 0;
        }
        int attack = _board.GetEffectiveAttack(source);
        if (HasAbilityKey(opposingDinosaur, TarbosaurusAbilityKey) && source.WasGrappledBy(opposingDinosaur.GetInstanceID()))
        {
            attack -= 2;
        }
        return Math.Max(0, attack);
    }
    public int GetCombatDamageBonus(CardInstance source, CardInstance target, bool sourceIsAttacking, CombatState combatState)
    {
        if (!IsValidDinosaurPair(source, target))
        {
            return 0;
        }

        int bonus = 0;

        if (sourceIsAttacking && HasAbilityKey(source, AcrocanthosaurusAbilityKey) && target.GetCurrentHealth() > source.GetCurrentHealth())
        {
            bonus += 2;
        }

        if (HasAbilityKey(source, BeelzubufoAbilityKey) && target.GetTribeID() == (int)TribeType.Arthropods)
        {
            bonus += 2;
        }

        if (HasAbilityKey(source, HatzegopteryxAbilityKey) && target.HasTrait(Traits.Herbivore))
        {
            bonus += 2;
        }

        if (HasAbilityKey(source, HelicoprionAbilityKey) && _board.GetEffectiveDefense(target) == 0)
        {
            bonus += 2;
        }

        if (sourceIsAttacking && HasAbilityKey(source, IrritatorAbilityKey) && target.GetCurrentSize() <= 3)
        {
            bonus += 1;
        }

        if (HasAbilityKey(source, LiopleurodonAbilityKey) && target.GetCurrentHealth() < target.GetMaxHealth())
        {
            bonus += 2;
        }

        if (HasAbilityKey(source, MachimosaurusAbilityKey) && target.GetPrintedDefense() >= 2)
        {
            bonus += 2;
        }

        if (HasAbilityKey(source, RhamphorhynchusAbilityKey) && target.HasTrait(Traits.Aquatic))
        {
            bonus += 1;
        }

        if (HasAbilityKey(source, RhamphosuchusAbilityKey) && target.HasTrait(Traits.Aquatic))
        {
            bonus += 1;
        }

        if (HasAbilityKey(source, SaurophaganaxAbilityKey) && target.HasTrait(Traits.Herbivore))
        {
            bonus += 2;
        }

        if (sourceIsAttacking && HasAbilityKey(source, ShastasaurusAbilityKey) && target.GetCurrentSize() <= 4)
        {
            bonus += 2;
        }

        if (HasAbilityKey(source, SuchomimusAbilityKey) && source.GetCurrentBiome() == BiomeType.Wetlands && target.HasTrait(Traits.Aquatic))
        {
            bonus += 2;
        }

        if (HasTropeognathusBonus(source, target, combatState))
        {
            bonus += 2;
        }

        if (HasAbilityKey(source, TyrannotitanAbilityKey) && target.HasCounter(Counters.Bleed.Name))
        {
            bonus += 2;
        }

        return bonus;
    }
    public bool PreventsCombatDamage(CardInstance source, CardInstance target, bool sourceIsAttacking)
    {
        if (!IsValidDinosaurPair(source, target))
        {
            return false;
        }
        if (!sourceIsAttacking && HasMeganeuropsisMatchup(target, source))
        {
            return true;
        }
        if (!sourceIsAttacking && HasAbilityKey(target, ElasmosaurusAbilityKey) && (source.HasTrait(Traits.Flying) || source.GetCurrentSize() <= 4))
        {
            return true;
        }
        if (HasAbilityKey(target, SimosuchusAbilityKey) && target.GetCurrentBiome() != BiomeType.Wetlands && source.HasTrait(Traits.Flying))
        {
            return true;
        }
        return false;
    }
    public int GetDefenseForCombatDamage(CardInstance source, CardInstance target, bool sourceIsAttacking)
    {
        int defense = _board.GetEffectiveDefense(target);

        if (!sourceIsAttacking)
        {
            return Math.Max(0, defense);
        }

        if (HasAbilityKey(source, IrritatorAbilityKey) && target.GetCurrentSize() <= 3)
        {
            return 0;
        }

        if (HasAbilityKey(source, LivyatanAbilityKey) && target.GetCurrentSize() >= 7)
        {
            return 0;
        }

        if (HasAbilityKey(source, TyrannosaurusRexAbilityKey))
        {
            defense -= 2;
        }

        return Math.Max(0, defense);
    }
    private bool HasTropeognathusBonus(CardInstance source, CardInstance target, CombatState combatState)
    {
        if (!HasAbilityKey(source, TropeognathusAbilityKey))
        {
            return false;
        }

        bool targetQualifies = target.HasTrait(Traits.Aquatic) || target.GetCurrentSize() <= 3;

        if (!targetQualifies)
        {
            return false;
        }

        return combatState.TropeognathusBonusTargets.Add((source, target));
    }
    private bool HasMeganeuropsisMatchup(CardInstance attacker, CardInstance enemy)
    {
        if (!IsValidDinosaurPair(attacker, enemy) || !HasAbilityKey(attacker, MeganeuropsisAbilityKey))
        {
            return false;
        }

        return enemy.HasTrait(Traits.Flying) || enemy.GetCurrentSize() == 1;
    }
    private bool IsValidDinosaurPair(CardInstance source, CardInstance target)
    {
        if (source == null || target == null)
        {
            return false;
        }

        if (source.GetCardType() != CardType.Dino || target.GetCardType() != CardType.Dino)
        {
            return false;
        }

        if (!_board.IsCardInPlay(source) || !_board.IsCardInPlay(target))
        {
            return false;
        }

        return true;
    }
    private bool HasAbilityKey(CardInstance dinosaur, string abilityKey)
    {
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
