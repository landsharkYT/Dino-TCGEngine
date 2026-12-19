
using System.Security.Cryptography.X509Certificates;

public class BoardState
{
    public List<CardInstance> CardsInPlay = new List<CardInstance>();
    private Dictionary<long, PlayerState> _cardControllers = new Dictionary<long, PlayerState>();
    private Dictionary<CardInstance, CardInstance> _symbiosisHosts = new Dictionary<CardInstance, CardInstance>();

    public CardInstance CurrentPhenomenon;

    private CardInstance _nullPhenomenon = new CardInstance(new EffectCardData("No Phenomenon", -1, 0, -1, CardType.Phenomenon), 0);
    private PlayerState? _phenomenonController;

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
    
    public bool IsCurrentPhenomenon(CardInstance card)
    {
        return card != null && card == CurrentPhenomenon && card != _nullPhenomenon && card.GetCurrentZoneName() == CardZones.InPlay;
    }

    public bool DestoryCurrentPhenomenon()
    {
        if (!IsCurrentPhenomenon(CurrentPhenomenon))
        {
            return false;
        }
        if(_phenomenonController == null)
        {
            return false;
        }
        CardInstance phenomenon = CurrentPhenomenon;
        if (!phenomenon.SendToTarpits())
        {
            return false;
        }
        if (!_phenomenonController.AddCardToTarpits(phenomenon))
        {
            return false;
        }
        _cardControllers.Remove(phenomenon.GetInstanceID());
        _phenomenonController = null;
        CurrentPhenomenon = _nullPhenomenon;
        return true;
    }

