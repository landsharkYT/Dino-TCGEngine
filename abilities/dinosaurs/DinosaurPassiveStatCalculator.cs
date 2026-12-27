public sealed class DinosaurPassiveStatCalculator
{
    private const string ArmadillosuchusAbilityKey = "armadillosuchus-effect";
    private const string CamarasaurusAbilityKey = "camarasaurus-effect";
    private const string ConcavenatorAbilityKey = "concavenator-effect";
    private const string DeinonychusAbilityKey = "deinoychus-effect";
    private const string OxalaiaAbilityKey = "oxalaia-effect";
    private const string PachyrhinosaurusAbilityKey = "pachyrhinosaurus-effect";
    private const string ParasaurolophusAbilityKey = "parasaurolophus-effect";
    private const string PostosuchusAbilityKey = "postosuchus-effect";
    private const string SimosuchusAbilityKey = "simosuchus-effect";
    private const string TorvosaurusAbilityKey = "torvosaurus-effect";
    private const string WoollyMammothAbilityKey = "woolly-mammoth-effect";
    private const string YutyrannusAbilityKey = "yutyrannus-effect";

    private readonly BoardState _board;

    public DinosaurPassiveStatCalculator(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public int GetAttackBonus(CardInstance dinosaur)
    {
        if (!IsDinosaurInPlay(dinosaur))
        {
            return 0;
        }
        int bonus = 0;
        if (HasAbilityKey(dinosaur, ConcavenatorAbilityKey) && (dinosaur.GetCurrentBiome() == BiomeType.Wetlands || _board.HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey)))
        {
            bonus += 1;
        }
        if (HasAbilityKey(dinosaur, OxalaiaAbilityKey) && _board.GetBiomeEnvironment(dinosaur.GetCurrentBiome()).AppliesAquaticCombatRestrictions)
        {
            bonus += 1;
        }
        if (HasAbilityKey(dinosaur, PachyrhinosaurusAbilityKey))
        {
            if (dinosaur.GetCurrentBiome() == BiomeType.Tundra || _board.HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey))
            {
                bonus += 1;
            }
        }
        if (HasAbilityKey(dinosaur, PostosuchusAbilityKey) && dinosaur.GetCurrentBiome() != BiomeType.Wetlands)
        {
            bonus += 1;
        }
        bonus += GetDeinonychusBonus(dinosaur);
        bonus += GetWoollyMammothBonus(dinosaur);
        bonus += GetTorvosaurusBonus(dinosaur);
        bonus += GetYutyrannusAttackBonus(dinosaur);
        return bonus;
    }
    public int GetDefenseBonus(CardInstance dinosaur)
    {
        if (!IsDinosaurInPlay(dinosaur))
        {
            return 0;
        }
        int bonus = 0;
        if (HasAbilityKey(dinosaur, ArmadillosuchusAbilityKey) && dinosaur.GetCurrentHealth() < dinosaur.GetMaxHealth())
        {
            bonus += 1;
        }
        if (HasAbilityKey(dinosaur, SimosuchusAbilityKey) && dinosaur.GetCurrentBiome() != BiomeType.Wetlands)
        {
            bonus += 1;
        }
        bonus += GetCamarasaurusBonus(dinosaur);
        bonus += GetParasaurolophusBonus(dinosaur);
        bonus += GetTorvosaurusBonus(dinosaur);
        bonus += GetYutyrannusDefenseBonus(dinosaur);
        return bonus;
    }
    private int GetDeinonychusBonus(CardInstance dinosaur)
    {
        if (dinosaur.GetTribeID() != (int)TribeType.Raptors)
        {
            return 0;
        }
        PlayerState? controller = _board.GetController(dinosaur);
        if (controller == null)
        {
            return 0;
        }
        foreach (CardInstance source in _board.GetCardsInBiome(dinosaur.GetCurrentBiome()))
        {
            if (source == dinosaur)
            {
                continue;
            }
            if (_board.GetController(source) != controller)
            {
                continue;
            }
            if (HasAbilityKey(source, DeinonychusAbilityKey))
            {
                // A Raptor gets this bonus from at most one Deinonychus.
                return 1;
            }
        }
        return 0;
    }
    private int GetWoollyMammothBonus(CardInstance dinosaur)
    {
        if (!HasAbilityKey(dinosaur, WoollyMammothAbilityKey))
        {
            return 0;
        }
        PlayerState? controller = _board.GetController(dinosaur);
        if (controller == null)
        {
            return 0;
        }
        int bonus = 0;
        foreach (CardInstance otherDinosaur in _board.GetCardsControlledBy(controller))
        {
            if (otherDinosaur == dinosaur)
            {
                continue;
            }
            if (otherDinosaur.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (otherDinosaur.HasTrait(Traits.Herbivore) || otherDinosaur.HasTrait(Traits.Endotherm))
            {
                bonus += 1;
            }
        }
        return bonus;
    }
    private int GetTorvosaurusBonus(CardInstance dinosaur)
    {
        if (!HasAbilityKey(dinosaur, TorvosaurusAbilityKey))
        {
            return 0;
        }
        PlayerState? controller = _board.GetController(dinosaur);
        if (controller == null)
        {
            return 0;
        }
        foreach (CardInstance otherDinosaur in _board.GetCardsInBiome(dinosaur.GetCurrentBiome()))
        {
            if (otherDinosaur == dinosaur)
            {
                continue;
            }
            if (_board.GetController(otherDinosaur) != controller)
            {
                continue;
            }
            if (otherDinosaur.HasTrait(Traits.Carnivore))
            {
                return 0;
            }
        }
        return 1;
    }
    private int GetYutyrannusAttackBonus(CardInstance dinosaur)
    {
        if (!HasAbilityKey(dinosaur, YutyrannusAbilityKey))
        {
            return 0;
        }
        if (!IsYutyrannusConditionActive(dinosaur))
        {
            return 0;
        }
        return 2;
    }
    private int GetCamarasaurusBonus(CardInstance dinosaur)
    {
        if (!HasAbilityKey(dinosaur, CamarasaurusAbilityKey))
        {
            return 0;
        }
        PlayerState? controller = _board.GetController(dinosaur);
        if (controller == null)
        {
            return 0;
        }
        foreach (CardInstance otherDinosaur in _board.GetCardsInBiome(dinosaur.GetCurrentBiome()))
        {
            if (otherDinosaur == dinosaur)
            {
                continue;
            }
            if (_board.GetController(otherDinosaur) != controller)
            {
                continue;
            }
            if (otherDinosaur.HasKeyword(Keywords.Herd.Name))
            {
                return 1;
            }
        }
        return 0;
    }
    private int GetParasaurolophusBonus(CardInstance dinosaur)
    {
        if (!dinosaur.HasTrait(Traits.Herbivore))
        {
            return 0;
        }
        PlayerState? controller = _board.GetController(dinosaur);
        if (controller == null)
        {
            return 0;
        }
        int bonus = 0;
        foreach (CardInstance source in _board.GetCardsControlledBy(controller))
        {
            if (source == dinosaur)
            {
                continue;
            }
            if (!HasAbilityKey(source, ParasaurolophusAbilityKey))
            {
                continue;
            }
            if (!Biome.AreAdjacent(source.GetCurrentBiome(), dinosaur.GetCurrentBiome()))
            {
                continue;
            }
            bonus += _board.GetHerdBonus(source);
        }
        return bonus;
    }
    private int GetYutyrannusDefenseBonus(CardInstance dinosaur)
    {
        PlayerState? controller = _board.GetController(dinosaur);
        if (controller == null)
        {
            return 0;
        }
        int bonus = 0;
        foreach (CardInstance source in _board.GetCardsControlledBy(controller))
        {
            if (!HasAbilityKey(source, YutyrannusAbilityKey))
            {
                continue;
            }
            if (IsYutyrannusConditionActive(source))
            {
                bonus += 1;
            }
        }
        return bonus;
    }
    private bool IsYutyrannusConditionActive(CardInstance dinosaur)
    {
        if (dinosaur.GetCurrentBiome() == BiomeType.Tundra)
        {
            return true;
        }
        return _board.HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey);
    }
    private bool IsDinosaurInPlay(CardInstance dinosaur)
    {
        if (dinosaur == null)
        {
            return false;
        }
        if (dinosaur.GetCardType() != CardType.Dino)
        {
            return false;
        }
        return _board.IsCardInPlay(dinosaur);
    }
    private bool HasAbilityKey(CardInstance dinosaur, string abilityKey)
    {
        foreach (string currentAbilityKey in dinosaur.GetCurrentAbilityKeys())
        {
            if (currentAbilityKey.Equals(abilityKey, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
