internal class CombatCoordinator
{
    private readonly GameInstance _game;
    private readonly DinosaurCombatDeclarationAbilityResolver _dinosaurCombatDeclarationAbilityResolver;

    private enum HitStage
    {
        NotStarted,
        FirstHit,
        SecondHit,
        Finished
    }

    private HitStage _hitStage = HitStage.NotStarted;
    private List<PreparedCombatHit>? _preparedHits;
    private TailAutotomyChoiceState? _pendingTailChoice;
    private readonly List<PendingEffect> _combatTriggeredEffects = new();
    private readonly HashSet<(CardInstance Host, PlayerState Controller)> _declinedTailChoices = new();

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
        if (!IsCombatReady() || _pendingTailChoice != null)
        {
            return false;
        }

        PlayerState? defender = _game.GetNonActivePlayer();
        PlayerState? activePlayer = _game.GetActivePlayer();
        if (defender == null || activePlayer == null)
        {
            return false;
        }

        if (_hitStage == HitStage.NotStarted)
        {
            List<(CardInstance source, CardInstance target, int damage)> firstHit = _game.CombatResolver.ResolveFirstCombatHit(defender, _game.CombatState);
            _preparedHits = _game.CombatResolver.PrepareCombatDamage(firstHit, _game.CombatState);
            _hitStage = HitStage.FirstHit;
        }

        while (_hitStage == HitStage.FirstHit || _hitStage == HitStage.SecondHit)
        {
            if (_preparedHits == null)
            {
                return false;
            }

            if (OpenNextTailAutotomyChoice(activePlayer))
            {
                return true;
            }

            _combatTriggeredEffects.AddRange(_game.CombatResolver.ApplyPreparedCombatDamage(_preparedHits, _game.CombatState, _game.GetTurnCount, activePlayer));
            _game.Board.CollectCardsSentToTarpits();

            _preparedHits = null;
            _declinedTailChoices.Clear();

            if (_hitStage == HitStage.FirstHit)
            {
                List<(CardInstance source, CardInstance target, int damage)> secondHit = _game.CombatResolver.ResolveSecondCombatHit(defender, _game.CombatState);
                _preparedHits = _game.CombatResolver.PrepareCombatDamage(secondHit, _game.CombatState);
                _hitStage = HitStage.SecondHit;
                continue;
            }

            _hitStage = HitStage.Finished;
        }

        if (_hitStage != HitStage.Finished)
        {
            return false;
        }

        _combatTriggeredEffects.AddRange(_game.Board.TakeArchimylacrisEffects());
        if (_combatTriggeredEffects.Count > 0)
        {
            List<PendingEffect> orderedEffects = _combatTriggeredEffects.OrderByDescending(effect => effect.Controller == activePlayer).ToList();
            if (!_game.AddTriggeredEffects(orderedEffects, queueBehindPendingChoice: true))
            {
                return false;
            }
        }

        _game.CombatState.Step = GameInstance.CombatStep.None;
        _game.CheckWinCondition();

        _preparedHits = null;
        _pendingTailChoice = null;
        _combatTriggeredEffects.Clear();
        _declinedTailChoices.Clear();
        _hitStage = HitStage.NotStarted;

