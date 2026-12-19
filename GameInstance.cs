public class GameInstance
{
    private GameStatus _status;
    private PlayerState? _activePlayer; // make this nullable
    private Random _random = new Random();
    private int _turnCount;
    private GamePhases _currentPhase;
    private PlayerState _player1;
    private PlayerState _player2;
    private BoardState _board;
    private PlayerState? _winningPlayer;
    private CombatState _combatState;
    private CombatResolver _combatResolver;
    private CardInstanceIDGenerator _idGenerator;
    private EffectStack _effectStack;
    public enum GamePhases
    {
        Untap, Upkeep, Draw, Main, Combat, End, Cleanup
    }

    public enum GameStatus
    {
        setup, active, won, draw, lost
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
        _combatResolver = new CombatResolver(_board);
        _currentPhase = GamePhases.Untap;
        _status = GameStatus.setup;
        _combatState = new CombatState();
        _idGenerator = idGenerator;
        _effectStack = new EffectStack();
    }

    public bool HasPendingEffects()
    {
        return _effectStack.HasPendingEffects();
    }

    public GamePhases GetCurrentPhase => _currentPhase;
    public GameStatus GetCurrentGameStatus => _status;
    public int GetTurnCount => _turnCount;
    public PlayerState? GetPlayerState => _activePlayer;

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

    private bool CanUseDinosaurAbility(PlayerState player, CardInstance source)
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(player == null || source == null)
        {
            return false;
        }
        if(_activePlayer != player)
        {
            return false;
        }
        if(!ControlsCard(player, source))
        {
            return false;
        }
        if (!source.CanActOnTurn(_turnCount))
        {
            return false;
        }
        if(_currentPhase == GamePhases.Main)
        {
            return true;
        }
        return false;
    }

    private bool FlipCoin(Random random) => random.Next(2) == 0;

    private PlayerState? GetNonActivePlayer()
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

    public bool StartGame()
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
        _status = GameStatus.active;
        _turnCount = 1;
        return true;

    }
    private bool DrawCard()
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_activePlayer == null)
        {
            return false;
        }
        if(_currentPhase != GamePhases.Draw)
        {
            return false;
        }
        if(_turnCount == 1) // First player skips the draw phase of their first turn.
        {
            return true;
        }
        if (!_activePlayer.DrawCard())
        {
            PlayerState? winner = GetNonActivePlayer();
            if(winner == null)
            {
                return false;
            }
            SetWinner(winner);
            return false;
        }
        return true;
    }
    public bool AdvancePhase()
    {
        if(_status != GameStatus.active)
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
                break;
            case GamePhases.Upkeep:
                if(_activePlayer == null)
                {
                    return false;
                }
                _board.ResolveNesting(_activePlayer, _idGenerator);
                _board.ResolveSymbiosisUpkeep(_activePlayer);
                _board.ResolveUpkeep(_activePlayer);
                _board.CollectCardsSentToTarpits();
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
                break;
            case GamePhases.Main:
                _currentPhase = GamePhases.Combat;
                _combatState.BeginCombat();
                break;
            case GamePhases.Combat:
            if(_combatState.Step != CombatStep.None)
                {
                    return false;
                }
                _currentPhase = GamePhases.End;
                break;
            case GamePhases.End:
                _currentPhase = GamePhases.Cleanup;
                break;
            case GamePhases.Cleanup:
                return EndTurn();
            default:
                return false;
        }
        CheckWinCondition();
        if(_status != GameStatus.active)
        {
            return false;
        }
        return true;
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
        _activePlayer.ResetTurnState();
        if (_activePlayer == _player1)
        {
            _activePlayer = _player2;
        }
        else
        {
            _activePlayer = _player1;
        }
        _turnCount++;
        _currentPhase = GamePhases.Untap;
        return true;    
    }
    public bool PlayCard(PlayerState player, CardInstance card, BiomeType biome, CardInstance? target = null) //target is for targetting keywords like swallow whole, devestate, intimidate
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(player == null || card == null)
        {
            return false;
        }
        if(!CanPlayCardNow(card))
        {
            return false;
        }
        if(_activePlayer != player)
        {
            return false;
        }
        if (!global::Biome.IsPlayableBiome(biome))
        {
            return false;
        }
        if(card.HasKeyword(Keywords.Symbiosis.Name) && target != null && !_board.CanChooseSymbiosisHost(player, card, target, biome))
        {
            return false;
        }
        if (!player.Hand.Remove(card))
        {
            return false;
        }
        int cost = card.GetCurrentBiomassCost();
        if (!player.SpendBiomass(cost))
        {
            player.Hand.Push(card);
            return false;
        }
        bool enteredPlay;
        if(card.GetCardType() == CardType.Phenomenon)
        {
            enteredPlay = _board.AddPhenomenonToBoard(player, card);
        }
        else
        {
            enteredPlay = _board.AddCardToBoard(player, card, biome);
        }
        if (!enteredPlay)
        {
            player.AddBiomass(cost);
            player.Hand.Push(card);
            return false;
        }
        if(card.HasKeyword(Keywords.Symbiosis.Name) && target != null)
        {
            _board.ResolveSymbiosisEntry(player, card, target);
        }
        if(card.HasKeyword(Keywords.SwallowWhole.Name) && target != null)
        {
            _board.ResolveSwallowWhole(card, target);
        }
        if (card.HasKeyword(Keywords.Intimidate.Name) && target != null)
        {
            _board.ResolveIntimidate(card, target, _turnCount);
        }
        CheckWinCondition();
        return true;
    }

    public bool PlayUnearthed(PlayerState player, CardInstance card, BiomeType biome)
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_currentPhase != GamePhases.Main)
        {
            return false;
        }
        if(player == null || card == null)
        {
            return false;
        }
        if(_activePlayer != player)
        {
            return false;
        }
        if (!global::Biome.IsPlayableBiome(biome))
        {
            return false;
        }
        if(card.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!card.HasKeyword(Keywords.Unearthed.Name))
        {
            return false;
        }
        int cost = card.GetUnearthedPlayCost();
        if(cost < 0)
        {
            return false;
        }
        CardInstance? removedCard = player.Tarpits.SearchAndRemove(existingCard => existingCard == card);
        if(removedCard == null)
        {
            return false;
        }
        if (!player.SpendBiomass(cost))
        {
            player.Tarpits.Push(removedCard);
            return false;
        }
        if(!_board.AddCardToBoard(player, removedCard, biome))
        {
            player.AddBiomass(cost);
            player.Tarpits.Push(removedCard);
            return false;
        }
        if (!removedCard.IncrementUnearthedCounter())
        {
            return false;
        }
        CheckWinCondition();
        return true;
    }
    public bool MigrateCard(PlayerState player, CardInstance card, BiomeType destination)
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_currentPhase != GamePhases.Main)
        {
            return false;
        }
        if(player == null || card == null)
        {
            return false;
        }
        if(_activePlayer != player)
        {
            return false;
        }
        if(!ControlsCard(player, card))
        {
            return false;
        }
        if (!player.SpendBiomass(1))
        {
            return false;
        }
        if(!_board.MigrateCard(card, destination))
        {
            player.AddBiomass(1);
            return false;
        }
        CheckWinCondition();
        return true;
    }

    public bool BiomassCard(PlayerState player, CardInstance card)
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_currentPhase != GamePhases.Main)
        {
            return false;
        }
        if(player == null || card == null)
        {
            return false;
        }
        if(_activePlayer != player)
        {
            return false;
        }
        return player.AddCardToBiomass(card);
    }
    private bool CheckWinCondition()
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

    public bool DeclareAttackers(PlayerState player, List<CardInstance> selectedAttackers, Dictionary<CardInstance, CardInstance>? devastateTarget = null, Dictionary<CardInstance, CardInstance>? grapplerTargets = null, Dictionary<CardInstance, CardInstance>? hunterTargets = null)
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_currentPhase != GamePhases.Combat || _combatState.Step != CombatStep.DeclareAttackers)
        {
            return false;
        }
        return _combatResolver.DeclareAttackers(player, selectedAttackers, _activePlayer, _combatState, _turnCount, devastateTarget, grapplerTargets, hunterTargets);
    }

    public bool DeclareBlocker(PlayerState defender, CardInstance attacker, CardInstance blocker, CardInstance? grapplerTarget = null)
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_currentPhase != GamePhases.Combat || _combatState.Step != CombatStep.DeclareBlockers)
        {
            return false;
        }
        return _combatResolver.DeclareBlocker(defender, GetNonActivePlayer(), _activePlayer, attacker, blocker, _combatState, _turnCount, grapplerTarget);
    }

    public bool FinishBlockerDeclaration()
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_currentPhase != GamePhases.Combat || _combatState.Step != CombatStep.DeclareBlockers)
        {
            return false;
        }
        return _combatResolver.FinishBlockerDeclaration(_combatState, _activePlayer, _turnCount);
    }

    private bool IsCombatReady()
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_currentPhase != GamePhases.Combat || _combatState.Step != CombatStep.Damage)
        {
            return false;
        }
        return true;
    }
    

    public bool UseRepair(PlayerState player, CardInstance source, CardInstance target)
    {
        if(target == null)
        {
            return false;
        }
        if(!CanUseDinosaurAbility(player, source))
        {
            return false;
        }
        if (_board.GetController(target) != player)
        {
            return false;
        }
        if(!_board.IsCardInPlay(source) || !_board.CardsInPlay.Contains(target))
        {
            return false;
        }
        int repairLevel = source.GetKeywordLevel(Keywords.Repair.Name);
        if(repairLevel <= 0)
        {
            return false;
        }
        if(source.GetCurrentBiome() != target.GetCurrentBiome())
        {
            return false;
        }
        return target.RepairArmor(repairLevel);
    }

    public bool UseRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        if(!CanUseDinosaurAbility(player, card))
        {
            return false;
        }
        if(!_board.MigrateWithRunner(player, card, destination))
        {
            return false;
        }
        CheckWinCondition();
        return true;
    }

    public bool UseScavenge(PlayerState player, CardInstance source, CardInstance target)
    {
        if (!CanUseDinosaurAbility(player, source))
        {
            return false;
        }
        if(target == null)
        {
            return false;
        }
        if (!_board.IsCardInPlay(source))
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.Scavenge.Name))
        {
            return false;
        }
        if (source.HasUsedScavengeThisTurn())
        {
            return false;
        }
        // Find the chosen card in the player's Tarpits, Remove it, and return it; return null if it was not found.
        CardInstance? removedCard = player.Tarpits.SearchAndRemove(card => card == target);
        if(removedCard == null)
        {
            return false;
        }
        if (!removedCard.SendToExile())
        {
            player.Tarpits.Push(removedCard);
            return false;
        }
        if (!source.Scavenge())
        {
            removedCard.SendToTarpits();
            player.Tarpits.Push(removedCard);
            return false;
        }
        player.Exile.Push(removedCard);
        return true;
    }
    public bool ResolveCombat()
    {
        if (!IsCombatReady())
        {
            return false;
        }
        PlayerState? defender = GetNonActivePlayer();
        if(defender == null)
        {
            return false;
        }
        List<(CardInstance source, CardInstance target, int damage)> firstHit = _combatResolver.ResolveFirstCombatHit(defender, _combatState);
        _combatResolver.ApplyPendingCombatDamage(firstHit, _combatState);
        _board.CollectCardsSentToTarpits();
        List<(CardInstance source, CardInstance target, int damage)> secondHit = _combatResolver.ResolveSecondCombatHit(defender, _combatState);
        _combatResolver.ApplyPendingCombatDamage(secondHit, _combatState);
        _board.CollectCardsSentToTarpits();
        _combatState.Step = CombatStep.None;
        CheckWinCondition();
        return true;
    }

    public bool PlayBiomassCard(PlayerState player, CardInstance card, BiomeType biome, CardInstance? target = null)
    {
        if(_status != GameStatus.active)
        {
            return false;
        }
        if(_currentPhase != GamePhases.Main)
        {
            return false;
        }
        if(player == null || card == null)
        {
            return false;
        }
        if(_activePlayer != player)
        {
            return false;
        }
        if (!global::Biome.IsPlayableBiome(biome))
        {
            return false;
        }
        if (!player.CanPlayFromBiomass(card))
        {
            return false;
        }
        if(card.HasKeyword(Keywords.Symbiosis.Name) && target != null && !_board.CanChooseSymbiosisHost(player, card, target, biome))
        {
            return false;
        }
        int cost = card.GetCurrentBiomassCost();
        if (!player.Biomass.Remove(card))
        {
            return false;
        }
        if (!player.SpendBiomass(cost))
        {
            player.Biomass.Push(card);
            return false;
        }
        if(!_board.AddCardToBoard(player, card, biome))
        {
            player.AddBiomass(cost);
            player.Biomass.Push(card);
            return false;
        }
        if(card.HasKeyword(Keywords.Symbiosis.Name) && target != null)
        {
            _board.ResolveSymbiosisEntry(player, card, target);
        }
        if(card.HasKeyword(Keywords.SwallowWhole.Name) && target != null)
        {
            _board.ResolveSwallowWhole(card, target);
        }
        if (card.HasKeyword(Keywords.Intimidate.Name) && target != null)
        {
            _board.ResolveIntimidate(card, target, _turnCount);
        }
        CheckWinCondition();
        return true;
    }

    private bool CanPlayCardNow(CardInstance card)
    {
        if(card == null)
        {
            return false;
        }
        if(_currentPhase == GamePhases.Main && !HasPendingEffects())
        {
            return true;
        }
        return false;
    }

}