    public bool ResolveDevastate(CardInstance source, CardInstance target)
    {
        if(source == null || target == null)
        {
            return false;
        }
        if (!IsCardInPlay(source))
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.Devastate.Name))
        {
            return false;
        }
        if (!IsCurrentPhenomenon(target))
        {
            return false;
        }
        return DestoryCurrentPhenomenon();
    }

    public IReadOnlyList<CardInstance> GetCardsInPlay()
    {
        return CardsInPlay.AsReadOnly();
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
        ResolveSymbiosisHostLeaving(card);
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

    public bool ResolveSwallowWhole(CardInstance source, CardInstance target)
    {
        if(source == null || target == null)
        {
            return false;
        }
        if(!IsCardInPlay(source) || !IsCardInPlay(target))
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.SwallowWhole.Name))
        {
            return false;
        }
        if(source == target)
        {
            return false;
        }
        if(GetController(source) == GetController(target))
        {
            return false;
        }
        if(source.GetCurrentBiome() != target.GetCurrentBiome())
        {
            return false;
        }
        if(target.GetCurrentSize() > 2)
        {
            return false;
        }
        return SendCardToTarpits(target);
    }

    public bool ResolveIntimidate(CardInstance source, CardInstance target, int currentTurn)
    {
        if(source == null || target == null)
        {
            return false;
        }
        if(currentTurn < 0)
        {
            return false;
        }
        if(!IsCardInPlay(source) || !IsCardInPlay(target))
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.Intimidate.Name))
        {
            return false;
        }
        if(source == target)
        {
            return false;
        }
        if(GetController(source) == GetController(target))
        {
            return false;
        }
        if(source.GetCurrentBiome() != target.GetCurrentBiome())
        {
            return false;
        }
        if(target.GetCurrentSize() >= source.GetCurrentSize())
        {
            return false;
        }
        return target.ExtendCannotBlockUntilTurn(currentTurn + 1);
    }

    public bool ResolveGrappler(CardInstance source, CardInstance target, int currentTurn)
    {
        if(source == null || target == null)
        {
            return false;
        }
        if(currentTurn < 0)
        {
            return false;
        }
        if(!IsCardInPlay(source) || !IsCardInPlay(target))
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.Grappler.Name))
        {
            return false;
        }
        if(source == target)
        {
            return false;
        }
        if(GetController(source) == GetController(target))
        {
            return false;
        }
        if(source.GetCurrentBiome() != target.GetCurrentBiome())
        {
            return false;
        }
        if(source.GetCurrentSize() - target.GetCurrentSize() < 2)
        {
            return false;
        }
        if(!target.IsTapped() && !target.TapCard())
        {
            return false;
        }
        return target.ExtendCannotActUntilTurn(currentTurn);
    }

    public bool AttachAdaptation(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        if(owner == null || host == null || adaptation == null)
        {
            return false;
        }
        if (!IsCardInPlay(host))
        {
            return false;
        }
        if(GetController(host) != owner)
        {
            return false;
        }
        if(adaptation.GetCardType() != CardType.Adaptation)
        {
            return false;
        }
        if (!owner.Hand.Contains(adaptation))
        {
            return false;
        }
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
            return false;
        }
        _cardControllers[adaptation.GetInstanceID()] = owner;
        return true;
    }

    public bool DestroyAttachedAdaptations(CardInstance host)
    {
        if(host == null || !IsCardInPlay(host))
        {
            return false;
        }
        // Validate ownership before changing any attachment state.
        List<CardInstance> adaptations = host.GetAttachedCards().Where(card => card.GetCardType() == CardType.Adaptation).ToList();
        foreach(CardInstance adaptation in adaptations)
        {
            if(GetController(adaptation) == null)
            {
                return false;
            }
        }
        foreach(CardInstance adaptation in adaptations)
        {
            PlayerState? owner = GetController(adaptation);
            if(owner == null)
            {
                return false;
            }
            CardInstance? detached = host.DetachSpecificCard(adaptation.GetInstanceID());
            if(detached == null)
            {
                return false;
            }
            if (!detached.SendToTarpits())
            {
                return false;
            }
            if (!owner.AddCardToTarpits(detached))
            {
                return false;
            }
            _cardControllers.Remove(detached.GetInstanceID());
        }
        return true;
    }

    public bool AddPhenomenonToBoard(PlayerState player, CardInstance phenomenon)
    {
        if(player == null || phenomenon == null)
        {
            return false;
        }
        if(phenomenon.GetCardType() != CardType.Phenomenon)
        {
            return false;
        }
        if (phenomenon.IsGone())
        {
            return false;
        }
        if(CurrentPhenomenon != _nullPhenomenon)
        {
            if (!DestoryCurrentPhenomenon())
            {
                return false;
            }
        }
        if (!phenomenon.EffectEnterPlay())
        {
            return false;
        }
        CurrentPhenomenon = phenomenon;
        _phenomenonController = player;
        _cardControllers[phenomenon.GetInstanceID()] = player;
        return true;
    }

    public bool CanTargetCard(CardInstance source, CardInstance target)
    {
        if (source == null || target == null)
        {
            return false;
        }
        if (!IsCardInPlay(source) || !IsCardInPlay(target))
        {
            return false;
        }
        if(source.GetCardType() != CardType.Dino || target.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if(source == target)
        {
            return false;
        }
        if(GetController(source) == null || GetController(source) == GetController(target))
        {
            return false;
        }
        if(source.GetCurrentBiome() != target.GetCurrentBiome())
        {
            return false;
        }
        if (!target.IsCamoActive())
        {
            return true;
        }
        return source.HasKeyword(Keywords.KeenEyes.Name);
    }

    private bool CanBeSymbiosisHost(CardInstance symbiote, CardInstance candidate)
    {
        if(symbiote == null || candidate == null)
        {
            return false;
        }
        if(!IsCardInPlay(symbiote) || !IsCardInPlay(candidate))
        {
            return false;
        }
        if(symbiote == candidate)
        {
            return false;
        }
        if(symbiote.GetCardType() != CardType.Dino || candidate.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if(GetController(symbiote) != GetController(candidate))
        {
            return false;
        }
        if(symbiote.GetCurrentBiome() != candidate.GetCurrentBiome())
        {
            return false;
        }
        return candidate.GetCurrentSize() >= 3;
    }

    public bool ResolveSymbiosisEntry(PlayerState player, CardInstance symbiote, CardInstance host)
    {
        if(player == null || symbiote == null || host == null)
        {
            return false;
        }
        if (!symbiote.HasKeyword(Keywords.Symbiosis.Name))
        {
            return false;
        }
        if(GetController(symbiote) != player)
        {
            return false;
        }
        if(!CanBeSymbiosisHost(symbiote, host))
        {
            return false;
        }
        if (_symbiosisHosts.ContainsKey(symbiote))
        {
            return false;
        }
        _symbiosisHosts[symbiote] = host;
        return host.ModifyCurrentHealth(3, false);
    }

    public bool CanChooseSymbiosisHost(PlayerState player, CardInstance symbiote, CardInstance host, BiomeType entryBiome)
    {
        if(player == null || symbiote == null || host == null)
        {
            return false;
        }
        if(!symbiote.HasKeyword(Keywords.Symbiosis.Name) || symbiote.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if(!IsCardInPlay(host) || host.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if(GetController(host) != player)
        {
            return false;
        }
        if(host.GetCurrentBiome() != entryBiome)
        {
            return false;
        }
        return host.GetCurrentSize() >= 3;
    }

    public bool ResolveSymbiosisUpkeep(PlayerState player)
    {
        if(player == null)
        {
            return false;
        }
        bool healedAnyHost = false;
        foreach(KeyValuePair<CardInstance, CardInstance> relationship in _symbiosisHosts.ToList())
        {
            CardInstance symbiote = relationship.Key;
            CardInstance host = relationship.Value;
            if(GetController(symbiote) != player)
            {
                continue;
            }
            if(symbiote.GetCurrentBiome() != host.GetCurrentBiome())
            {
                continue;
            }
            host.ModifyCurrentHealth(3, false);
            healedAnyHost = true;
        }
        return healedAnyHost;
    }

    private CardInstance? FindReplacementSymbiosisHost(CardInstance symbiote, CardInstance leavingHost)
    {
        PlayerState? controller = GetController(symbiote);
        if(controller == null)
        {
            return null;
        }
        // Find the first same-controller dinosaur in the Symbiosis dinosaur's biome that is in play, is not the Symbiosis dinosaur or departing host, and is Size 3 or greater.
        foreach(CardInstance candidiate in CardsInPlay)
        {
            if(candidiate == symbiote || candidiate == leavingHost)
            {
                continue;
            }
            if (!candidiate.IsInPlay())
            {
                continue;
            }
            if(candidiate.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if(GetController(candidiate) != controller)
            {
                continue;
            }
            if(candidiate.GetCurrentBiome() != symbiote.GetCurrentBiome())
            {
                continue;
            }
            if(candidiate.GetCurrentSize() < 3)
            {
                continue;
            }
            return candidiate;
        }
        return null;
    }

    private void ResolveSymbiosisHostLeaving(CardInstance leavingCard)
    {
        if(leavingCard == null)
        {
            return;
        }
        _symbiosisHosts.Remove(leavingCard);
        List<CardInstance> affectedSymbiotes = _symbiosisHosts.Where(relationship => relationship.Value == leavingCard).Select(relationship => relationship.Key).ToList();
        foreach(CardInstance symbiote in affectedSymbiotes)
        {
            CardInstance? replacement = FindReplacementSymbiosisHost(symbiote, leavingCard);
            if(replacement == null)
            {
                _symbiosisHosts.Remove(symbiote);
            }
            else
            {
                _symbiosisHosts[symbiote] = replacement;
            }
        }
    }

    public CardInstance? GetSymbiosisHost(CardInstance symbiote)
    {
        if(symbiote == null)
        {
            return null;
        }
        _symbiosisHosts.TryGetValue(symbiote, out CardInstance? host);
        return host;
    }

}