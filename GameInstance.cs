public class GameInstance
{
    private GameStatus status;
    private PlayerState? activePlayer; // make this nullable
    private Random random = new Random();
    private int TurnCount;
    private GamePhases CurrentPhase;
    private PlayerState Player1;
    private PlayerState Player2;
    private BoardState board;
    private PlayerState? winningPlayer;
    private CombatState combatState;
    private CombatResolver combatResolver;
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

    public GameInstance(PlayerState p1, PlayerState p2)
    {
        ArgumentNullException.ThrowIfNull(p1);
        ArgumentNullException.ThrowIfNull(p2);
        this.Player1 = p1;
        this.Player2 = p2;
        TurnCount = 0;
        board = new BoardState();
        combatResolver = new CombatResolver(board);
        CurrentPhase = GamePhases.Untap;
        status = GameStatus.setup;
        combatState = new CombatState();
    }

    public GamePhases GetCurrentPhase => CurrentPhase;
    public GameStatus GetCurrentGameStatus => status;
    public int GetTurnCount => TurnCount;
    public PlayerState? GetPlayerState => activePlayer;

    private bool drawToHandHelper(PlayerState player, int num)
    {
        if(player == null || num < 0)
        {
            return false;
        }
        num -= player.hand.size();
        if (num <= 0)
        {
            return true;
        }
        return player.DrawCards(num);
    }

    public bool ControlsCard(PlayerState player, CardInstance card)
    {
        return board.GetController(card) == player;
    }

    private bool FlipCoin(Random random) => random.Next(2) == 0;

    private PlayerState? getNonActivePlayer()
    {
        if(Player1 == activePlayer)
        {
            return Player2;
        }
        if(Player2 == activePlayer)
        {
            return Player1;
        }
        return null;
    }

    public bool StartGame()
    {
        if(status != GameStatus.setup)
        {
            return false;
        }
        if (Player1.deck.size() != 60 || Player2.deck.size() != 60)
        {
            return false;
        }
        if (FlipCoin(random))
        {
            activePlayer = Player1;
        }
        else
        {
            activePlayer = Player2;
        }
        Player1.deck.Shuffle(random);
        Player2.deck.Shuffle(random);
        if (!drawToHandHelper(Player1, 7))
        {
            return false;
        }

        if (!drawToHandHelper(Player2, 7))
        {
            return false;
        }
        status = GameStatus.active;
        TurnCount = 1;
        return true;

    }
    private bool DrawCard()
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(activePlayer == null)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Draw)
        {
            return false;
        }
        if(TurnCount == 1) // First player skips the draw phase of their first turn.
        {
            return true;
        }
        if (!activePlayer.DrawCard())
        {
            PlayerState? winner = getNonActivePlayer();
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
        if(status != GameStatus.active)
        {
            return false;
        }
        switch (CurrentPhase)
        {
            case GamePhases.Untap:
                if(activePlayer == null)
                {
                    return false;
                }
                board.ResolveUntap(activePlayer);
                CurrentPhase = GamePhases.Upkeep;
                break;
            case GamePhases.Upkeep:
                if(activePlayer == null)
                {
                    return false;
                }
                board.ResolveUpkeep(activePlayer);
                board.CollectCardsSentToTarpits();
                CurrentPhase = GamePhases.Draw;
                break;
            case GamePhases.Draw:
                if (!DrawCard())
                {
                    return false;
                }
                CurrentPhase = GamePhases.Main;
                if(activePlayer == null)
                {
                    return false;
                }
                board.ResolveFeeder(activePlayer);
                break;
            case GamePhases.Main:
                CurrentPhase = GamePhases.Combat;
                combatState.BeginCombat();
                break;
            case GamePhases.Combat:
            if(combatState.Step != CombatStep.None)
                {
                    return false;
                }
                CurrentPhase = GamePhases.End;
                break;
            case GamePhases.End:
                CurrentPhase = GamePhases.Cleanup;
                break;
            case GamePhases.Cleanup:
                return EndTurn();
            default:
                return false;
        }
        CheckWinCondition();
        if(status != GameStatus.active)
        {
            return false;
        }
        return true;
    }
    private bool EndTurn()
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(activePlayer == null)
        {
            return false;
        }
        activePlayer.ResetTurnState();
        if (activePlayer == Player1)
        {
            activePlayer = Player2;
        }
        else
        {
            activePlayer = Player1;
        }
        TurnCount++;
        CurrentPhase = GamePhases.Untap;
        return true;    
    }
    public bool PlayCard(PlayerState player, CardInstance card, BiomeType biome)
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Main)
        {
            return false;
        }
        if(player == null || card == null)
        {
            return false;
        }
        if(activePlayer != player)
        {
            return false;
        }
        if (!Biome.isPlayableBiome(biome))
        {
            return false;
        }
        if (!player.hand.remove(card))
        {
            return false;
        }
        int cost = card.GetCurrentBiomassCost();
        if (!player.spendBiomass(cost))
        {
            player.hand.push(card);
            return false;
        }
        if(!board.AddCardToBoard(player, card, biome))
        {
            player.addBiomass(cost);
            player.hand.push(card);
            return false;
        }
        CheckWinCondition();
        return true;
    }
    public bool MigrateCard(PlayerState player, CardInstance card, BiomeType destination)
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Main)
        {
            return false;
        }
        if(player == null || card == null)
        {
            return false;
        }
        if(activePlayer != player)
        {
            return false;
        }
        if(!ControlsCard(player, card))
        {
            return false;
        }
        if (!player.spendBiomass(1))
        {
            return false;
        }
        if(!board.MigrateCard(card, destination))
        {
            player.addBiomass(1);
            return false;
        }
        CheckWinCondition();
        return true;
    }

    public bool BiomassCard(PlayerState player, CardInstance card)
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Main)
        {
            return false;
        }
        if(player == null || card == null)
        {
            return false;
        }
        if(activePlayer != player)
        {
            return false;
        }
        return player.addCardToBiomass(card);
    }
    private bool CheckWinCondition()
    {
        bool playerOneLost = Player1.getHealth() <= 0;
        bool playerTwoLost = Player2.getHealth() <= 0;
        if(playerOneLost && playerTwoLost)
        {
            status = GameStatus.draw;
            winningPlayer = null;
            return true;
        }
        if (playerOneLost)
        {
            status = GameStatus.won;
            winningPlayer = Player2;
            return true;
        }
        if (playerTwoLost)
        {
            status = GameStatus.won;
            winningPlayer = Player1;
            return true;
        }
        return false;
    }

    public PlayerState? GetWinningPlayer()
    {
        return winningPlayer;
    }

    private void SetWinner(PlayerState winner)
    {
        winningPlayer = winner;
        status = GameStatus.won;
    }

    public GameStatus GetResultFor(PlayerState player)
    {
        if(player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }
        if(player != Player1 && player != Player2)
        {
            throw new ArgumentException("This player does not belong to this game.", nameof(player));
        }
        if(status == GameStatus.draw)
        {
            return GameStatus.draw;
        }
        if(status == GameStatus.won)
        {
            if(winningPlayer == player)
            {
                return GameStatus.won;
            }
            return GameStatus.lost;
        }
        return status;
    }

    public PlayerState? GetActivePlayer()
    {
        return activePlayer;
    }

    public bool DeclareAttackers(PlayerState player, List<CardInstance> selectedAttackers)
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Combat || combatState.Step != CombatStep.DeclareAttackers)
        {
            return false;
        }
        return combatResolver.DeclareAttackers(player, selectedAttackers, activePlayer, combatState);
    }

    public bool DeclareBlocker(PlayerState defender, CardInstance attacker, CardInstance blocker)
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Combat || combatState.Step != CombatStep.DeclareBlockers)
        {
            return false;
        }
        return combatResolver.DeclareBlocker(defender, getNonActivePlayer(), activePlayer, attacker, blocker, combatState);
    }

    public bool FinishBlockerDeclaration()
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Combat || combatState.Step != CombatStep.DeclareBlockers)
        {
            return false;
        }
        return combatResolver.FinishBlockerDeclaration(combatState);
    }

    private bool IsCombatReady()
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Combat || combatState.Step != CombatStep.Damage)
        {
            return false;
        }
        return true;
    }
    

    public bool UseRepair(PlayerState player, CardInstance source, CardInstance target)
    {
        if(status != GameStatus.active)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Main)
        {
            return false;
        }
        if(player == null || source == null || target == null)
        {
            return false;
        }
        if(activePlayer != player)
        {
            return false;
        }
        if(!ControlsCard(player, source))
        {
            return false;
        }
        if (board.GetController(target) != player)
        {
            return false;
        }
        if(!board.cardsInPlay.Contains(source) || !board.cardsInPlay.Contains(target))
        {
            return false;
        }
        int repairLevel = source.GetKeywordLevel(Keywords.Repair.name);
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
        if(status != GameStatus.active)
        {
            return false;
        }
        if(CurrentPhase != GamePhases.Main)
        {
            return false;
        }
        if(player == null || card == null)
        {
            return false;
        }
        if(activePlayer != player)
        {
            return false;
        }
        if(!ControlsCard(player, card))
        {
            return false;
        }
        if(!board.MigrateWithRunner(player, card, destination))
        {
            return false;
        }
        CheckWinCondition();
        return true;
    }
    public bool ResolveCombat()
    {
        if (!IsCombatReady())
        {
            return false;
        }
        PlayerState? defender = getNonActivePlayer();
        if(defender == null)
        {
            return false;
        }
        List<(CardInstance source, CardInstance target, int damage)> firstHit = combatResolver.ResolveFirstCombatHit(defender, combatState);
        combatResolver.ApplyPendingCombatDamage(firstHit, combatState);
        board.CollectCardsSentToTarpits();
        List<(CardInstance source, CardInstance target, int damage)> secondHit = combatResolver.ResolveSecondCombatHit(defender, combatState);
        combatResolver.ApplyPendingCombatDamage(secondHit, combatState);
        board.CollectCardsSentToTarpits();
        combatState.Step = CombatStep.None;
        CheckWinCondition();
        return true;
    }

}