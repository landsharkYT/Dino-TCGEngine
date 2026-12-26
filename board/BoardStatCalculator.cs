public class BoardStatCalculator
{
    private readonly BoardState _board;
    private readonly DinosaurPassiveStatCalculator _dinosaurPassiveStatCalculator;

    public BoardStatCalculator(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
        _dinosaurPassiveStatCalculator = new DinosaurPassiveStatCalculator(board);
    }
    public BiomeTemperature GetBiomeTemperature(BiomeType biome)
    {
        return Biome.GetBiomeTemperature(biome);
    }
    public BiomeEnvironment GetBiomeEnvironment(BiomeType biome)
    {
        return Biome.GetBaseEnvironment(biome);
    }
    public int GetBoneCollectorBonus(CardInstance card)
    {
        if (!_board.IsCardInPlay(card))
        {
            return 0;
        }
        if (!card.HasKeyword(Keywords.BoneCollector.Name))
        {
            return 0;
        }
        PlayerState? controller = _board.GetController(card);
        if (controller == null)
        {
            return 0;
        }
        return Math.Min(3, controller.Tarpits.Size() / 2);
    }
    private bool HasTerritorialAdvantage(CardInstance card)
    {
        if (!_board.IsCardInPlay(card))
        {
            return false;
        }
        if (!card.HasKeyword(Keywords.Territorial.Name))
        {
            return false;
        }
        PlayerState? controller = _board.GetController(card);
        if (controller == null)
        {
            return false;
        }
        foreach (CardInstance otherCard in
            _board.GetCardsInBiome(card.GetCurrentBiome()))
        {
            if (otherCard == card)
            {
                continue;
            }
            if (_board.GetController(otherCard) == controller)
            {
                return false;
            }
        }
        return true;
    }
    public int GetHerdBonus(CardInstance card)
    {
        if (!_board.IsCardInPlay(card))
        {
            return 0;
        }
        if (!card.HasKeyword(Keywords.Herd.Name))
        {
            return 0;
        }
        PlayerState? controller = _board.GetController(card);
        if (controller == null)
        {
            return 0;
        }
        return _board.CardsInPlay.Count(otherCard => IsValidHerdCompanion(card, otherCard, controller));
    }

    private bool IsValidHerdCompanion(CardInstance card, CardInstance otherCard, PlayerState controller)
    {
        if (otherCard == card)
        {
            return false;
        }
        if (!otherCard.IsInPlay())
        {
            return false;
        }
        if (otherCard.GetCurrentBiome() != card.GetCurrentBiome())
        {
            return false;
        }
        if (_board.GetController(otherCard) != controller)
        {
            return false;
        }
        return otherCard.HasKeyword(Keywords.Herd.Name);
    }

    public int GetPackAnimalBonus(CardInstance card)
    {
        if (!_board.IsCardInPlay(card))
        {
            return 0;
        }
        if (card.IsHatchling())
        {
            return 0;
        }
        if (!card.HasKeyword(Keywords.PackAnimal.Name))
        {
            return 0;
        }
        PlayerState? controller = _board.GetController(card);
        if (controller == null)
        {
            return 0;
        }
        string? speciesKey = card.GetSpeciesKey();
        return _board.CardsInPlay.Count(otherCard => IsValidPackAnimalCompanion(card, otherCard, controller, speciesKey));
    }

    private bool IsValidPackAnimalCompanion(CardInstance card, CardInstance otherCard, PlayerState controller, string? speciesKey)
    {
        if (otherCard == card)
        {
            return false;
        }
        if(speciesKey == null)
        {
            return false;
        }
        if (!otherCard.IsInPlay())
        {
            return false;
        }
        if (otherCard.IsHatchling())
        {
            return false;
        }
        if (otherCard.GetCurrentBiome() != card.GetCurrentBiome())
        {
            return false;
        }
        if (_board.GetController(otherCard) != controller)
        {
            return false;
        }
        if (!otherCard.HasKeyword(Keywords.PackAnimal.Name))
        {
            return false;
        }
        return otherCard.GetSpeciesKey() == speciesKey;
    }

    public int GetEffectiveAttack(CardInstance card)
    {
        if (card == null)
        {
            return 0;
        }
        int attack = card.GetCurrentAttack();
        if (card.HasTrait(Traits.Ectotherm) && GetBiomeTemperature(card.GetCurrentBiome()) == BiomeTemperature.Hot)
        {
            attack += 2;
        }
        if (HasTerritorialAdvantage(card))
        {
            attack += 2;
        }
        attack += GetPackAnimalBonus(card);
        attack += _dinosaurPassiveStatCalculator.GetAttackBonus(card);
        return attack;
    }

    public int GetEffectiveDefense(CardInstance card)
    {
        if (card == null)
        {
            return 0;
        }
        int defense = card.GetCurrentDefense();
        defense += GetBoneCollectorBonus(card);
        defense += GetHerdBonus(card);
        if (HasTerritorialAdvantage(card))
        {
            defense += 1;
        }
        defense += _dinosaurPassiveStatCalculator.GetDefenseBonus(card);
        return defense;
    }
}
