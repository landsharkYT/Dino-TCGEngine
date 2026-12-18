public class BoardState
{
    public List<CardInstance> CardsInPlay = new List<CardInstance>();
    private Dictionary<long, PlayerState> _cardControllers = new Dictionary<long, PlayerState>();

    public CardInstance CurrentPhenomenon;

    private CardInstance _nullPhenomenon = new CardInstance(new EffectCardData("No Phenomenon", -1, 0, -1, CardType.Phenomenon), 0);

    public BoardState()
    {
        CurrentPhenomenon = _nullPhenomenon;
    }

    public PlayerState? GetController(CardInstance card)
    {
        if (card == null)
        {
            return null;
        }

        if (_cardControllers.TryGetValue(card.GetInstanceID(), out PlayerState? controller)) // I have never seen "out" before, lets you return an extra value?
        {
            return controller;
        }

        return null;
    }


    public bool AddCardToBoard(PlayerState player, CardInstance card, BiomeType biome)
    {
        if(card == null)
        {
            return false;
        }

        if (card.IsGone())
        {
            return false;
        }

        if (!global::Biome.IsPlayableBiome(biome))
        {
            return false;
        }

        if(card.HasTrait(Traits.Aquatic) && !GetBiomeEnvironment(biome).AllowsAquaticEntry)
        {
            return false;
        }

        if (CardsInPlay.Contains(card)) // checks duplicate card instances
        {
            return false;
        }

        if (!card.DinoEnterPlay(biome))
        {
            return false;
        }
        _cardControllers[card.GetInstanceID()] = player;
        CardsInPlay.Add(card);
        return true;
    }

    public bool MigrateCard(CardInstance card, BiomeType destination)
    {
        if(card == null)
        {
            return false;
        }
        if (!CardsInPlay.Contains(card))
        {
            return false;
        }

        return card.Migrate(destination);
    }

    public List<CardInstance> GetCardsInBiome(BiomeType biome)
    {
        return CardsInPlay.Where(card => card.GetCurrentBiome() == biome).ToList(); // Find every card currently in play whose biome matches the requested biome. Convert the matching results into a new List<CardInstance>.
    }

    public bool RemoveCardFromBoard(CardInstance card)
    {
        if (!CardsInPlay.Contains(card))
        {
            return false;
        }
        CardsInPlay.Remove(card);
        _cardControllers.Remove(card.GetInstanceID());
        return true;
    }

    public bool SendCardToTarpits(CardInstance card)
    {
        if(card == null || !CardsInPlay.Contains(card))
        {
            return false;
        }
        if (card.IsHatching())
        {
            if (!card.SendToVoid())
            {
                return false;
            }
            return RemoveCardFromBoard(card);
        }
        PlayerState? controller = GetController(card);
        if (!card.SendToTarpits())
        {
            return false;
        }
        RemoveCardFromBoard(card);
        if(controller != null)
        {
            controller.AddCardToTarpits(card);
        }
        ResolveDecompose(card, controller);
        return true;
    }

    public bool ResolveUpkeep(PlayerState player)
    {
        bool resolvedAnyCard = false;
        foreach(CardInstance card in CardsInPlay.ToList())
        {
            if(GetController(card) != player)
            {
                continue;
            }
            if(card.IsInTarpits())
            {
                continue;
            }
            resolvedAnyCard = true;
            card.UpkeepCounterChecks();
            if(card.GetCurrentHealth() <= 0)
            {
                ResolveLethalCard(card);
            }
        }
        return resolvedAnyCard;
    }

    public bool ResolveUntap(PlayerState player)
    {
        foreach(CardInstance card in CardsInPlay)
        {
            if(GetController(card) == player)
            {
                card.ResetForTurn();
            }
        }
        return true;
    }

    public List<CardInstance> GetCardsControlledBy(PlayerState player)
    {
        return CardsInPlay.Where(card => GetController(card) == player).ToList();
    }

    public bool CollectCardsSentToTarpits()
    {
        foreach(CardInstance card in CardsInPlay.ToList())
        {
            if(!card.IsInTarpits())
            {
                continue;
            }
            PlayerState? controller = GetController(card);
            RemoveCardFromBoard(card);
            if(controller != null)
            {
                controller.AddCardToTarpits(card);
                ResolveDecompose(card, controller);
            }
        }
        return true;
    }

    public bool ResolveFeeder(PlayerState player)
    {
        if(player == null)
        {
            return false;
        }
        bool resolvedAnyFeeder = false;
        foreach(CardInstance card in CardsInPlay.ToList())
        {
            if(GetController(card) != player)
            {
                continue;
            }
            if (!card.CanTriggerFeeder())
            {
                continue;
            }
            player.AddBiomass(1);
            resolvedAnyFeeder = true;
        }
        return resolvedAnyFeeder;
    }

    public bool MigrateWithRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        if(player == null || card == null)
        {
            return false;
        }
        if (!CardsInPlay.Contains(card))
        {
            return false;
        }
        if(GetController(card) != player)
        {
            return false;
        }
        return card.MigrateWithRunner(destination);
    }

    public bool ResolveLethalCard(CardInstance card, CardInstance? combatSource = null)
    {
        if(card == null)
        {
            return false;
        }
        if (!CardsInPlay.Contains(card))
        {
            return false;
        }
        if(card.GetCurrentHealth() > 0)
        {
            return false;
        }
        PlayerState? controller = GetController(card);
        if(controller != null && card.GetKeywordLevel(Keywords.Regeneration.Name) > 0 && !card.HasUsedRegenerationThisTurn() && controller.GetCurrentBiomass() >= 2)
        {
            if(controller.SpendBiomass(2) && card.Regenerate())
            {
                return true;
            }
            controller.AddBiomass(2);
        }
        ResolveDeathTriggers(card, combatSource);
        return SendCardToTarpits(card);
    }

    public BiomeTemperature GetBiomeTemperature(BiomeType biome)
    {
        return Biome.GetBiomeTemperature(biome);
    }

    public int GetEffectiveAttack(CardInstance card)
    {
        if(card == null)
        {
            return 0;
        }
        int attack = card.GetCurrentAttack();
        if(card.HasTrait(Traits.Ectotherm) && GetBiomeTemperature(card.GetCurrentBiome()) == BiomeTemperature.Hot)
        {
            attack += 2;
        }
        if (HasTerritorialAdvantage(card))
        {
            attack += 2;
        }
        attack += GetPackAnimalBonus(card);
        return attack;
    }

    public int GetEffectiveDefense(CardInstance card)
    {
        if(card == null)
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
        return defense;
    }

    public BiomeEnvironment GetBiomeEnvironment(BiomeType biome)
    {
        return global::Biome.GetBaseEnvironment(biome);
    }

    public int GetBoneCollectorBonus(CardInstance card)
    {
        if(card == null)
        {
            return 0;
        }
        if (!CardsInPlay.Contains(card))
        {
            return 0;
        }
        if (!card.HasKeyword(Keywords.BoneCollector.Name))
        {
            return 0;
        }
        PlayerState? controller = GetController(card);
        if(controller == null){
            return 0;
        }
        return Math.Min(3, controller.Tarpits.Size() / 2);
    }

    private bool ResolveDecompose(CardInstance card, PlayerState? controller)
    {
        if(card == null || controller == null)
        {
            return false;
        }
        if (!card.HasKeyword(Keywords.Decompose.Name))
        {
            return false;
        }
        return controller.AddBiomass(1);
    }

    private void ResolveDeathTriggers(CardInstance deadCard, CardInstance? combatSource)
    {
        if(combatSource == null)
        {
            return;
        }
        if (!deadCard.HasKeyword(Keywords.DeathThroes.Name))
        {
            return;
        }
        if (!CardsInPlay.Contains(combatSource))
        {
            return;
        }
        PlayerState? deadCardController = GetController(deadCard);
        PlayerState? sourceController = GetController(combatSource);
        if(deadCardController == null || sourceController == null)
        {
            return;
        }
        if(deadCardController == sourceController)
        {
            return;
        }
        int damage = deadCard.GetPrintedAttack();
        combatSource.ModifyCurrentHealthWithoutDeathResolution(-damage, false);
        if(combatSource.GetCurrentHealth() <= 0)
        {
            ResolveLethalCard(combatSource);
        }
    }

    public bool IsCardInPlay(CardInstance? card)
    {
        return card != null && CardsInPlay.Contains(card) && card.IsInPlay();
    }

    private bool HasTerritorialAdvantage(CardInstance card)
    {
        if (!IsCardInPlay(card))
        {
            return false;
        }
        if (!card.HasKeyword(Keywords.Territorial.Name))
        {
            return false;
        }
        PlayerState? controller = GetController(card);
        if(controller == null)
        {
            return false;
        }
        return !GetCardsInBiome(card.GetCurrentBiome()).Any(otherCard => otherCard != card && GetController(otherCard) == controller);
    }

    public int GetHerdBonus(CardInstance card)
    {
        if (!IsCardInPlay(card))
        {
            return 0;
        }
        if (!card.HasKeyword(Keywords.Herd.Name))
        {
            return 0;
        }
        PlayerState? controller = GetController(card);
        if(controller == null)
        {
            return 0;
        }
        // Count other Herd dinosaurs controlled by the same player in this card's biome.
        return CardsInPlay.Count(otherCard => otherCard != card && otherCard.IsInPlay() && otherCard.GetCurrentBiome() == card.GetCurrentBiome() && GetController(otherCard) == controller && otherCard.HasKeyword(Keywords.Herd.Name));
    }

    public int GetPackAnimalBonus(CardInstance card)
    {
        if (!IsCardInPlay(card))
        {
            return 0;
        }
        if (card.IsHatching())
        {
            return 0;
        }
        if (!card.HasKeyword(Keywords.PackAnimal.Name))
        {
            return 0;
        }
        PlayerState? controller = GetController(card);
        if(controller == null)
        {
            return 0;
        }
        int speciesID = card.GetSpeciesID();
        // Count other same-species, non-Hatchling Pack Animals controlled by the same player in this biome.
        return CardsInPlay.Count(otherCard => otherCard != card && otherCard.IsInPlay() && !otherCard.IsHatching() && otherCard.GetCurrentBiome() == card.GetCurrentBiome() && GetController(otherCard) == controller && otherCard.HasKeyword(Keywords.PackAnimal.Name) && otherCard.GetSpeciesID() == speciesID);
    }

    public bool ResolveNesting(PlayerState player, CardInstanceIDGenerator idGenerator)
    {
        if(player == null || idGenerator == null)
        {
            return false;
        }
        bool createdAnyHatchling = false;

        foreach(CardInstance parent in CardsInPlay.ToList())
        {
            if(GetController(parent) != player)
            {
                continue;
            }
            if (!parent.IsInPlay())
            {
                continue;
            }
            if (parent.HasUsedNestingThisTurn())
            {
                continue;
            }
            if (!parent.HasKeyword(Keywords.Nesting.Name))
            {
                continue;
            }
            CardInstance hatchling = Hatchling.Create(parent, idGenerator.GetNextID());
            if(!AddCardToBoard(player, hatchling, parent.GetCurrentBiome()))
            {
                continue;
            }
            parent.MarkNestingUsedThisTurn();
            createdAnyHatchling = true;
        }
        return createdAnyHatchling;
    }

}