public class GameInstance
{
    private GameStatus _status;
    private PlayerState? _activePlayer; // make this nullable
    private Random _random = new Random();
    private int _turnCount;
    private GamePhases _currentPhase;
    private PlayerState _player1;
    private PlayerState _player2;
    private readonly BoardState _board;
    private PlayerState? _winningPlayer;
    private CombatState _combatState;
    private CombatResolver _combatResolver;
    private CardInstanceIDGenerator _idGenerator;
    private ResponseWindow _responseWindow;
    private readonly CardActionResolver _cardActionResolver;
    private readonly ActivatedAbilityResolver _activatedAbilityResolver;
    private readonly CombatCoordinator _combatCoordinator;
    private readonly CardEffectResolver _cardEffectResolver;
    private readonly TriggeredAbilityResolver _triggeredAbilityResolver;
    private readonly DinosaurMigrationAbilityResolver _dinosaurMigrationAbilityResolver;
    private bool _isResolvingPendingEffect;
    private bool _combatStartPending;
    private bool _upkeepWaitingForArchimylacris;
    private bool _escapeReflexQueuedAtCombatEnd;
    private readonly CardAbilityEffectFactory _cardAbilityEffectFactory;
    private int _toxicSporesEffectsPending;
    private readonly object _stateLock = new object();
    private readonly List<PublicCardReveal> _publicCardReveals = new();
    private readonly HashSet<BiomeType> _attackBiomesThisTurn = new();
    private readonly HashSet<PlayerState> _openingPlayersPending = new HashSet<PlayerState>();
    private readonly HashSet<PlayerState> _playersAwaitingBottomCard = new HashSet<PlayerState>();
    public enum GamePhases
    {
        Untap, Upkeep, Draw, Main, Combat, End, Cleanup
    }

    public enum GameStatus
    {
        setup, mulligan, active, won, draw, lost
    }

    public enum CombatStep
    {
        None, DeclareAttackers, DeclareBlockers, Damage
    }

    public GameInstance(PlayerState p1, PlayerState p2, CardInstanceIDGenerator idGenerator)
    {
        ArgumentNullException.ThrowIfNull(p1);
        ArgumentNullException.ThrowIfNull(p2);
        ArgumentNullException.ThrowIfNull(idGenerator);
        this._player1 = p1;
        this._player2 = p2;
        _turnCount = 0;
        _board = new BoardState();
        _dinosaurMigrationAbilityResolver = new DinosaurMigrationAbilityResolver(this);
        _board.DimetrodonReassignmentRequested += _dinosaurMigrationAbilityResolver.QueueDimetrodonReassignmentChoices;
        _combatResolver = new CombatResolver(_board);
        _currentPhase = GamePhases.Untap;
        _status = GameStatus.setup;
        _combatState = new CombatState();
        _idGenerator = idGenerator;
        _responseWindow = new ResponseWindow();
        _cardActionResolver = new CardActionResolver(this);
        _activatedAbilityResolver = new ActivatedAbilityResolver(this);
        _combatCoordinator = new CombatCoordinator(this);
        _cardEffectResolver = new CardEffectResolver(this);
        _triggeredAbilityResolver = new TriggeredAbilityResolver(this);
        _cardAbilityEffectFactory = BuiltInInstantEffectRegistry.Create();
    }
    public bool HasPendingEffects()
    {
        return _responseWindow.HasPendingEffects();
    }
    public IReadOnlyList<PendingEffectView> GetPendingEffectViews()
    {
        lock (_stateLock)
        {
            if (!_responseWindow.IsOpen)
            {
                return Array.Empty<PendingEffectView>();
            }
            IReadOnlyList<PendingEffect> pendingEffects = _responseWindow.GetPendingEffectsTopFirst();
            List<PendingEffectView> views = new List<PendingEffectView>(pendingEffects.Count);
            for (int index = 0; index < pendingEffects.Count; index++)
            {
                PendingEffect effect = pendingEffects[index];
                string controllerName = "Unknown player";
                if (effect.Controller == _player1)
                {
                    controllerName = "Player 1";
                }
                else if (effect.Controller == _player2)
                {
                    controllerName = "Player 2";
                }
                CardInstance? source = effect.Source;
                CardInstance? target = (effect as ITargetedPendingEffect)?.Target;
                views.Add(new PendingEffectView(index + 1, controllerName, source?.GetInstanceID(), source?.GetCardName() ?? "No source card", source?.GetRulesText() ?? string.Empty, target?.GetInstanceID(), target?.GetCardName(), effect.GetDisplaySummary()));
            }
            return views.AsReadOnly();
        }
    }
    public IReadOnlyList<PublicCardReveal> GetPublicCardReveals()
    {
        lock (_stateLock)
        {
            return _publicCardReveals.ToList().AsReadOnly();
        }
    }
    internal void RecordPublicCardReveal(PlayerState player, CardInstance card)
    {
        lock (_stateLock)
        {
            int playerNumber = player == _player1 ? 1 : 2;
            _publicCardReveals.Add(new PublicCardReveal(_turnCount, playerNumber, card.GetInstanceID(), card.GetCardName()));
        }
    }
    internal bool IsTopPendingEffectTargeting(CardInstance? target)
    {
        if (target == null)
        {
            return false;
        }
        PendingEffect? pendingEffect = _responseWindow.PeekEffect();
        if (pendingEffect is not ITargetedPendingEffect targetedEffect)
        {
            return false;
        }
        return targetedEffect.HasDeclaredTarget && targetedEffect.Target == target;
    }

    public GamePhases GetCurrentPhase => _currentPhase;
    public GameStatus GetCurrentGameStatus => _status;
    public int GetTurnCount => _turnCount;
    public PlayerState? GetPlayerState => _activePlayer;
    internal BoardState Board => _board;
    internal CombatState CombatState => _combatState;
    internal CombatResolver CombatResolver => _combatResolver;
    internal CardEffectResolver CardEffects => _cardEffectResolver;
    internal TriggeredAbilityResolver TriggeredAbilities => _triggeredAbilityResolver;
    internal CardAbilityEffectFactory CardAbilityEffects => _cardAbilityEffectFactory;