        return true;
    }
    private bool OpenNextTailAutotomyChoice(PlayerState activePlayer)
    {
        if (_preparedHits == null)
        {
            return false;
        }

        List<TailAutotomyOpportunity> opportunities = AdaptationCombatEffects.FindTailAutotomyOpportunities(_game.Board, _preparedHits);

        foreach (TailAutotomyOpportunity opportunity in opportunities.OrderByDescending(item => item.Controller == activePlayer))
        {
            if (_declinedTailChoices.Contains((opportunity.Host, opportunity.Controller)))
            {
                continue;
            }

            _pendingTailChoice = new TailAutotomyChoiceState(opportunity, _preparedHits);
            return true;
        }

        return false;
    }
    public PendingCardChoice? GetPendingTailAutotomyChoice(PlayerState player)
    {
        if (_pendingTailChoice == null || _pendingTailChoice.Controller != player)
        {
            return null;
        }

        return _pendingTailChoice.Choice;
    }
    public bool SubmitTailAutotomyChoice(PlayerState player, CardInstance? selectedCard)
    {
        if (_pendingTailChoice == null || player != _pendingTailChoice.Controller)
        {
            return false;
        }

        TailAutotomyChoiceState choice = _pendingTailChoice;
        if (!choice.Submit(_game.Board, player, selectedCard))
        {
            return false;
        }

        if (selectedCard == null)
        {
            _declinedTailChoices.Add((choice.Host, choice.Controller));
        }

        _pendingTailChoice = null;
        return ResolveCombat();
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
        _game.RecordDeclaredAttackBiomes(selectedAttackers);
        List<PendingEffect> attackTriggers = _dinosaurCombatDeclarationAbilityResolver.CreateAttackDeclarationEffects(selectedAttackers);
        attackTriggers.AddRange(AdaptationCombatEffects.CreateAttackDeclarationEffects(_game.Board, _game.CombatState, selectedAttackers, _game.GetTurnCount));
        foreach (CardInstance attacker in selectedAttackers)
        {
            attackTriggers.AddRange(_game.TriggeredAbilities.CreateMazothairosActionEffects(attacker));
        }
        attackTriggers.AddRange(_game.Board.TakeArchimylacrisEffects());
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
    private bool CanEditProposedBlocks(PlayerState defender)
    {
        return defender != null &&
               _game.GetCurrentGameStatus == GameInstance.GameStatus.active &&
               _game.GetCurrentPhase == GameInstance.GamePhases.Combat &&
               _game.CombatState.Step == GameInstance.CombatStep.DeclareBlockers &&
               !_game.IsResponseWindowOpen() &&
               !_game.HasPendingEffects() &&
               _game.GetNonActivePlayer() == defender &&
               _game.CombatState.Blockers.Values.All(blockers => blockers.Count == 0);
    }
    public bool ProposeBlock(PlayerState defender, CardInstance attacker, CardInstance blocker, CardInstance? grapplerTarget = null, IReadOnlyList<CardInstance>? tenontosaurusSources = null, bool payForTrilobite = false)
    {
        if (!CanEditProposedBlocks(defender) ||
            attacker == null ||
            blocker == null ||
            !_game.CombatState.Attackers.Contains(attacker) ||
            _game.Board.GetController(blocker) != defender ||
            !_game.CombatResolver.CanBlock(blocker, attacker, _game.GetActivePlayer(), _game.GetTurnCount))
        {
            return false;
        }

        List<ProposedBlock> proposals = _game.CombatState.ProposedBlocks;
        if (proposals.Any(choice => choice.Blocker == blocker))
        {
            return false;
        }

        if (proposals.Any(choice => choice.Attacker == attacker) && !attacker.HasKeyword(Keywords.Fearsome.Name))
        {
            return false;
        }

        proposals.Add(new ProposedBlock(attacker, blocker, grapplerTarget, tenontosaurusSources?.ToArray() ?? Array.Empty<CardInstance>(), payForTrilobite));
        return true;
    }
    public bool ClearProposedBlocks(PlayerState defender)
    {
        if (!CanEditProposedBlocks(defender))
        {
            return false;
        }

        _game.CombatState.ProposedBlocks.Clear();
        return true;
    }
    public bool CanCommitProposedBlocks(PlayerState defender, IReadOnlyList<ProposedBlock> proposals)
    {
        if (defender == null || proposals == null ||
            _game.GetCurrentGameStatus != GameInstance.GameStatus.active ||
            _game.GetCurrentPhase != GameInstance.GamePhases.Combat ||
            _game.CombatState.Step != GameInstance.CombatStep.DeclareBlockers ||
            _game.IsResponseWindowOpen() ||
            _game.HasPendingEffects() ||
            _game.GetNonActivePlayer() != defender)
        {
            return false;
        }

        if (!_game.CombatResolver.CanFinishProposedBlocks(defender, _game.GetActivePlayer(), _game.CombatState, proposals, _game.GetTurnCount))
        {
            return false;
        }

        HashSet<CardInstance> proposedBlockers = new();
        foreach (ProposedBlock proposal in proposals)
        {
            proposedBlockers.Add(proposal.Blocker);
        }

        HashSet<CardInstance> corrosiveHosts = new HashSet<CardInstance>();
        foreach (ProposedBlock proposal in proposals)
        {
            if (proposal.Attacker.HasKeyword(Keywords.CorrosiveSpit.Name))
            {
                corrosiveHosts.Add(proposal.Blocker);
            }

            if (proposal.Blocker.HasKeyword(Keywords.CorrosiveSpit.Name))
            {
                corrosiveHosts.Add(proposal.Attacker);
            }
        }

        foreach (CardInstance host in corrosiveHosts)
        {
            if (!_game.Board.CanDestroyAttachedAdaptations(host))
            {
                return false;
            }
        }

        HashSet<CardInstance> usedTenontosaurusSources = new();
        int trilobitePayments = 0;
        foreach (ProposedBlock proposal in proposals)
        {
            if (proposal.GrapplerTarget != null && !_game.Board.CanGrapple(proposal.Blocker, proposal.GrapplerTarget))
            {
                return false;
            }

            if (proposal.TenontosaurusSources == null)
            {
                return false;
            }

            foreach (CardInstance source in proposal.TenontosaurusSources)
            {
                if (source == null ||
                    proposedBlockers.Contains(source) ||
                    !usedTenontosaurusSources.Add(source) ||
                    !_dinosaurCombatDeclarationAbilityResolver.CanUseTenontosaurusForBlock(source, proposal.Blocker, defender, _game.GetTurnCount))
                {
                    return false;
                }
            }

            if (proposal.PayForTrilobite)
            {
                if (!_dinosaurCombatDeclarationAbilityResolver.CanUseTrilobiteBlockChoice(proposal.Blocker, defender))
                {
                    return false;
                }

                trilobitePayments++;
            }
        }

        return defender.GetCurrentBiomass() >= trilobitePayments;
    }
    public bool CommitProposedBlocks(PlayerState defender)
    {
        if (!CanEditProposedBlocks(defender))
        {
            return false;
        }

        ProposedBlock[] proposals = _game.CombatState.ProposedBlocks.ToArray();
        if (!CanCommitProposedBlocks(defender, proposals))
        {
            return false;
        }

        foreach (ProposedBlock proposal in proposals)
        {
            if (!DeclareBlocker(defender, proposal.Attacker, proposal.Blocker, proposal.GrapplerTarget, proposal.TenontosaurusSources, proposal.PayForTrilobite, deferCorrosiveSpit: true))
            {
                return false;
            }
        }

        foreach (ProposedBlock proposal in proposals)
        {
            if (!_game.CombatResolver.ResolveCorrosiveSpit(proposal.Attacker, proposal.Blocker))
            {
                return false;
            }
        }

        if (!FinishBlockerDeclaration())
        {
            return false;
        }

        _game.CombatState.ProposedBlocks.Clear();
        return true;
    }
    internal bool DeclareBlocker(PlayerState defender, CardInstance attacker, CardInstance blocker, CardInstance? grapplerTarget = null, IReadOnlyList<CardInstance>? tenontosaurusSources = null, bool payForTrilobite = false)
    {
        return DeclareBlocker(defender, attacker, blocker, grapplerTarget, tenontosaurusSources, payForTrilobite, false);
    }
    private bool DeclareBlocker(PlayerState defender, CardInstance attacker, CardInstance blocker, CardInstance? grapplerTarget, IReadOnlyList<CardInstance>? tenontosaurusSources, bool payForTrilobite, bool deferCorrosiveSpit)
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
        IReadOnlyList<CardInstance> broodRaiders = AdaptationCombatEffects.CaptureBroodRaiders(attacker, blocker);
        bool blockerDeclared = _game.CombatResolver.DeclareBlocker(defender, _game.GetNonActivePlayer(), _game.GetActivePlayer(), attacker, blocker, _game.CombatState, currentTurn, grapplerTarget, deferCorrosiveSpit);
        if (!blockerDeclared)
        {
            return false;
        }
        foreach (CardInstance tenontosaurus in selectedSources)
        {
            if (!tenontosaurus.TapForTenontosaurusAbility(currentTurn))
            {
                return false;
            }
        }
        List<PendingEffect> blockTriggers = _dinosaurCombatDeclarationAbilityResolver.CreateBlockDeclarationEffects(attacker, blocker, isFirstBlocker, _game.CombatState, currentTurn, selectedSources, payForTrilobite);
        _game.CombatState.PendingBlockDeclarationEffects.AddRange(blockTriggers);
        List<PendingEffect> broodRaiderTriggers = AdaptationCombatEffects.CreateBroodRaiderEffects(_game.Board, _game.CombatState, attacker, defender, broodRaiders);
        _game.CombatState.PendingBlockDeclarationEffects.AddRange(broodRaiderTriggers);
        return true;
    }
    internal bool FinishBlockerDeclaration()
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
        List<PendingEffect> blockTriggers = combatState.PendingBlockDeclarationEffects
            .Concat(AdaptationCombatEffects.CreateAlarmCallEffects(_game.Board, combatState, _game.GetTurnCount))
            .Concat(AdaptationCombatEffects.CreatePseudopulexTransferEffects(_game.Board, combatState))
            .OrderByDescending(effect => effect.Controller == activePlayer)
            .ToList();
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
