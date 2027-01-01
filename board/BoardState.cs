public class BoardState
{
    private readonly List<CardInstance> _cardsInPlay = new List<CardInstance>();

    public IReadOnlyList<CardInstance> CardsInPlay => _cardsInPlay;
    private readonly Dictionary<long, PlayerState> _cardControllers = new Dictionary<long, PlayerState>();
    private readonly List<(CardInstance Adaptation, PlayerState Owner)> _scheduledShedSkinReturns = new();
    private readonly List<PendingEffect> _pendingArchimylacrisEffects = new();
    public CardInstance CurrentPhenomenon => _phenomenonResolver.CurrentPhenomenon;
    private readonly BoardStatCalculator _statCalculator;
    private readonly BoardAbilityResolver _abilityResolver;
    private readonly AttachmentResolver _attachmentResolver;
    private readonly BoardLifecycleResolver _lifecycleResolver;
    private readonly DeathResolver _deathResolver;
    private readonly SymbiosisResolver _symbiosisResolver;
    private readonly DinosaurLinkResolver _dinosaurLinkResolver;
    private readonly DinosaurMigrationRules _dinosaurMigrationRules;
    private readonly PhenomenonResolver _phenomenonResolver;
    internal event Action<IReadOnlyList<CardInstance>>? DimetrodonReassignmentRequested;
    public BoardState()
    {
        _statCalculator = new BoardStatCalculator(this);
        _abilityResolver = new BoardAbilityResolver(this);
        _attachmentResolver = new AttachmentResolver(this);
        _lifecycleResolver = new BoardLifecycleResolver(this);
        _deathResolver = new DeathResolver(this);
        _symbiosisResolver = new SymbiosisResolver(this);
        _dinosaurLinkResolver = new DinosaurLinkResolver(this);
        _dinosaurMigrationRules = new DinosaurMigrationRules(this);
        _phenomenonResolver = new PhenomenonResolver(this);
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
    internal void SetController(CardInstance card, PlayerState controller)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(controller);
        _cardControllers[card.GetInstanceID()] = controller;
    }
    internal void RemoveController(CardInstance card)
    {
        ArgumentNullException.ThrowIfNull(card);
        _cardControllers.Remove(card.GetInstanceID());
    }
    public bool IsCurrentPhenomenon(CardInstance? card)
    {
        return _phenomenonResolver.IsCurrentPhenomenon(card);
    }
    internal bool HasCurrentPhenomenonAbility(string abilityKey)
    {
        return _phenomenonResolver.HasCurrentPhenomenonAbility(abilityKey);
    }
    public bool CanPlayCardUnderCurrentPhenomenon(CardInstance card)
    {
        if (card == null)
        {
            return false;
        }

        return !HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey) || !card.HasTrait(Traits.Swarm);
    }
    internal bool ApplyCurrentPhenomenonToDinosaur(CardInstance dinosaur)
    {
        return _phenomenonResolver.ApplyCurrentPhenomenonToDinosaur(dinosaur);
    }
    internal bool RemoveCurrentPhenomenonFromDinosaur(CardInstance dinosaur)
    {
        return _phenomenonResolver.RemoveCurrentPhenomenonFromDinosaur(dinosaur);
    }
    internal bool AddCardToPlay(CardInstance card)
    {
        if(card == null)
        {
            return false;
        }
        if (_cardsInPlay.Contains(card))
        {
            return false;
        }
        _cardsInPlay.Add(card);
        return true;
    }
    internal bool RemoveCardFromPlay(CardInstance card)
    {
        if (card == null)
        {
            return false;
        }
        return _cardsInPlay.Remove(card);
    }
    public bool DestroyCurrentPhenomenon()
    {
        return _phenomenonResolver.DestroyCurrentPhenomenon();
    }
    public bool ResolveDevastate(CardInstance source, CardInstance target)
    {
        return _abilityResolver.ResolveDevastate(source, target);
    }
    public IReadOnlyList<CardInstance> GetCardsInPlay()
    {
        return _cardsInPlay.ToList().AsReadOnly();
    }
    public bool AddCardToBoard(PlayerState player, CardInstance card, BiomeType biome, int currentTurn)
    {
        return _lifecycleResolver.AddCardToBoard(player, card, biome, currentTurn);
    }
    public bool MigrateCard(CardInstance card, BiomeType destination)
    {
        return _lifecycleResolver.MigrateCard(card, destination);
    }
    internal bool CanMigrateIntoBiome(CardInstance card, BiomeType destinationBiome)
    {
        return _dinosaurMigrationRules.CanMigrateIntoBiome(card, destinationBiome);
    }
    public bool MoveBeachedAquaticToWetlands(CardInstance card)
    {
        return _lifecycleResolver.MoveBeachedAquaticToWetlands(card);
    }
    public bool CanMigrateCardByEffect(CardInstance card, BiomeType destination)
    {
        return _lifecycleResolver.CanMigrateCardByEffect(card, destination);
    }
    public bool MigrateCardByEffect(CardInstance card, BiomeType destination)
    {
        return _lifecycleResolver.MigrateCardByEffect(card, destination);
    }
    public bool CanMoveWetlandsDinosaurToLandByEffect(CardInstance card, BiomeType destination)
    {
        return _lifecycleResolver.CanMoveWetlandsDinosaurToLandByEffect(card, destination);
    }
    public bool MoveWetlandsDinosaurToLandByEffect(CardInstance card, BiomeType destination)
    {
        return _lifecycleResolver.MoveWetlandsDinosaurToLandByEffect(card, destination);
    }
    public List<CardInstance> GetCardsInBiome(BiomeType biome)
    {
        return CardsInPlay.Where(card => card.GetCurrentBiome() == biome).ToList(); // Find every card currently in play whose biome matches the requested biome. Convert the matching results into a new List<CardInstance>.
    }
    public bool RemoveCardFromBoard(CardInstance card)
    {
        return _lifecycleResolver.RemoveCardFromBoard(card);
    }
    public bool MoveTokenOutOfPlayByEffect(CardInstance token)
    {
        if (token == null || !token.IsToken() || !IsCardInPlay(token))
        {
            return false;
        }

        return RemoveCardFromBoard(token);
    }
    public bool SendCardToTarpits(CardInstance card)
    {
        return _lifecycleResolver.SendCardToTarpits(card);
    }
    public bool ResolveUpkeep(PlayerState player)
    {
        return _lifecycleResolver.ResolveUpkeep(player);
    }
    public bool ExpireTemporaryStatModifiers(int currentTurn)
    {
        if(currentTurn < 0)
        {
            return false;
        }
        foreach(CardInstance card in CardsInPlay)
        {
            if (!card.ExpireTemporaryStatModifiers(currentTurn))
            {
                return false;
            }
        }
        return true;
    }
    public bool ExpireStartOfTurnTemporaryStatModifiers(int currentTurn)
    {
        if (currentTurn < 0)
        {
            return false;
        }
        foreach (CardInstance card in CardsInPlay)
        {
            if (!card.ExpireStartOfTurnTemporaryStatModifiers(currentTurn))
            {
                return false;
            }
        }
        return true;
    }
    public bool ExpireStartOfTurnTemporaryKeywordModifiers(int currentTurn)
    {
        if (currentTurn < 0)
        {
            return false;
        }
        foreach (CardInstance card in CardsInPlay)
        {
            if (!card.ExpireStartOfTurnTemporaryKeywordModifiers(currentTurn))
            {
                return false;
            }
        }
        return true;
    }
    public bool ExpireCombatPhaseTemporaryStatModifiers()
    {
        foreach (CardInstance card in CardsInPlay)
        {
            if (!card.ExpireCombatPhaseTemporaryStatModifiers())
            {
                return false;
            }
        }
        return true;
    }
    public bool ExpireTemporaryKeywordModifiers(int currentTurn)
    {
        if (currentTurn < 0)
        {
            return false;
        }
        foreach (CardInstance card in CardsInPlay)
        {
            if (!card.ExpireTemporaryKeywordModifiers(currentTurn))
            {
                return false;
            }
        }
        return true;
    }
    public bool ExpireCombatPhaseTemporaryKeywordModifiers()
    {
        foreach (CardInstance card in CardsInPlay)
        {
            if (!card.ExpireCombatPhaseTemporaryKeywordModifiers())
            {
                return false;
            }
        }
        return true;
    }
    public bool ClearGrappleState()
    {
        foreach (CardInstance card in _cardsInPlay)
        {
            if (!card.ClearGrappleState())
            {
                return false;
            }
        }
        return true;
    }
    public bool ResolveUntap(PlayerState player)
    {
        return _lifecycleResolver.ResolveUntap(player);
    }
    public List<CardInstance> GetCardsControlledBy(PlayerState player)
    {
        return CardsInPlay.Where(card => GetController(card) == player).ToList();
    }
    public bool CollectCardsSentToTarpits()
    {
        return _lifecycleResolver.CollectCardsSentToTarpits();
    }
    public bool ResolveFeeder(PlayerState player)
    {
        return _lifecycleResolver.ResolveFeeder(player);
    }
    internal bool CanMigrateWithRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        return _lifecycleResolver.CanMigrateWithRunner(player, card, destination);
    }
    internal bool MigrateWithRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        return _lifecycleResolver.MigrateWithRunner(player, card, destination);
    }
    public bool ResolveLethalCard(CardInstance card, CardInstance? combatSource = null)
    {
        return _deathResolver.ResolveLethalCard(card, combatSource);
    }
    internal void ScheduleShedSkinReturn(CardInstance adaptation, PlayerState owner)
    {
        _scheduledShedSkinReturns.Add((adaptation, owner));
    }
    internal IReadOnlyList<(CardInstance Adaptation, PlayerState Owner)> GetScheduledShedSkinReturns()
    {
        return _scheduledShedSkinReturns.ToList().AsReadOnly();
    }
    internal void ClearScheduledShedSkinReturns()
    {
        _scheduledShedSkinReturns.Clear();
    }
    internal void QueueArchimylacrisEffects(IReadOnlyList<PendingEffect> effects)
    {
        _pendingArchimylacrisEffects.AddRange(effects);
    }
    internal IReadOnlyList<PendingEffect> TakeArchimylacrisEffects()
    {
        PendingEffect[] effects = _pendingArchimylacrisEffects.ToArray();
        _pendingArchimylacrisEffects.Clear();
        return effects;
    }
    public BiomeTemperature GetBiomeTemperature(BiomeType biome)
    {
        return _statCalculator.GetBiomeTemperature(biome);
    }
    public int GetEffectiveAttack(CardInstance card)
    {
        return _statCalculator.GetEffectiveAttack(card);
    }
    public int GetEffectiveDefense(CardInstance card)
    {
        return _statCalculator.GetEffectiveDefense(card);
    }
    public BiomeEnvironment GetBiomeEnvironment(BiomeType biome)
    {
        BiomeEnvironment baseEnvironment = _statCalculator.GetBiomeEnvironment(biome);
        if (!HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.WaterspoutAbilityKey))
        {
            return baseEnvironment;
        }
        return new BiomeEnvironment(baseEnvironment.Temperature, true, baseEnvironment.AppliesAquaticCombatRestrictions, baseEnvironment.AllowsFlyingEntry);
    }
    public int GetBoneCollectorBonus(CardInstance card)
    {
        return _statCalculator.GetBoneCollectorBonus(card);
    }
    internal bool ResolveDecompose(CardInstance card, PlayerState? controller)
    {
        return _deathResolver.ResolveDecompose(card, controller);
    }
    public bool IsCardInPlay(CardInstance? card)
    {
        return card != null && CardsInPlay.Contains(card) && card.IsInPlay();
    }
    public bool IsBeached(CardInstance? card)
    {
        if (!IsCardInPlay(card))
        {
            return false;
        }
        if (!card.HasTrait(Traits.Aquatic))
        {
            return false;
        }
        if (card.HasKeyword(Keywords.Amphibious.Name))
        {
            return false;
        }
        return card.GetCurrentBiome() != BiomeType.Wetlands;
    }
    public int GetHerdBonus(CardInstance card)
    {
        return _statCalculator.GetHerdBonus(card);
    }
    public int GetPackAnimalBonus(CardInstance card)
    {
        return _statCalculator.GetPackAnimalBonus(card);
    }
    public bool ResolveNesting(PlayerState player, CardInstanceIDGenerator idGenerator, int currentTurn)
    {
        return _abilityResolver.ResolveNesting(player, idGenerator, currentTurn);
    }
    public bool CannotBeSwallowedWhole(CardInstance target)
    {
        return _abilityResolver.CannotBeSwallowedWhole(target);
    }
    public bool ResolveSwallowWhole(CardInstance source, CardInstance target)
    {
        return _abilityResolver.ResolveSwallowWhole(source, target);
    }
    public bool ResolveIntimidate(CardInstance source, CardInstance target, int currentTurn)
    {
        return _abilityResolver.ResolveIntimidate(source, target, currentTurn);
    }
    public bool CannotBeGrappled(CardInstance target)
    {
        return _abilityResolver.CannotBeGrappled(target);
    }
    public bool CanGrapple(CardInstance source, CardInstance target)
    {
        return _abilityResolver.CanGrapple(source, target);
    }
    public bool ResolveGrappler(CardInstance source, CardInstance target, int currentTurn)
    {
        return _abilityResolver.ResolveGrappler(source, target, currentTurn);
    }
    public bool AttachAdaptation(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        return _attachmentResolver.AttachAdaptation(owner, host, adaptation);
    }
    public bool CanAttachAdaptation(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        return _attachmentResolver.CanAttachAdaptation(owner, host, adaptation);
    }
    public bool AttachAdaptationFromStack(PlayerState owner, CardInstance host, CardInstance adaptation)
    {
        return _attachmentResolver.AttachAdaptationFromStack(owner, host, adaptation);
    }
    public bool CanDestroyAttachedAdaptations(CardInstance host)
    {
        return _attachmentResolver.CanDestroyAttachedAdaptations(host);
    }
    public bool DestroyAttachedAdaptations(CardInstance host, bool hostDied = false)
    {
        return _attachmentResolver.DestroyAttachedAdaptations(host, hostDied);
    }
    public bool SacrificeAttachedAdaptation(CardInstance host, CardInstance adaptation)
    {
        return _attachmentResolver.SacrificeAttachedAdaptation(host, adaptation);
    }
    public bool CompleteArchimylacrisReturn(CardInstance adaptation, PlayerState owner, bool returnToHand)
    {
        return _attachmentResolver.CompleteArchimylacrisReturn(adaptation, owner, returnToHand);
    }
    public bool TransferPseudopulex(CardInstance originalHost, CardInstance blocker, CardInstance adaptation)
    {
        return _attachmentResolver.TransferPseudopulex(originalHost, blocker, adaptation);
    }
    public bool AddPhenomenonToBoard(PlayerState player, CardInstance phenomenon)
    {
        return _phenomenonResolver.AddPhenomenonToBoard(player, phenomenon);
    }
    internal bool AreOpposingCardsInSameBiome(CardInstance source, CardInstance target)
    {
        if (!IsCardInPlay(source) || !IsCardInPlay(target))
        {
            return false;
        }
        if (source == target)
        {
            return false;
        }
        PlayerState? sourceController = GetController(source);
        PlayerState? targetController = GetController(target);
        if (sourceController == null || targetController == null)
        {
            return false;
        }
        if (sourceController == targetController)
        {
            return false;
        }
        return source.GetCurrentBiome() == target.GetCurrentBiome();
    }
    public bool CanTargetCard(CardInstance source, CardInstance target)
    {
        return _abilityResolver.CanTargetCard(source, target);
    }
    public bool ResolveSymbiosisEntry(PlayerState player, CardInstance symbiote, CardInstance host)
    {
        return _symbiosisResolver.ResolveSymbiosisEntry(player, symbiote, host);
    }
    public bool CanChooseSymbiosisHost(PlayerState player, CardInstance symbiote, CardInstance host, BiomeType entryBiome)
    {
        return _symbiosisResolver.CanChooseSymbiosisHost(player, symbiote, host, entryBiome);
    }
    public bool ResolveSymbiosisUpkeep(PlayerState player)
    {
        return _symbiosisResolver.ResolveSymbiosisUpkeep(player);
    }
    internal void ResolveSymbiosisHostLeaving(CardInstance leavingCard)
    {
        _symbiosisResolver.ResolveSymbiosisHostLeaving(leavingCard);
    }
    public CardInstance? GetSymbiosisHost(CardInstance symbiote)
    {
        return _symbiosisResolver.GetSymbiosisHost(symbiote);
    }
    internal bool CanChooseDimetrodonTarget(CardInstance dimetrodon, CardInstance target, BiomeType entryBiome)
    {
        return _dinosaurLinkResolver.CanChooseDimetrodonTarget(dimetrodon, target, entryBiome);
    }
    internal bool AssignDimetrodon(CardInstance dimetrodon, CardInstance target)
    {
        return _dinosaurLinkResolver.AssignDimetrodon(dimetrodon, target);
    }
    internal IReadOnlyList<CardInstance> InvalidateDimetrodonLinksForMigration(CardInstance migratedCard)
    {
        return _dinosaurLinkResolver.InvalidateLinksForMigration(migratedCard);
    }
    internal IReadOnlyList<CardInstance> InvalidateDimetrodonLinksForLeavingPlay(CardInstance leavingCard)
    {
        return _dinosaurLinkResolver.InvalidateLinksForLeavingPlay(leavingCard);
    }
    internal IReadOnlyList<CardInstance> GetValidDimetrodonTargets(CardInstance dimetrodon)
    {
        return _dinosaurLinkResolver.GetValidDimetrodonTargets(dimetrodon);
    }
    internal void RequestDimetrodonReassignment(IReadOnlyList<CardInstance> dimetrodons)
    {
        if (dimetrodons == null || dimetrodons.Count == 0)
        {
            return;
        }
        DimetrodonReassignmentRequested?.Invoke(dimetrodons);
    }
    public bool CanUsePhenomenonBiomassBonus(PlayerState player)
    {
        return _phenomenonResolver.CanUsePhenomenonBiomassBonus(player);
    }
}