    internal CardInstance? SummonDinosaurToken(PlayerState controller, BiomeType biome, Func<long, CardInstance> createToken)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active ||
                (controller != _player1 && controller != _player2) ||
                createToken == null ||
                !Biome.IsPlayableBiome(biome) ||
                _turnCount < 1)
            {
                return null;
            }

            long instanceID = _idGenerator.GetNextID();
            CardInstance token = createToken(instanceID);

            if (token == null ||
                !token.IsToken() ||
                token.GetCardType() != CardType.Dino ||
                token.GetInstanceID() != instanceID)
            {
                return null;
            }

            if (!_board.AddCardToBoard(controller, token, biome, _turnCount))
            {
                return null;
            }

            _cardActionResolver.ResolveCardEntryEffects(controller, token, null);
            return token;
        }
    }
    internal bool HasFreePelagornisMigration(CardInstance card, BiomeType destination)
    {
        return _dinosaurMigrationAbilityResolver.HasFreeWetlandsMigration(card, destination);
    }
    internal bool MigrateForMatriarch(PlayerState player, CardInstance card, BiomeType destination)
    {
        return _isResolvingPendingEffect && _cardActionResolver.MigrateForMatriarch(player, card, destination);
    }
    internal void ResolveSuccessfulDinosaurMigration(CardInstance card, BiomeType previousBiome, BiomeType destinationBiome, bool wasNormalMigration = false)
    {
        _dinosaurMigrationAbilityResolver.ResolveSuccessfulMigration(card, previousBiome, destinationBiome, _turnCount);
        _triggeredAbilityResolver.QueueHaidomyrmexMigrationTriggers(card, destinationBiome);
        List<PendingEffect> mazothairosEffects = _triggeredAbilityResolver.CreateMazothairosActionEffects(card);
        if (mazothairosEffects.Count > 0)
        {
            AddTriggeredEffects(mazothairosEffects, queueBehindPendingChoice: true);
        }
        PlayerState? controller = _board.GetController(card);
        if (controller != null)
        {
            _triggeredAbilityResolver.QueuePurussaurusEntryTriggers(card, controller, destinationBiome);
        }
        if (wasNormalMigration)
        {
            QueueFollowTheMatriarchEffects(card, previousBiome, destinationBiome);
        }
    }
    private void QueueFollowTheMatriarchEffects(CardInstance host, BiomeType previousBiome, BiomeType destinationBiome)
    {
        PlayerState? controller = _board.GetController(host);
        if (controller == null || !_board.IsCardInPlay(host))
        {
            return;
        }

        List<PendingEffect> effects = new();
        foreach (CardInstance adaptation in host.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation ||
                adaptation.GetCurrentZoneName() != CardZones.Attached ||
                !adaptation.GetCurrentAbilityKeys().Contains("follow-the-matriarch-effect", StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            effects.Add(new FollowTheMatriarchMigrationEffect(adaptation, host, controller, previousBiome, destinationBiome));
        }

        AddTriggeredEffects(effects, queueBehindPendingChoice: true);
    }
    private bool DrawToHandHelper(PlayerState player, int num)
    {
        if(player == null || num < 0)
        {
            return false;
        }
        num -= player.Hand.Size();
        if (num <= 0)
        {
            return true;
        }
        return player.DrawCards(num);
    }
    public bool ControlsCard(PlayerState player, CardInstance card)
    {
        return _board.GetController(card) == player;
    }
    private bool FlipCoin(Random random) => random.Next(2) == 0;
    internal PlayerState? GetNonActivePlayer()
    {
        if(_player1 == _activePlayer)
        {
            return _player2;
        }
        if(_player2 == _activePlayer)
        {
            return _player1;
        }
        return null;
    }
    private bool StartGameInternal()
    {
        if(_status != GameStatus.setup)
        {
            return false;
        }
        if (_player1.Deck.Size() != 60 || _player2.Deck.Size() != 60)
        {
            return false;
        }
        if (FlipCoin(_random))
        {
            _activePlayer = _player1;
        }
        else
        {
            _activePlayer = _player2;
        }
        _player1.Deck.Shuffle(_random);
        _player2.Deck.Shuffle(_random);
        if (!DrawToHandHelper(_player1, 7))
        {
            return false;
        }

        if (!DrawToHandHelper(_player2, 7))
        {
            return false;
        }
        _openingPlayersPending.Clear();
        _openingPlayersPending.Add(_player1);
        _openingPlayersPending.Add(_player2);
        _playersAwaitingBottomCard.Clear();

        _status = GameStatus.mulligan;
        _turnCount = 0;
        return true;
    }
    public bool StartGame()
    {
        lock (_stateLock)
        {
            return StartGameInternal();
        }
    }
    public bool IsOpeningDecisionPending(PlayerState player)
    {
        lock (_stateLock)
        {
            return _status == GameStatus.mulligan &&
                   player != null &&
                   _openingPlayersPending.Contains(player);
        }
    }
    public bool IsOpeningBottomCardPending(PlayerState player)
    {
        lock (_stateLock)
        {
            return _status == GameStatus.mulligan &&
                   player != null &&
                   _playersAwaitingBottomCard.Contains(player);
        }
    }
    public bool KeepOpeningHand(PlayerState player)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.mulligan || player == null)
            {
                return false;
            }

            if (player != _player1 && player != _player2)
            {
                return false;
            }

            if (!_openingPlayersPending.Contains(player))
            {
                return false;
            }

            if (_playersAwaitingBottomCard.Contains(player))
            {
                return false;
            }
            _openingPlayersPending.Remove(player);
            return FinishOpeningMulliganIfReady();
        }
    }
    public bool RedrawOpeningHand(PlayerState player)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.mulligan || player == null)
            {
                return false;
            }
            if (player != _player1 && player != _player2)
            {
                return false;
            }
            if (!_openingPlayersPending.Contains(player))
            {
                return false;
            }
            if (_playersAwaitingBottomCard.Contains(player))
            {
                return false;
            }
            IReadOnlyList<CardInstance> openingHand = player.Hand.GetCards();
            if (openingHand.Count != 7)
            {
                return false;
            }
            foreach (CardInstance card in openingHand)
            {
                if (card.GetCurrentZoneName() != CardZones.Hand || card.IsHatchling())
                {
                    return false;
                }
            }
            foreach (CardInstance card in openingHand)
            {
                if (!player.Hand.Remove(card))
                {
                    return false;
                }
                if (!card.SendToDeckFromHand())
                {
                    player.Hand.Push(card);
                    return false;
                }
                if (!player.Deck.Push(card))
                {
                    card.SendToHand();
                    player.Hand.Push(card);
                    return false;
                }
            }
            if (!player.Deck.Shuffle(_random))
            {
                return false;
            }
            if (!player.DrawCards(7))
            {
                return false;
            }
            _playersAwaitingBottomCard.Add(player);
            return true;
        }
    }
    public bool PutOpeningCardOnBottom(PlayerState player, CardInstance card)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.mulligan || player == null || card == null)
            {
                return false;
            }
            if (!_openingPlayersPending.Contains(player))
            {
                return false;
            }
            if (!_playersAwaitingBottomCard.Contains(player))
            {
                return false;
            }
            if (!player.Hand.Contains(card) || card.GetCurrentZoneName() != CardZones.Hand)
            {
                return false;
            }
            if (!player.Hand.Remove(card))
            {
                return false;
            }
            if (!card.SendToDeckFromHand())
            {
                player.Hand.Push(card);
                return false;
            }
            if (!player.Deck.PushToBottom(card))
            {
                card.SendToHand();
                player.Hand.Push(card);
                return false;
            }
            _playersAwaitingBottomCard.Remove(player);
            _openingPlayersPending.Remove(player);
            return FinishOpeningMulliganIfReady();
        }
    }
    private bool FinishOpeningMulliganIfReady()
    {
        if (_openingPlayersPending.Count > 0)
        {
            return true;
        }
        if (_playersAwaitingBottomCard.Count > 0)
        {
            return false;
        }
        _status = GameStatus.active;
        _turnCount = 1;
        _currentPhase = GamePhases.Untap;
        return true;
    }
    private bool DrawCard()
    {
        if (_status != GameStatus.active || _activePlayer == null)
        {
            return false;
        }
        if (_currentPhase != GamePhases.Draw)
        {
            return false;
        }
        int cardsToDraw = 2;
        if (_turnCount == 1)
        {
            cardsToDraw = 1;
        }
        for (int draw = 0; draw < cardsToDraw; draw++)
        {
            if (!_activePlayer.DrawCard())
            {
                PlayerState? winner = GetNonActivePlayer();
                if (winner == null)
                {
                    return false;
                }
                SetWinner(winner);
                return false;
            }
        }

        return true;
    }
    internal bool ResolveEffectDraw(PlayerState player)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active)
            {
                return false;
            }
            PlayerState? opponent = GetOpponent(player);
            if (opponent == null)
            {
                return false;
            }
            if (player.DrawCard())
            {
                return true;
            }
            // drawing from empty hand is loss
            SetWinner(opponent);
            return true;
        }
    }
    private bool QueueBeachedUpkeepEffects(PlayerState player)
    {
        List<CardInstance> beachedDinosaurs = new List<CardInstance>();
        foreach (CardInstance dinosaur in _board.GetCardsControlledBy(player))
        {
            if (_board.IsBeached(dinosaur))
            {
                beachedDinosaurs.Add(dinosaur);
            }
        }
        if (beachedDinosaurs.Count == 0)
        {
            return true;
        }
        if (beachedDinosaurs.Count == 1)
        {
            BeachedUpkeepEffect effect = new BeachedUpkeepEffect(beachedDinosaurs[0], player);
            return AddPendingEffect(effect, player);
        }
        BeachedUpkeepOrderEffect orderEffect = new BeachedUpkeepOrderEffect(beachedDinosaurs, player);
        return AddPendingEffect(orderEffect, player);
    }
    private bool QueueAdaptationUpkeepEffects(PlayerState player)
    {
        foreach (CardInstance host in _board.GetCardsControlledBy(player))
        {
            if (host.GetCardType() != CardType.Dino || !host.IsInPlay())
            {
                continue;
            }
            foreach (CardInstance adaptation in host.GetAttachedCards())
            {
                if (adaptation.GetCardType() != CardType.Adaptation)
                {
                    continue;
                }
                PlayerState? adaptationOwner = _board.GetController(adaptation);
                if (adaptationOwner == null)
                {
                    return false;
                }
                HashSet<string> handledAbilityKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string abilityKey in adaptation.GetCurrentAbilityKeys())
                {
                    if (!handledAbilityKeys.Add(abilityKey))
                    {
                        continue;
                    }
                    if (!BuiltInAdaptationEffectRegistry.TryCreateUpkeepEffect(abilityKey, adaptation, host, adaptationOwner, out PendingEffect? effect))
                    {
                        continue;
                    }
                    if (effect == null)
                    {
                        return false;
                    }
                    if (!AddPendingEffect(effect, adaptationOwner))
                    {
                        return false;
                    }
                }
            }
        }
        return true;
    }
    private bool QueueRiverbankErosionUpkeepEffects(PlayerState upkeepPlayer)
    {
        if (upkeepPlayer.Deck.Size() < 2)
        {
            return true;
        }

        foreach (CardInstance host in _board.CardsInPlay)
        {
            if (host.GetCardType() != CardType.Dino || !host.IsInPlay())
            {
                continue;
            }

            foreach (CardInstance adaptation in host.GetAttachedCards())
            {
                if (adaptation.GetCardType() != CardType.Adaptation ||
                    adaptation.GetCurrentZoneName() != CardZones.Attached ||
                    !adaptation.GetCurrentAbilityKeys().Contains("riverbank-erosion-effect", StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!AddPendingEffect(new RiverbankErosionUpkeepEffect(adaptation, upkeepPlayer), upkeepPlayer))
                {
                    return false;
                }
            }
        }

        return true;
    }
    private bool QueueAdaptationMainEffects(PlayerState player)
    {
        List<PendingEffect> effects = new();

        foreach (CardInstance host in _board.GetCardsControlledBy(player))
        {
            if (host.GetCardType() != CardType.Dino || !host.IsInPlay())
            {
                continue;
            }

            foreach (CardInstance adaptation in host.GetAttachedCards())
            {
                if (adaptation.GetCardType() != CardType.Adaptation || adaptation.GetCurrentZoneName() != CardZones.Attached)
                {
                    continue;
                }

                if (adaptation.GetCurrentAbilityKeys().Contains("carrion-cache-effect", StringComparer.OrdinalIgnoreCase))
                {
                    effects.Add(new CarrionCacheMainEffect(adaptation, host, player));
                }
            }
        }

        return AddTriggeredEffects(effects);
    }
    internal void RecordDeclaredAttackBiomes(IReadOnlyList<CardInstance> attackers)
    {
        foreach (CardInstance attacker in attackers)
        {
            _attackBiomesThisTurn.Add(attacker.GetCurrentBiome());
        }
    }
    private bool QueueEndOfTurnEffects(PlayerState player)
    {
        List<PendingEffect> effects = new();

        foreach (CardInstance host in _board.GetCardsControlledBy(player))
        {
            if (host.GetCardType() != CardType.Dino || !host.IsInPlay() || !host.DidAttackThisTurn())
            {
                continue;
            }

            foreach (CardInstance adaptation in host.GetAttachedCards())
            {
                if (adaptation.GetCardType() != CardType.Adaptation ||
                    adaptation.GetCurrentZoneName() != CardZones.Attached ||
                    !adaptation.GetCurrentAbilityKeys().Contains("second-wind-effect", StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                effects.Add(new SecondWindEndTurnEffect(adaptation, host, player));
            }
        }

        if (_attackBiomesThisTurn.Count >= 3 && _board.HasCurrentPhenomenonAbility("open-range-effect"))
        {
            effects.Add(new OpenRangeEndTurnEffect(_board.CurrentPhenomenon, player));
        }

        foreach ((CardInstance adaptation, PlayerState owner) in _board.GetScheduledShedSkinReturns())
        {
            effects.Add(new ShedSkinEndTurnEffect(adaptation, owner));
        }

        if (!AddTriggeredEffects(effects))
        {
            return false;
        }

        _board.ClearScheduledShedSkinReturns();
        return true;
    }
    private bool AdvancePhaseInternal()
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if (_responseWindow.IsOpen || _responseWindow.HasPendingEffects())
        {
            return false;
        }
        switch (_currentPhase)
        {
            case GamePhases.Untap:
                if(_activePlayer == null)
                {
                    return false;
                }
                _board.ResolveUntap(_activePlayer);
                _activePlayer.UntapBiomassCards();
                _currentPhase = GamePhases.Upkeep;
                if (!QueueBeachedUpkeepEffects(_activePlayer))
                {
                    return false;
                }
                if (!QueueAdaptationUpkeepEffects(_activePlayer))
                {
                    return false;
                }
                if (!QueueRiverbankErosionUpkeepEffects(_activePlayer))
                {
                    return false;
                }
                if (!QueuePhenomenonUpkeepEffects(_activePlayer))
                {
                    return false;
                }
                if (!_triggeredAbilityResolver.QueueBorealopeltaUpkeepEffects(_activePlayer))
                {
                    return false;
                }
                break;
            case GamePhases.Upkeep:
                if (_upkeepWaitingForArchimylacris)
                {
                    _upkeepWaitingForArchimylacris = false;
                    _currentPhase = GamePhases.Draw;
                    break;
                }
                if(_activePlayer == null)
                {
                    return false;
                }
                _board.ResolveNesting(_activePlayer, _idGenerator, _turnCount);
                _board.ResolveSymbiosisUpkeep(_activePlayer);
                _board.ResolveUpkeep(_activePlayer);
                if (!_board.CollectCardsSentToTarpits() || !FlushArchimylacrisEffects())
                {
                    return false;
                }
                if (_responseWindow.IsOpen)
                {
                    _upkeepWaitingForArchimylacris = true;
                    return true;
                }
                _currentPhase = GamePhases.Draw;
                break;
            case GamePhases.Draw:
                if (!DrawCard())
                {
                    return false;
                }
                _currentPhase = GamePhases.Main;
                if(_activePlayer == null)
                {
                    return false;
                }
                _board.ResolveFeeder(_activePlayer);
                if (!QueueAdaptationMainEffects(_activePlayer))
                {
                    return false;
                }
                break;
            case GamePhases.Main:
                if (_activePlayer == null)
                {
                    return false;
                }
                PlayerState? opponent = GetOpponent(_activePlayer);
                if (opponent == null || !_responseWindow.Open(opponent))
                {
                    return false;
                }
                _combatStartPending = true;
                break;
            case GamePhases.Combat:
                if(_combatState.Step != CombatStep.None)
                {
                    return false;
                }
                if (!_escapeReflexQueuedAtCombatEnd)
                {
                    List<PendingEffect> escapeReflexEffects = new();

                    foreach ((CardInstance adaptation, CardInstance host, PlayerState controller) in AdaptationCombatEffects.FindEscapeReflexTriggers(_board, _combatState))
                    {
                        escapeReflexEffects.Add(new EscapeReflexEndCombatEffect(adaptation, host, controller));
                    }

                    if (!AddTriggeredEffects(escapeReflexEffects))
                    {
                        return false;
                    }

                    _escapeReflexQueuedAtCombatEnd = true;

                    if (escapeReflexEffects.Count > 0)
                    {
                        return true;
                    }
                }
                if (!ResolveToxicSporesAtCombatEnd())
                {
                    return false;
                }
                if (!_board.ExpireCombatPhaseTemporaryStatModifiers())
                {
                    return false;
                }
                if (!_board.ExpireCombatPhaseTemporaryKeywordModifiers())
                {
                    return false;
                }
                _combatState.EndCombat();
                _currentPhase = GamePhases.End;
                break;
            case GamePhases.End:
                if (_activePlayer == null)
                {
                    return false;
                }

                _currentPhase = GamePhases.Cleanup;
                if (!QueueEndOfTurnEffects(_activePlayer))
                {
                    return false;
                }
                break;
            case GamePhases.Cleanup:
                return EndTurn();
            default:
                return false;
        }
        if (!FlushArchimylacrisEffects())
        {
            return false;
        }
        CheckWinCondition();
        if(_status != GameStatus.active)
        {
            return false;
        }
        return true; 
    }
    public bool AdvancePhase()
    {
        lock (_stateLock)
        {
            return AdvancePhaseInternal();
        }
    }
    private bool EndTurn()
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_activePlayer == null)
        {
            return false;
        }
        if(_activePlayer.Hand.Size() > 9)
        {
            return false;
        }
        if (!_board.ExpireTemporaryStatModifiers(_turnCount))
        {
            return false;
        }
        if (!_board.ExpireTemporaryKeywordModifiers(_turnCount))
        {
            return false;
        }
        if (!_board.ClearGrappleState())
        {
            return false;
        }
        int nextTurnCount = _turnCount + 1;
        if (!_board.ExpireStartOfTurnTemporaryStatModifiers(nextTurnCount))
        {
            return false;
        }
        if (!_board.ExpireStartOfTurnTemporaryKeywordModifiers(nextTurnCount))
        {
            return false;
        }
        if (!FlushArchimylacrisEffects())
        {
            return false;
        }
        if (_responseWindow.IsOpen)
        {
            return true;
        }
        _activePlayer.ResetTurnState();
        _attackBiomesThisTurn.Clear();
        if (_activePlayer == _player1)
        {
            _activePlayer = _player2;
        }
        else
        {
            _activePlayer = _player1;
        }
        _turnCount = nextTurnCount;
        _currentPhase = GamePhases.Untap;
        return true;    
    }
    public bool PlayCard(PlayerState player, CardInstance card, BiomeType biome, CardInstance? target = null)
    {
        lock (_stateLock)
        {
            bool windowWasOpen = _responseWindow.IsOpen;
            bool played = _cardActionResolver.PlayCard(player, card, biome, target);
            return FinishCardPlayPriority(player, played, windowWasOpen);
        }
    }
    private bool FinishCardPlayPriority(PlayerState player, bool played, bool windowWasOpen)
    {
        if (played && _status == GameStatus.active && !FlushArchimylacrisEffects())
        {
            return false;
        }
        if (!played || _status != GameStatus.active || _isResolvingPendingEffect)
        {
            return played;
        }
        PlayerState? opponent = GetOpponent(player);
        if (opponent == null)
        {
            return played;
        }
        if (windowWasOpen)
        {
            if (_responseWindow.IsOpen)
            {
                _responseWindow.ResetPasses();
                _responseWindow.SetPriority(opponent);
            }
            return played;
        }
        if (_currentPhase == GamePhases.Main && !_responseWindow.IsOpen && !_responseWindow.HasPendingEffects())
        {
            _responseWindow.Open(opponent);
        }
        return played;
    }
    public bool PlayAdaptation(PlayerState player, CardInstance adaptation, CardInstance host)
    {
        lock (_stateLock)
        {
            return _cardActionResolver.PlayAdaptation(player, adaptation, host);
        }
    }
    public bool PlayUnearthed(PlayerState player, CardInstance card, BiomeType biome, CardInstance? target = null)
    {
        lock (_stateLock)
        {
            bool played = _cardActionResolver.PlayUnearthed(player, card, biome, target);
            return FinishCardPlayPriority(player, played, windowWasOpen: false);
        }
    }
    public bool MigrateCard(PlayerState player, CardInstance card, BiomeType destination)
    {
        lock (_stateLock)
        {
            bool migrated = _cardActionResolver.MigrateCard(player, card, destination);
            return FinishCardPlayPriority(player, migrated, windowWasOpen: false);
        }
    }
    public bool BiomassCard(PlayerState player, CardInstance card)
    {
        lock (_stateLock)
        {
            bool placed = _cardActionResolver.BiomassCard(player, card);
            return FinishCardPlayPriority(player, placed, windowWasOpen: false);
        }
    }
    public bool DiscardCard(PlayerState player, CardInstance card)
    {
        lock (_stateLock)
        {
            return _cardActionResolver.DiscardCard(player, card);
        }
    }
    public bool TapBiomassCard(PlayerState player, CardInstance card, bool usePhenomenonBiomassBonus = false)
    {
        lock (_stateLock)
        {
            return _cardActionResolver.TapBiomassCard(player, card, usePhenomenonBiomassBonus);
        }
    }
    internal bool CheckWinCondition()
    {
        bool playerOneLost = _player1.GetHealth() <= 0;
        bool playerTwoLost = _player2.GetHealth() <= 0;
        if(playerOneLost && playerTwoLost)
        {
            _status = GameStatus.draw;
            _winningPlayer = null;
            return true;
        }
        if (playerOneLost)
        {
            _status = GameStatus.won;
            _winningPlayer = _player2;
            return true;
        }
        if (playerTwoLost)
        {
            _status = GameStatus.won;
            _winningPlayer = _player1;
            return true;
        }
        return false;
    }
    public PlayerState? GetWinningPlayer()
    {
        return _winningPlayer;
    }
    private void SetWinner(PlayerState winner)
    {
        _winningPlayer = winner;
        _status = GameStatus.won;
    }
    public GameStatus GetResultFor(PlayerState player)
    {
        if(player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }
        if(player != _player1 && player != _player2)
        {
            throw new ArgumentException("This player does not belong to this game.", nameof(player));
        }
        if(_status == GameStatus.draw)
        {
            return GameStatus.draw;
        }
        if(_status == GameStatus.won)
        {
            if(_winningPlayer == player)
            {
                return GameStatus.won;
            }
            return GameStatus.lost;
        }
        return _status;
    }
    public PlayerState? GetActivePlayer()
    {
        return _activePlayer;
    }
    public AgentObservation GetAgentObservationFor(PlayerState viewer, AgentDecisionKind decision)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        lock (_stateLock)
        {
            if (viewer != _player1 && viewer != _player2)
            {
                throw new ArgumentException("The viewer does not belong to this game.", nameof(viewer));
            }
            return AgentObservationBuilder.Build(this, viewer, _player1, _player2, decision);
        }
    }
    public bool SubmitAgentAction(PlayerState actor, AgentAction action)
    {
        if (actor == null || action == null)
        {
            return false;
        }
        lock (_stateLock)
        {
            if (actor != _player1 && actor != _player2)
            {
                return false;
            }
            return AgentActionDispatcher.TryApply(this, actor, action);
        }
    }
    public bool DeclareAttackers(PlayerState player, List<CardInstance> selectedAttackers, Dictionary<CardInstance, CardInstance>? devastateTarget = null, Dictionary<CardInstance, CardInstance>? grapplerTargets = null, Dictionary<CardInstance, CardInstance>? hunterTargets = null)
    {
        lock (_stateLock)
        {
            return _combatCoordinator.DeclareAttackers(player, selectedAttackers, devastateTarget, grapplerTargets, hunterTargets);
        }
    }
    internal bool DeclareBlocker(PlayerState defender, CardInstance attacker, CardInstance blocker, CardInstance? grapplerTarget = null, IReadOnlyList<CardInstance>? tenontosaurusSources = null, bool payForTrilobite = false)
    {
        lock (_stateLock)
        {
            return _combatCoordinator.DeclareBlocker(defender, attacker, blocker, grapplerTarget, tenontosaurusSources, payForTrilobite);
        }
    }
    public bool ProposeBlock(PlayerState defender, CardInstance attacker, CardInstance blocker, CardInstance? grapplerTarget = null, IReadOnlyList<CardInstance>? tenontosaurusSources = null, bool payForTrilobite = false)
    {
        lock (_stateLock)
        {
            return _combatCoordinator.ProposeBlock(defender, attacker, blocker, grapplerTarget, tenontosaurusSources, payForTrilobite);
        }
    }
    public bool ClearProposedBlocks(PlayerState defender)
    {
        lock (_stateLock)
        {
            return _combatCoordinator.ClearProposedBlocks(defender);
        }
    }
    public bool CommitProposedBlocks(PlayerState defender)
    {
        lock (_stateLock)
        {
            return _combatCoordinator.CommitProposedBlocks(defender);
        }
    }
    internal bool FinishBlockerDeclaration()
    {
        lock (_stateLock)
        {
            return _combatCoordinator.FinishBlockerDeclaration();
        }
    }
    public bool UseRepair(PlayerState player, CardInstance source, CardInstance target)
    {
        lock (_stateLock)
        {
            return _activatedAbilityResolver.UseRepair(player, source, target);
        }
    }
    public bool UseRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        lock (_stateLock)
        {
            if (HasPendingChoiceInternal())
            {
                return false;
            }
            return _activatedAbilityResolver.UseRunner(player, card, destination);
        }
    }
    public bool UseScavenge(PlayerState player, CardInstance source, CardInstance target)
    {
        lock (_stateLock)
        {
            return _activatedAbilityResolver.UseScavenge(player, source, target);
        }
    }
    public bool UseArchelon(PlayerState player, CardInstance source)
    {
        lock (_stateLock)
        {
            return _activatedAbilityResolver.UseArchelon(player, source);
        }
    }
    public bool UseOviraptor(PlayerState player, CardInstance source, CardInstance target)
    {
        lock (_stateLock)
        {
            return _activatedAbilityResolver.UseOviraptor(player, source, target);
        }
    }
    public bool UseDilophosaurus(PlayerState player, CardInstance source, CardInstance target)
    {
        lock (_stateLock)
        {
            return _activatedAbilityResolver.UseDilophosaurus(player, source, target);
        }
    }
    public bool UseCorythosaurus(PlayerState player, CardInstance source, CardInstance target, BiomeType destination)
    {
        lock (_stateLock)
        {
            return _activatedAbilityResolver.UseCorythosaurus(player, source, target, destination);
        }
    }
    public bool UseMaiasaura(PlayerState player, CardInstance source, MaiasauraBenefit benefit)
    {
        lock (_stateLock)
        {
            return _activatedAbilityResolver.UseMaiasaura(player, source, benefit);
        }
    }
    public bool UseMajungasaurus(PlayerState player, CardInstance source, CardInstance selectedTarpitsCard)
    {
        lock (_stateLock)
        {
            return _activatedAbilityResolver.UseMajungasaurus(player, source, selectedTarpitsCard);
        }
    }
    public bool ResolveCombat()
    {
        lock (_stateLock)
        {
            return _combatCoordinator.ResolveCombat();
        }
    }
    public bool PlayBiomassCard(PlayerState player, CardInstance card, BiomeType biome, CardInstance? target = null)
    {
        lock (_stateLock)
        {
            bool windowWasOpen = _responseWindow.IsOpen;
            bool played = _cardActionResolver.PlayBiomassCard(player, card, biome, target);
            return FinishCardPlayPriority(player, played, windowWasOpen);
        }
    }
    public bool IsResponseWindowOpen()
    {
        return _responseWindow.IsOpen;
    }
    public bool IsCombatStartPending()
    {
        lock (_stateLock)
        {
            return _combatStartPending && _responseWindow.IsOpen;
        }
    }
    public PlayerState? GetPriorityPlayer()
    {
        return _responseWindow.PriorityPlayer;
    }
    internal PlayerState? GetOpponent(PlayerState player)
    {
        if(player == _player1)
        {
            return _player2;
        }
        if(player == _player2)
        {
            return _player1;
        }
        return null;
    }
    public bool AddPendingEffect(PendingEffect effect, PlayerState playerWhoPlayedIt)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active)
            {
                return false;
            }
            if (effect == null || playerWhoPlayedIt == null)
            {
                return false;
            }
            if(effect.Controller != playerWhoPlayedIt)
            {
                return false;
            }
            PlayerState? opponent = GetOpponent(playerWhoPlayedIt);
            if (opponent == null)
            {
                return false;
            }
            if (HasPendingChoiceInternal())
            {
                return false;
            }
            if (_responseWindow.IsOpen)
            {
                return _responseWindow.AddEffect(effect, opponent);
            }
            return _responseWindow.BeginWithEffect(effect, opponent);
        }
    }
    // Supply the active player's triggers first, then the defending player's triggers.
    public bool AddTriggeredEffects(IReadOnlyList<PendingEffect> triggeredEffects)
    {
        return AddTriggeredEffects(triggeredEffects, queueBehindPendingChoice: false);
    }
    internal bool AddTriggeredEffects(IReadOnlyList<PendingEffect> triggeredEffects, bool queueBehindPendingChoice)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active)
            {
                return false;
            }
            if (triggeredEffects == null)
            {
                return false;
            }
            if (triggeredEffects.Count == 0)
            {
                return true;
            }
            foreach (PendingEffect effect in triggeredEffects)
            {
                if (effect == null)
                {
                    return false;
                }
                if (GetOpponent(effect.Controller) == null)
                {
                    return false;
                }
            }
            if (_activePlayer == null)
            {
                return false;
            }
            if (_isResolvingPendingEffect || !HasPendingChoiceInternal())
            {
                return _responseWindow.AddEffects(triggeredEffects, _activePlayer);
            }
            if (!queueBehindPendingChoice)
            {
                return false;
            }
            PendingEffect? currentChoice = _responseWindow.PopEffect();
            try
            {
                return _responseWindow.AddEffects(triggeredEffects, _activePlayer);
            }
            finally
            {
                if (currentChoice != null)
                {
                    _responseWindow.PushEffect(currentChoice);
                }
            }
        }
    }
    public bool PassPriority(PlayerState player)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active)
            {
                return false;
            }
            if (!_responseWindow.IsOpen)
            {
                return false;
            }
            if (_responseWindow.PriorityPlayer != player)
            {
                return false;
            }
            if (HasPendingChoiceInternal())
            {
                return false;
            }
            if (!_responseWindow.RegisterPass())
            {
                return false;
            }
            if (_responseWindow.ConsecutivePasses < 2)
            {
                PlayerState? opponent = GetOpponent(player);
                if (opponent == null)
                {
                    return false;
                }
                return _responseWindow.SetPriority(opponent);
            }
            return ResolveTopPendingEffect();
        }
    }
    public bool OpenResponseWindow(PlayerState firstPriorityPlayer)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active)
            {
                return false;
            }
            if (firstPriorityPlayer == null)
            {
                return false;
            }
            if (GetOpponent(firstPriorityPlayer) == null)
            {
                return false;
            }
            return _responseWindow.Open(firstPriorityPlayer);
        }
    }
    public bool RequestMainPhaseResponseWindow(PlayerState player)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active || _currentPhase != GamePhases.Main || _activePlayer != player || _responseWindow.IsOpen || _responseWindow.HasPendingEffects())
            {
                return false;
            }
            return _responseWindow.Open(player);
        }
    }
    public bool PlayMappedInstant(PlayerState player, CardInstance card, CardInstance? target = null, CardInstance? selectedCard = null, BiomeType? selectedBiome = null, IReadOnlyList<DinosaurMigrationChoice>? migrationChoices = null)
    {
        lock (_stateLock)
        {
            if (player == null || card == null)
            {
                return false;
            }
            if (!_cardAbilityEffectFactory.TryCreate(card, player, target, selectedCard, selectedBiome, migrationChoices, out InstantEffect? effect))
            {
                return false;
            }
            if (effect == null)
            {
                return false;
            }
            return PlayInstant(player, card, effect);
        }
    }
    public bool PlayInstant(PlayerState player, CardInstance card, InstantEffect effect)
    {
        lock (_stateLock)
        {
            if(_status != GameStatus.active)
            {
                return false;
            }
            if(player == null || card == null || effect == null)
            {
                return false;
            }
            if (HasPendingChoiceInternal())
            {
                return false;
            }
            if(!_responseWindow.IsOpen || _responseWindow.PriorityPlayer != player)
            {
                return false;
            }
            if(card.GetCardType() != CardType.Instant)
            {
                return false;
            }
            if (!_board.CanPlayCardUnderCurrentPhenomenon(card))
            {
                return false;
            }
            if(effect.InstantCard != card || effect.Controller != player)
            {
                return false;
            }
            if (!effect.CanPlay(this))
            {
                return false;
            }
            if(effect is TargetedInstantEffect targetedEffect && !targetedEffect.HasLegalTarget(this))
            {
                return false;
            }
            if (!player.Hand.Contains(card))
            {
                return false;
            }
            int cost = card.GetCurrentBiomassCost();
            if (!player.Hand.Remove(card))
            {
                return false;
            }
            if (!player.SpendBiomass(cost))
            {
                player.Hand.Push(card);
                return false;
            }
            if (!card.SendToStack())
            {
                player.AddBiomass(cost);
                player.Hand.Push(card);
                return false;
            }
            if(!AddPendingEffect(effect, player))
            {
                card.SendToHand();
                player.Hand.Push(card);
                player.AddBiomass(cost);
                return false;
            }
            return true;
        }
    }
    private bool CloseResponseWindowAndContinue()
    {
        _responseWindow.Close();
        if (!_combatStartPending)
        {
            return true;
        }
        _combatStartPending = false;
        if (_status != GameStatus.active || _currentPhase != GamePhases.Main)
        {
            return true;
        }
        _currentPhase = GamePhases.Combat;
        _escapeReflexQueuedAtCombatEnd = false;
        _combatState.BeginCombat();
        return true;
    }
    internal bool FlushArchimylacrisEffects()
    {
        IReadOnlyList<PendingEffect> effects = _board.TakeArchimylacrisEffects();
        if (effects.Count == 0)
        {
            return true;
        }

        List<PendingEffect> orderedEffects = effects.OrderByDescending(effect => effect.Controller == _activePlayer).ToList();
        if (AddTriggeredEffects(orderedEffects, queueBehindPendingChoice: true))
        {
            return true;
        }

        _board.QueueArchimylacrisEffects(effects);
        return false;
    }
    private bool ResolveTopPendingEffect()
    {
        PendingEffect? effect = _responseWindow.PopEffect();
        if (effect == null)
        {
            return CloseResponseWindowAndContinue();
        }
        bool effectResolved;
        bool wasResolvingPendingEffect = _isResolvingPendingEffect;
        _isResolvingPendingEffect = true;
        try
        {
            effectResolved = effect.Resolve(this);
        }
        finally
        {
            _isResolvingPendingEffect = wasResolvingPendingEffect;
        }
        _combatResolver.UpdateBeachedCombatRemoval(_combatState);
        if (!effectResolved)
        {
            _responseWindow.PushEffect(effect);
            if (HasPendingChoiceInternal())
            {
                _responseWindow.ResetPasses();
                return true;
            }
            return false;
        }
        if (!FlushArchimylacrisEffects())
        {
            return false;
        }
        CheckWinCondition();
        if (_status != GameStatus.active)
        {
            return CloseResponseWindowAndContinue();
        }
        _responseWindow.ResetPasses();
        if (_activePlayer == null)
        {
            return false;
        }
        return _responseWindow.SetPriority(_activePlayer);
    }
    public PendingCardChoice? GetPendingCardChoice(PlayerState player)
    {
        lock (_stateLock)
        {
            if (player == null)
            {
                return null;
            }
            PendingCardChoice? combatChoice = _combatCoordinator.GetPendingTailAutotomyChoice(player);
            if (combatChoice != null)
            {
                return combatChoice;
            }
            if (_responseWindow.PeekEffect() is not ICardChoicePendingEffect choiceEffect)
            {
                return null;
            }
            PendingCardChoice? choice = choiceEffect.PendingChoice;
            if (choice == null || choice.Controller != player)
            {
                return null;
            }
            return choice;
        }
    }
    public bool SubmitPendingCardChoice(PlayerState player, CardInstance? selectedCard)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active || player == null)
            {
                return false;
            }
            if (_combatCoordinator.GetPendingTailAutotomyChoice(player) != null)
            {
                return _combatCoordinator.SubmitTailAutotomyChoice(player, selectedCard);
            }
            if (!_responseWindow.IsOpen)
            {
                return false;
            }
            if (_responseWindow.PeekEffect() is not ICardChoicePendingEffect choiceEffect)
            {
                return false;
            }
            PendingCardChoice? choice = choiceEffect.PendingChoice;
            if (choice == null || choice.Controller != player)
            {
                return false;
            }
            if (!choiceEffect.SubmitCardChoice(selectedCard))
            {
                return false;
            }
            return ResolveTopPendingEffect();
        }
    }
    public PendingBiomeChoice? GetPendingBiomeChoice(PlayerState player)
    {
        lock (_stateLock)
        {
            if (player == null || _responseWindow.PeekEffect() is not IBiomeChoicePendingEffect effect)
            {
                return null;
            }

            PendingBiomeChoice? choice = effect.PendingBiomeChoice;
            if (choice == null || choice.Controller != player)
            {
                return null;
            }

            return choice;
        }
    }
    public bool SubmitPendingBiomeChoice(PlayerState player, BiomeType? destination)
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active ||
                player == null ||
                !_responseWindow.IsOpen ||
                _responseWindow.PeekEffect() is not IBiomeChoicePendingEffect effect)
            {
                return false;
            }

            PendingBiomeChoice? choice = effect.PendingBiomeChoice;
            if (choice == null || choice.Controller != player)
            {
                return false;
            }

            if (!effect.SubmitBiomeChoice(destination))
            {
                return false;
            }

            return ResolveTopPendingEffect();
        }
    }
    private bool HasPendingChoiceInternal()
    {
        PendingEffect? effect = _responseWindow.PeekEffect();

        if (effect is ICardChoicePendingEffect cardChoice && cardChoice.PendingChoice != null)
        {
            return true;
        }

        return effect is IBiomeChoicePendingEffect biomeChoice && biomeChoice.PendingBiomeChoice != null;
    }
    internal bool ShuffleDeck(PlayerState player)
    {
        if (player == null)
        {
            return false;
        }
        lock (_stateLock)
        {
            if (player != _player1 && player != _player2)
            {
                return false;
            }
            return player.Deck.Shuffle(_random);
        }
    }
    internal bool ScheduleToxicSporesEffect()
    {
        lock (_stateLock)
        {
            if (_status != GameStatus.active)
            {
                return false;
            }
            if (_currentPhase == GamePhases.End ||  _currentPhase == GamePhases.Cleanup)
            {
                return false;
            }
            _toxicSporesEffectsPending++;
            return true;
        }
    }
    private bool ResolveToxicSporesAtCombatEnd()
    {
        if (_toxicSporesEffectsPending == 0)
        {
            return true;
        }
        foreach (CardInstance attacker in _combatState.Attackers)
        {
            if (!_board.IsCardInPlay(attacker))
            {
                continue;
            }
            if (attacker.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (attacker.HasKeyword(Keywords.Immune.Name))
            {
                continue;
            }
            if (!attacker.AddCounter(Counters.Poison.Name, _toxicSporesEffectsPending))
            {
                return false;
            }
        }
        if (!_board.CollectCardsSentToTarpits())
        {
            return false;
        }
        _toxicSporesEffectsPending = 0;
        return true;
    }
    internal bool CanRedirectTopPendingInstant(PlayerState redirectingPlayer)
    {
        if (redirectingPlayer == null || !_responseWindow.IsOpen)
        {
            return false;
        }
        PendingEffect? pendingEffect = _responseWindow.PeekEffect();
        if (pendingEffect is not InstantEffect)
        {
            return false;
        }
        if (pendingEffect.Controller == redirectingPlayer)
        {
            return false;
        }
        return pendingEffect is IRedirectablePendingEffect;
    }
    internal bool TryRedirectTopPendingInstantTarget(PlayerState redirectingPlayer, CardInstance newTarget)
    {
        if (newTarget == null)
        {
            return false;
        }
        if (!CanRedirectTopPendingInstant(redirectingPlayer))
        {
            return false;
        }
        PendingEffect? pendingEffect = _responseWindow.PeekEffect();
        if (pendingEffect is not IRedirectablePendingEffect redirectableEffect)
        {
            return false;
        }
        return redirectableEffect.TryRedirectTarget(newTarget);
    }
    private bool QueuePhenomenonUpkeepEffects(PlayerState player)
    {
        if (player == null)
        {
            return false;
        }
        CardInstance phenomenon = _board.CurrentPhenomenon;
        if (!_board.IsCurrentPhenomenon(phenomenon))
        {
            return true;
        }
        HashSet<string> handledAbilityKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string abilityKey in phenomenon.GetCurrentAbilityKeys())
        {
            if (!handledAbilityKeys.Add(abilityKey))
            {
                continue;
            }
            if (!BuiltInPhenomenonEffectRegistry.TryCreateUpkeepEffect(abilityKey, phenomenon, player, _board, out PendingEffect? effect))
            {
                continue;
            }
            if (effect == null)
            {
                return false;
            }
            if (!AddPendingEffect(effect, player))
            {
                return false;
            }
        }
        return true;
    }
}
