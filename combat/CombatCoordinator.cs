public class CombatCoordinator
{
    private readonly GameInstance _game;
    private readonly DinosaurCombatDeclarationAbilityResolver _dinosaurCombatDeclarationAbilityResolver;

    public CombatCoordinator(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
        _dinosaurCombatDeclarationAbilityResolver = new DinosaurCombatDeclarationAbilityResolver(_game.Board);
    }
    private bool IsCombatReady()
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }

        if (_game.GetCurrentPhase != GameInstance.GamePhases.Combat)
        {
            return false;
        }
        if (_game.IsResponseWindowOpen() || _game.HasPendingEffects())
        {
            return false;
        }

        return _game.CombatState.Step == GameInstance.CombatStep.Damage;
    }
    public bool ResolveCombat()
    {
        if (!IsCombatReady())
        {
            return false;
        }
        PlayerState? defender = _game.GetNonActivePlayer();
        if (defender == null)
        {
            return false;
        }
        PlayerState? activePlayer = _game.GetActivePlayer();
        if (activePlayer == null)
        {
            return false;
        }
        int currentTurn = _game.GetTurnCount;
        List<(CardInstance source, CardInstance target, int damage)> firstHit = _game.CombatResolver.ResolveFirstCombatHit(defender, _game.CombatState);
        List<PendingEffect> combatTriggeredEffects = _game.CombatResolver.ApplyPendingCombatDamage(firstHit, _game.CombatState, currentTurn, activePlayer);
        _game.Board.CollectCardsSentToTarpits();
        List<(CardInstance source, CardInstance target, int damage)> secondHit = _game.CombatResolver.ResolveSecondCombatHit(defender, _game.CombatState);
        combatTriggeredEffects.AddRange(_game.CombatResolver.ApplyPendingCombatDamage(secondHit, _game.CombatState, currentTurn, activePlayer));
        _game.Board.CollectCardsSentToTarpits();
        _game.CombatState.Step = GameInstance.CombatStep.None;
        if (combatTriggeredEffects.Count > 0)
        {
            List<PendingEffect> orderedEffects = combatTriggeredEffects.OrderByDescending(effect => effect.Controller == activePlayer).ToList();
            if (!_game.AddTriggeredEffects(orderedEffects, queueBehindPendingChoice: true))
            {
                return false;
            }
        }
        _game.CheckWinCondition();
        return true;
    }
    public bool DeclareAttackers(PlayerState player, List<CardInstance> selectedAttackers, Dictionary<CardInstance, CardInstance>? devastateTarget = null, Dictionary<CardInstance, CardInstance>? grapplerTargets = null, Dictionary<CardInstance, CardInstance>? hunterTargets = null)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Combat || _game.CombatState.Step != GameInstance.CombatStep.DeclareAttackers)
        {
            return false;
        }
        if (_game.IsResponseWindowOpen() || _game.HasPendingEffects())
        {
            return false;
        }
        bool attackersDeclared = _game.CombatResolver.DeclareAttackers(player, selectedAttackers, _game.GetActivePlayer(), _game.CombatState, _game.GetTurnCount, devastateTarget, grapplerTargets, hunterTargets);
        if (!attackersDeclared)
        {
            return false;
        }
        List<PendingEffect> attackTriggers = _dinosaurCombatDeclarationAbilityResolver.CreateAttackDeclarationEffects(selectedAttackers);
        if (attackTriggers.Count > 0)
        {
            return _game.AddTriggeredEffects(attackTriggers);
        }
        PlayerState? defender = _game.GetNonActivePlayer();
        if (defender == null)
        {
            return false;
        }
        return _game.OpenResponseWindow(defender);
    }
    public bool DeclareBlocker(PlayerState defender, CardInstance attacker, CardInstance blocker, CardInstance? grapplerTarget = null, IReadOnlyList<CardInstance>? tenontosaurusSources = null, bool payForTrilobite = false)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Combat || _game.CombatState.Step != GameInstance.CombatStep.DeclareBlockers)
        {
            return false;
        }
        if (_game.IsResponseWindowOpen() || _game.HasPendingEffects())
        {
            return false;
        }
        if (attacker == null || blocker == null)
        {
            return false;
        }
        if (!_game.CombatState.Blockers.TryGetValue(attacker, out List<CardInstance>? assignedBlockers))
        {
            return false;
        }
        if (payForTrilobite && !_dinosaurCombatDeclarationAbilityResolver.CanUseTrilobiteBlockChoice(blocker, defender))
        {
            return false;
        }
        int currentTurn = _game.GetTurnCount;
        CardInstance[] selectedSources = tenontosaurusSources?.ToArray() ?? Array.Empty<CardInstance>();
        if (selectedSources.Length > 0)
        {
            HashSet<long> selectedSourceIDs = new HashSet<long>();
            foreach (CardInstance tenontosaurus in selectedSources)
            {
                if (tenontosaurus == null || !selectedSourceIDs.Add(tenontosaurus.GetInstanceID()) || !_dinosaurCombatDeclarationAbilityResolver.CanUseTenontosaurusForBlock(tenontosaurus, blocker, defender, currentTurn))
                {
                    return false;
                }
            }
        }
        bool isFirstBlocker = assignedBlockers.Count == 0;
        bool blockerDeclared = _game.CombatResolver.DeclareBlocker(defender, _game.GetNonActivePlayer(), _game.GetActivePlayer(), attacker, blocker, _game.CombatState, currentTurn, grapplerTarget);
        if (!blockerDeclared)
        {
            return false;
        }
        foreach (CardInstance tenontosaurus in selectedSources)
        {
            if (!tenontosaurus.TapForTenontosaurusAbility())
            {
                return false;
            }
        }
        List<PendingEffect> blockTriggers = _dinosaurCombatDeclarationAbilityResolver.CreateBlockDeclarationEffects(attacker, blocker, isFirstBlocker, _game.CombatState, currentTurn, selectedSources, payForTrilobite);
        _game.CombatState.PendingBlockDeclarationEffects.AddRange(blockTriggers);
        return true;
    }
    public bool FinishBlockerDeclaration()
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Combat || _game.CombatState.Step != GameInstance.CombatStep.DeclareBlockers)
        {
            return false;
        }
        if (_game.IsResponseWindowOpen() || _game.HasPendingEffects())
        {
            return false;
        }
        PlayerState? activePlayer = _game.GetActivePlayer();
        CombatState combatState = _game.CombatState;
        if (!_game.CombatResolver.CanFinishBlockerDeclaration(combatState, activePlayer, _game.GetTurnCount))
        {
            return false;
        }
        List<PendingEffect> blockTriggers = combatState.PendingBlockDeclarationEffects.OrderByDescending(effect => effect.Controller == activePlayer).ToList();
        if (blockTriggers.Count > 0)
        {
            if (!_game.AddTriggeredEffects(blockTriggers))
            {
                return false;
            }
        }
        else
        {
            if (activePlayer == null || !_game.OpenResponseWindow(activePlayer))
            {
                return false;
            }
        }
        combatState.PendingBlockDeclarationEffects.Clear();
        combatState.BeginDamageStep();
        return true;
    }
}
