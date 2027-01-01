internal sealed record PreparedCombatHit(CardInstance Source, CardInstance Target, int Damage, PlayerState? SourceController, PlayerState? TargetController, int LockingJawsCount);

public class CombatResolver
{
    private const string ShunosaurusAbilityKey = "shunosaurus-effect";
    private readonly BoardState _board;
    private readonly CombatTriggeredAbilityResolver _combatTriggeredAbilities;
    private readonly DinosaurCombatDamageCalculator _dinosaurCombatDamageCalculator;
    private readonly DinosaurCombatRules _dinosaurCombatRules;
    public CombatResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        this._board = board;
        _dinosaurCombatRules = new DinosaurCombatRules(_board);
        _dinosaurCombatDamageCalculator = new DinosaurCombatDamageCalculator(_board);
        this._combatTriggeredAbilities = new CombatTriggeredAbilityResolver(_board);
    }
    public bool CanAttack(CardInstance attacker, int currentTurn)
    {
        if (attacker == null)
        {
            return false;
        }
        if (IsIceAgeCombatRestricted(attacker))
        {
            return false;
        }
        if (_board.IsBeached(attacker))
        {
            return false;
        }
        if (IsMonsoonActive() && attacker.HasTrait(Traits.Flying) && !attacker.HasTrait(Traits.Endotherm))
        {
            return false;
        }
        if (!attacker.CanActOnTurn(currentTurn))
        {
            return false;
        }
        if (!attacker.CanAttackOnTurn(currentTurn))
        {
            return false;
        }
        bool isColdRestricted = attacker.HasTrait(Traits.Ectotherm) && _board.GetBiomeTemperature(attacker.GetCurrentBiome())  == BiomeTemperature.Cold;
        bool ignoresCold = attacker.HasTrait(Traits.Endotherm);
        if(isColdRestricted && !ignoresCold)
        {
            return false;
        }
        return true;
    }
    private bool AllFrenziedAttackersAreIncluded(PlayerState player, List<CardInstance> selectedAttackers, int currentTurn)
    {
        foreach(CardInstance card in _board.GetCardsControlledBy(player))
        {
            if (!card.HasKeyword(Keywords.Frenzied.Name))
            {
                continue;
            }
            if(card.IsTapped() || !CanAttack(card, currentTurn))
            {
                continue;
            }
            if (!selectedAttackers.Contains(card))
            {
                return false;
            }
        }
        return true;
    }
    public bool CanBlock(CardInstance blocker, CardInstance attacker, PlayerState? activePlayer, int currentTurn)
    {
        if (blocker == null || attacker == null || activePlayer == null)
        {
            return false;
        }
        if (IsIceAgeCombatRestricted(blocker) || IsIceAgeCombatRestricted(attacker))
        {
            return false;
        }
        if (!blocker.CanBlockOnTurn(currentTurn))
        {
            return false;
        }
        if (!CanPassBasicBlockingChecks(blocker, attacker, activePlayer))
        {
            return false;
        }
        if (!CanPassFlyingRestriction(blocker, attacker))
        {
            return false;
        }
        if (!CanPassAquaticRestriction(blocker, attacker))
        {
            return false;
        }
        if (!CanPassApexRestriction(blocker, attacker))
        {
            return false;
        }
        return true;
    }
    private static bool IsLandBiome(BiomeType biome)
    {
        return biome == BiomeType.Tundra || biome == BiomeType.Plains || biome == BiomeType.Scorched_Earth;
    }
    private bool IsCrossBiomeBlock(CardInstance blocker, CardInstance attacker)
    {
        return GetCombatBiome(blocker) != GetCombatBiome(attacker);
    }
    private bool CanUseLandBridges(CardInstance blocker, CardInstance attacker)
    {
        if (!_board.HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.LandBridgesAbilityKey))
        {
            return false;
        }

        BiomeType blockerBiome = blocker.GetCurrentBiome();
        BiomeType attackerBiome = attacker.GetCurrentBiome();
        return blocker.GetCurrentSize() >= 3 && IsLandBiome(blockerBiome) && IsLandBiome(attackerBiome) && Biome.AreAdjacent(blockerBiome, attackerBiome);
    }
    private bool CanPassBasicBlockingChecks(CardInstance blocker, CardInstance attacker, PlayerState? activePlayer)
    {
        if(activePlayer == null)
        {
            return false;
        }
        if(!_board.IsCardInPlay(blocker) ||!_board.IsCardInPlay(attacker))
        {
            return false;
        }
        if (blocker.IsTapped())
        {
            return false;
        }
        if(_board.GetController(attacker) != activePlayer)
        {
            return false;
        }
        if(_board.GetController(blocker) == activePlayer)
        {
            return false;
        }
        if (IsCrossBiomeBlock(blocker, attacker) && !CanUseLandBridges(blocker, attacker))
        {
            return false;
        }
        return true;
    }
    private bool CanPassFlyingRestriction(CardInstance blocker, CardInstance attacker)
    {
        if (_board.IsBeached(blocker) && attacker.HasTrait(Traits.Flying))
        {
            return false;
        }
        if (!attacker.HasTrait(Traits.Flying))
        {
            return true;
        }
        if (blocker.HasTrait(Traits.Flying))
        {
            return true;
        }
        if (blocker.HasKeyword(Keywords.Reach.Name))
        {
            return true;
        }
        if (_dinosaurCombatRules.HasOxalaiaReach(blocker))
        {
            return true;
        }
        return false;
    }
    private bool CanPassAquaticRestriction(CardInstance blocker, CardInstance attacker)
    {
        BiomeType attackerBiome = GetCombatBiome(attacker);
        BiomeEnvironment attackerEnvironment = _board.GetBiomeEnvironment(attackerBiome);
        if(!attackerEnvironment.AppliesAquaticCombatRestrictions)
        {
            return true;
        }
        bool attackerIsAquatic = attacker.HasTrait(Traits.Aquatic);
        bool blockerIsAquatic = blocker.HasTrait(Traits.Aquatic);
        if(attackerIsAquatic == blockerIsAquatic)
        {
            return true;
        }
        if(attacker.HasKeyword(Keywords.Amphibious.Name) || blocker.HasKeyword(Keywords.Amphibious.Name))
        {
            return true;
        }
        if (attackerIsAquatic &&
            attackerBiome == BiomeType.Wetlands &&
            AdaptationPassiveEffects.CountAttachedAbilityKey(blocker, "webbed-feet-effect") > 0)
        {
            return true;
        }
        return false;
    }
    private bool CanPassApexRestriction(CardInstance blocker, CardInstance attacker)
    {
        if (!attacker.HasKeyword(Keywords.Apex.Name))
        {
            return true;
        }
        if (_dinosaurCombatRules.IgnoresApexWhileBlocking(blocker))
        {
            return true;
        }
        int bracedStanceCount = AdaptationPassiveEffects.CountAttachedAbilityKey(blocker, "braced-stance-effect");
        int sizeForApexBlocking = blocker.GetCurrentSize() + (2 * bracedStanceCount);
        return sizeForApexBlocking >= attacker.GetCurrentSize();
    }
    private bool IsInPlay(CardInstance card)
    {
        return _board.IsCardInPlay(card);
    }
    private bool IsActiveBlockerForAttacker(CardInstance blocker, CardInstance attacker, CombatState combatState)
    {
        if (combatState.IsRemovedFromCombat(blocker))
        {
            return false;
        }
        if (!IsInPlay(blocker))
        {
            return false;
        }
        if (combatState.CombatBiomes.TryGetValue(blocker, out BiomeType declaredBiome) &&
            blocker.GetCurrentBiome() != declaredBiome)
        {
            return false;
        }
        if (IsCrossBiomeBlock(blocker, attacker) && !combatState.LandBridgeBlockers.Contains(blocker))
        {
            return false;
        }
        if (_board.IsBeached(blocker) && attacker.HasTrait(Traits.Flying))
        {
            return false;
        }
        return true;
    }
    public void UpdateBeachedCombatRemoval(CombatState combatState)
    {
        ArgumentNullException.ThrowIfNull(combatState);
        foreach (CardInstance attacker in combatState.Attackers)
        {
            if (_board.IsBeached(attacker))
            {
                combatState.MarkRemovedFromCombat(attacker);
            }
            if (!attacker.HasTrait(Traits.Flying))
            {
                continue;
            }
            if (!combatState.Blockers.TryGetValue(attacker, out List<CardInstance>? blockers))
            {
                continue;
            }
            foreach (CardInstance blocker in blockers)
            {
                if (_board.IsBeached(blocker))
                {
                    combatState.MarkRemovedFromCombat(blocker);
                }
            }
        }
    }
    private bool IsAlreadyChosenByAnotherHunter(CardInstance candidate, CardInstance hunter, Dictionary<CardInstance, CardInstance>? hunterTargets)
    {
        if (hunterTargets == null)
        {
            return false;
        }
        foreach (KeyValuePair<CardInstance, CardInstance> choice in hunterTargets)
        {
            if (choice.Key != hunter && choice.Value == candidate)
            {
                return true;
            }
        }
        return false;
    }
    private bool HasAvailableRequiredHunterTarget(CardInstance hunter, PlayerState activePlayer, int currentTurn, Dictionary<CardInstance, CardInstance>? hunterTargets)
    {
        foreach (CardInstance candidate in _board.CardsInPlay)
        {
            if (!_dinosaurCombatRules.RequiresHunterChoice(candidate))
            {
                continue;
            }
            if (!CanBlock(candidate, hunter, activePlayer, currentTurn))
            {
                continue;
            }
            if (_dinosaurCombatRules.IsProtectedFromHasteOrProwler(hunter, candidate))
            {
                continue;
            }
            if (IsAlreadyChosenByAnotherHunter(candidate, hunter, hunterTargets))
            {
                continue;
            }
            return true;
        }
        return false;
    }
    private bool AllRequiredHunterChoicesAreMade(List<CardInstance> selectedAttackers, PlayerState activePlayer, int currentTurn, Dictionary<CardInstance, CardInstance>? hunterTargets)
    {
        foreach (CardInstance attacker in selectedAttackers)
        {
            if (attacker == null || !attacker.HasKeyword(Keywords.Hunter.Name))
            {
                continue;
            }
            if (!HasAvailableRequiredHunterTarget(attacker, activePlayer, currentTurn, hunterTargets))
            {
                continue;
            }
            if (hunterTargets == null || !hunterTargets.TryGetValue(attacker, out CardInstance? selectedTarget))
            {
                return false;
            }
            if (!_dinosaurCombatRules.RequiresHunterChoice(selectedTarget))
            {
                return false;
            }
        }
        return true;
    }
    public bool DeclareAttackers(PlayerState player, List<CardInstance> selectedAttackers, PlayerState? activePlayer, CombatState combatState, int currentTurn, Dictionary<CardInstance, CardInstance>? devestateTargets = null, Dictionary<CardInstance, CardInstance>? grapplerTargets = null, Dictionary<CardInstance, CardInstance>? hunterTargets = null)
    {
        if(player == null || selectedAttackers == null || activePlayer == null)
        {
            return false;
        }
        if(activePlayer != player)
        {
            return false;
        }
        if(selectedAttackers.Distinct().Count() != selectedAttackers.Count)
        {
            return false;
        }
        if(hunterTargets != null)
        {
            foreach(KeyValuePair<CardInstance, CardInstance> hunterChoice in hunterTargets)
            {
                CardInstance hunter = hunterChoice.Key;
                CardInstance target = hunterChoice.Value;
                if(hunter == null || target == null)
                {
                    return false;
                }
                if (!selectedAttackers.Contains(hunter))
                {
                    return false;
                }
                if (!hunter.HasKeyword(Keywords.Hunter.Name))
                {
                    return false;
                }
                if(!CanBlock(target, hunter, activePlayer, currentTurn))
                {
                    return false;
                }
                if (_dinosaurCombatRules.IsProtectedFromHasteOrProwler(hunter, target))
                {
                    return false;
                }
                if(hunterTargets.Values.Count(existingTarget => existingTarget == target) > 1)
                {
                    return false;
                }
            }
        }
        if (!AllRequiredHunterChoicesAreMade(selectedAttackers, activePlayer, currentTurn, hunterTargets))
        {
            return false;
        }
        if (grapplerTargets != null)
        {
            foreach (KeyValuePair<CardInstance, CardInstance> choice in grapplerTargets)
            {
                if (choice.Key == null || choice.Value == null)
                {
                    return false;
                }
                if (!selectedAttackers.Contains(choice.Key))
                {
                    return false;
                }
                if (!_board.CanGrapple(choice.Key, choice.Value))
                {
                    return false;
                }
            }
        }
        if(!AllFrenziedAttackersAreIncluded(player, selectedAttackers, currentTurn))
        {
            return false;
        }
        foreach(CardInstance attacker in selectedAttackers)
        {
            if(attacker is null)
            {
                return false;
            }
            if (!_board.IsCardInPlay(attacker))
            {
                return false;
            }
            if(_board.GetController(attacker) != player)
            {
                return false;
            }
            if (attacker.IsTapped())
            {
                return false;
            }
            if (!CanAttack(attacker, currentTurn))
            {
                return false;
            }
        }
        foreach(CardInstance attacker in selectedAttackers)
        {
            if (!attacker.MarkAttackedThisTurn())
            {
                return false;
            }
            attacker.BreakCamo();
            attacker.TapCard();
            combatState.Attackers.Add(attacker);
            combatState.Blockers[attacker] = new List<CardInstance>();
            if(attacker.HasKeyword(Keywords.Devastate.Name) && devestateTargets != null && devestateTargets.TryGetValue(attacker, out CardInstance? target))
            {
                _board.ResolveDevastate(attacker, target);
            }
            if(attacker.HasKeyword(Keywords.Grappler.Name) && grapplerTargets != null && grapplerTargets.TryGetValue(attacker, out CardInstance? grapperTarget))
            {
                _board.ResolveGrappler(attacker, grapperTarget, currentTurn);
            }
            if(attacker.HasKeyword(Keywords.Hunter.Name) && hunterTargets != null && hunterTargets.TryGetValue(attacker, out CardInstance? hunterTarget))
            {
                combatState.HunterTargets[attacker] = hunterTarget;
            }
        }
        combatState.BeginBlockerDeclaration();
        return true;
    }
// Compatibility overload for callers that do not track turn state.
// Direct resolver calls are treated as occurring on turn 1.
    public bool DeclareAttackers(PlayerState player, List<CardInstance> selectedAttackers, PlayerState? activePlayer, CombatState combatState, Dictionary<CardInstance, CardInstance>? devestateTargets = null, Dictionary<CardInstance, CardInstance>? grapplerTargets = null)
    {
        return DeclareAttackers(player, selectedAttackers, activePlayer, combatState, 1, devestateTargets, grapplerTargets, null);
    }
    internal bool DeclareBlocker(PlayerState defender, PlayerState? nonActivePlayer, PlayerState? activePlayer, CardInstance attacker, CardInstance blocker, CombatState combatState, int currentTurn, CardInstance? grapplerTarget = null)
    {
        return DeclareBlocker(defender, nonActivePlayer, activePlayer, attacker, blocker, combatState, currentTurn, grapplerTarget, false);
    }
    internal bool DeclareBlocker(PlayerState defender, PlayerState? nonActivePlayer, PlayerState? activePlayer, CardInstance attacker, CardInstance blocker, CombatState combatState, int currentTurn, CardInstance? grapplerTarget, bool deferCorrosiveSpit)
    {
        if(defender == null || nonActivePlayer == null || attacker == null || blocker == null)
        {
            return false;
        }
        if(defender != nonActivePlayer)
        {
            return false;
        }
        if (!combatState.Attackers.Contains(attacker))
        {
            return false;
        }
        if(_board.GetController(blocker) != defender)
        {
            return false;
        }
        if(!CanBlock(blocker, attacker, activePlayer, currentTurn))
        {
            return false;
        }
        bool usesLandBridge = IsCrossBiomeBlock(blocker, attacker);
        if (usesLandBridge && combatState.LandBridgeBlockers.Count > 0)
        {
            return false;
        }
        if(combatState.Blockers.Values.Any(existingBlockers => existingBlockers.Contains(blocker)))
        {
            return false;
        }
        if(combatState.Blockers[attacker].Count >= 1 && !attacker.HasKeyword(Keywords.Fearsome.Name))
        {
            return false;
        }
        if (grapplerTarget != null && !_board.CanGrapple(blocker, grapplerTarget))
        {
            return false;
        }
        if (!deferCorrosiveSpit && !ResolveCorrosiveSpit(attacker, blocker))
        {
            return false;
        }
        blocker.BreakCamo();
        combatState.Blockers[attacker].Add(blocker);
        if (usesLandBridge)
        {
            combatState.LandBridgeBlockers.Add(blocker);
        }
        blocker.TapCard();
        if(blocker.HasKeyword(Keywords.Grappler.Name) && grapplerTarget != null)
        {
            _board.ResolveGrappler(blocker, grapplerTarget, currentTurn);
        }
        return true;
    }
    private bool HunterRequirementIsSatisfied(CardInstance attacker, List<CardInstance> blockers, CombatState combatState, PlayerState activePlayer, int currentTurn)
    {
        if(!combatState.HunterTargets.TryGetValue(attacker, out CardInstance? hunterTarget))
        {
            return true;
        }

        // if target no longer legal blocker, hunter doesnt force
        if (!CanBlock(hunterTarget, attacker, activePlayer, currentTurn) || _dinosaurCombatRules.IsProtectedFromHasteOrProwler(attacker, hunterTarget))
        {
            return true;
        }
        //Fearsome needs two blockers before hunter cna force its target to be one of them
        if(attacker.HasKeyword(Keywords.Fearsome.Name) && blockers.Count < 2)
        {
            return true;
        }
        return blockers.Contains(hunterTarget);
    }
    internal bool FinishBlockerDeclaration(CombatState combatState, PlayerState? activePlayer, int currentTurn)
    {
        if(!CanFinishBlockerDeclaration(combatState, activePlayer, currentTurn))
        {
            return false;
        }
        combatState.BeginDamageStep();
        return true;
    }
    internal bool CanFinishBlockerDeclaration(CombatState combatState, PlayerState? activePlayer, int currentTurn)
    {
        if(combatState == null || activePlayer == null || currentTurn < 0)
        {
            return false;
        }
        foreach(CardInstance attacker in combatState.Attackers)
        {
            if(!combatState.Blockers.TryGetValue(attacker, out List<CardInstance>? blockers))
            {
                return false;
            }
            if (!HasEnoughBlockersForFearsome(attacker, blockers))
            {
                return false;
            }
            if(!HunterRequirementIsSatisfied(attacker, blockers, combatState, activePlayer, currentTurn))
            {
                return false;
            }
        }
        return true;
    }
    public bool CanFinishProposedBlocks(PlayerState defender, PlayerState? activePlayer, CombatState combatState, IReadOnlyList<ProposedBlock> proposals, int currentTurn)
    {
        if (defender == null || activePlayer == null || combatState == null || proposals == null)
        {
            return false;
        }

        Dictionary<CardInstance, List<CardInstance>> blockersByAttacker = new();
        foreach (CardInstance attacker in combatState.Attackers)
        {
            blockersByAttacker.Add(attacker, new List<CardInstance>());
        }

        HashSet<CardInstance> usedBlockers = new();
        int landBridgeBlockCount = combatState.LandBridgeBlockers.Count;
        foreach (ProposedBlock proposal in proposals)
        {
            if (proposal == null ||
                proposal.Attacker == null ||
                proposal.Blocker == null ||
                !blockersByAttacker.TryGetValue(proposal.Attacker, out List<CardInstance>? blockers) ||
                !usedBlockers.Add(proposal.Blocker) ||
                _board.GetController(proposal.Blocker) != defender ||
                !CanBlock(proposal.Blocker, proposal.Attacker, activePlayer, currentTurn))
            {
                return false;
            }

            if (blockers.Count > 0 && !proposal.Attacker.HasKeyword(Keywords.Fearsome.Name))
            {
                return false;
            }

            if (IsCrossBiomeBlock(proposal.Blocker, proposal.Attacker))
            {
                landBridgeBlockCount++;
                if (landBridgeBlockCount > 1)
                {
                    return false;
                }
            }

            blockers.Add(proposal.Blocker);
        }

        foreach (CardInstance attacker in combatState.Attackers)
        {
            List<CardInstance> blockers = blockersByAttacker[attacker];
            if (!HasEnoughBlockersForFearsome(attacker, blockers) ||
                !HunterRequirementIsSatisfied(attacker, blockers, combatState, activePlayer, currentTurn))
            {
                return false;
            }
        }

        return true;
    }
    private bool HasEnoughBlockersForFearsome(CardInstance attacker, List<CardInstance> blockers)
    {
        if (!attacker.HasKeyword(Keywords.Fearsome.Name))
        {
            return true;
        }
        // Leaving a Fearsome attacker unblocked is legal.
        if (blockers.Count == 0 || blockers.Count >= 2)
        {
            return true;
        }
        return _dinosaurCombatRules.CanBlockFearsomeAlone(blockers[0]);
    }
    public void ResolveUnblockedAttack(PlayerState defender, CardInstance attacker)
    {
        ResolveCombatPuncture(attacker);
        defender.TakeDamage(_dinosaurCombatDamageCalculator.GetAttackingAttack(attacker));
    }
    public void ResolveStampedeDamage(PlayerState defender, CardInstance attacker, int remainingAttack, List<CardInstance> blockers, CombatState combatState)
    {
        if (!attacker.HasKeyword(Keywords.Stampede.Name) || remainingAttack <= 0)
        {
            return;
        }
        if (_dinosaurCombatRules.PreventsStampedeDamage(attacker, blockers, combatState))
        {
            return;
        }
        defender.TakeDamage(remainingAttack);
    }
    private void ApplyCrushToBlockers(CardInstance attacker, List<CardInstance> assignedBlockers)
    {
        int crushLevel = attacker.GetKeywordLevel(Keywords.Crush.Name);
        if(crushLevel <= 0)
        {
            return;
        }
        foreach(CardInstance blocker in assignedBlockers)
        {
            blocker.ApplyArmorDamage(crushLevel);
        }
    }
    private void ApplyCounterattackCrush(CardInstance attacker, List<CardInstance> blockers)
    {
        foreach (CardInstance blocker in blockers)
        {
            if (!blocker.GetCurrentAbilityKeys().Contains(ShunosaurusAbilityKey, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }
            int crushLevel = blocker.GetKeywordLevel(Keywords.Crush.Name);
            if (crushLevel <= 0)
            {
                continue;
            }
            attacker.ApplyArmorDamage(crushLevel);
        }
    }
    private void LockDamageAssignments(CardInstance attacker, CardInstance blocker, int damageToBlocker, int damageToAttacker, CombatState combatState)
    {
        if(!combatState.LockedDamageAssignments.TryGetValue(attacker, out List<CombatDamageAssignment>? assignments))
        {
            assignments = new List<CombatDamageAssignment>();
            combatState.LockedDamageAssignments[attacker] = assignments;
        }
        assignments.Add(new CombatDamageAssignment(attacker, blocker, damageToBlocker));
        assignments.Add(new CombatDamageAssignment(blocker, attacker, damageToAttacker));
    }
    private int AssignAttackDamageToBlocker(CardInstance attacker, CardInstance blocker, bool hasPuncture, ref int remainingAttack, CombatState combatState)
    {
        int damageBonus = _dinosaurCombatDamageCalculator.GetCombatDamageBonus(attacker, blocker, true, combatState);
        int blockerDefense = _dinosaurCombatDamageCalculator.GetDefenseForCombatDamage(attacker, blocker, true);
        int requiredAttack = blocker.GetCurrentHealth();
        if (!hasPuncture)
        {
            requiredAttack += blockerDefense;
        }
        requiredAttack = Math.Max(0, requiredAttack - damageBonus);
        int assignedAttack = Math.Min(remainingAttack, requiredAttack);
        int damageToBlocker = assignedAttack + damageBonus;
        if (!hasPuncture)
        {
            damageToBlocker -= blockerDefense;
        }
        remainingAttack -= assignedAttack;
        return Math.Max(0, damageToBlocker);
    }
    private int GetBlockerDamage(CardInstance blocker, CardInstance attacker, CombatState combatState)
    {
        int damageBonus = _dinosaurCombatDamageCalculator.GetCombatDamageBonus(blocker, attacker, false, combatState);
        int blockerAttack = _dinosaurCombatDamageCalculator.GetCombatAttackAgainst(blocker, attacker);

        int attackerDefense = _dinosaurCombatDamageCalculator.GetDefenseForCombatDamage(blocker, attacker, false);
        if (blocker.HasKeyword(Keywords.Puncture.Name))
        {
            attackerDefense = 0;
        }

        return Math.Max(0, blockerAttack + damageBonus - attackerDefense);
    }
    public void ResolveDamageAgainstBlocker(CardInstance attacker, CardInstance blocker, bool hasPuncture, ref int remainingAttack, List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        int damageToBlocker = AssignAttackDamageToBlocker(attacker, blocker, hasPuncture, ref remainingAttack, combatState);
        int damageToAttacker = GetBlockerDamage(blocker, attacker, combatState);
        LockDamageAssignments(attacker, blocker, damageToBlocker, damageToAttacker, combatState);
        pendingDamage.Add((attacker, blocker, GetDoubleStrikeHitDamage(damageToBlocker, HasDoubleStrike(attacker), false)));
        pendingDamage.Add((blocker, attacker, GetDoubleStrikeHitDamage(damageToAttacker, HasDoubleStrike(blocker), false)));
    }
    public void ResolveBlockedAttack(PlayerState defender, CardInstance attacker, List<CardInstance> assignedBlockers, List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        if(attacker.IsInTarpits())
        {
            return;
        }
        int remainingAttack = _dinosaurCombatDamageCalculator.GetCombatAttackAgainstBlockers(attacker, assignedBlockers);
        bool hasPuncture = ResolveCombatPuncture(attacker);
        if (hasPuncture)
        {
            combatState.PunctureAttackers.Add(attacker);
        }
        ApplyCrushToBlockers(attacker, assignedBlockers);
        foreach(CardInstance blocker in assignedBlockers)
        {
            ResolveDamageAgainstBlocker(attacker, blocker, hasPuncture, ref remainingAttack, pendingDamage, combatState);
        }
        ResolveStampedeDamage(defender, attacker, remainingAttack, assignedBlockers, combatState);
    }
    private void ResolveDoubleStrikeStampedeHit(PlayerState defender, CardInstance attacker, List<CardInstance> assignedBlockers, bool secondHit, List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        if (!IsInPlay(attacker))
        {
            return;
        }
        int attack = _dinosaurCombatDamageCalculator.GetCombatAttackAgainstBlockers(attacker, assignedBlockers);
        int hitAttack;
        if (secondHit)
        {
            hitAttack = attack / 2;
        }
        else
        {
            hitAttack = (attack + 1) / 2;
        }
        int remainingAttack = hitAttack;
        bool hasPuncture;
        if (secondHit)
        {
            hasPuncture = attacker.HasKeyword(Keywords.Puncture.Name) || combatState.PunctureAttackers.Contains(attacker);
        }
        else
        {
            hasPuncture = ResolveCombatPuncture(attacker);
            if (hasPuncture)
            {
                combatState.PunctureAttackers.Add(attacker);
            }
        }
        foreach (CardInstance blocker in assignedBlockers)
        {
            if (!IsInPlay(blocker))
            {
                continue;
            }
            int damageToBlocker = AssignAttackDamageToBlocker(attacker, blocker, hasPuncture, ref remainingAttack, combatState);
            if (damageToBlocker > 0)
            {
                pendingDamage.Add((attacker, blocker, damageToBlocker));
            }
            if (!secondHit || HasDoubleStrike(blocker))
            {
                int damageToAttacker = GetBlockerDamage(blocker, attacker, combatState);
                if (damageToAttacker > 0)
                {
                    pendingDamage.Add((blocker, attacker, damageToAttacker));
                }
            }
            if (remainingAttack <= 0)
            {
                break;
            }
        }
        ResolveStampedeDamage(defender, attacker, remainingAttack, assignedBlockers, combatState);
    }
    public bool ApplyCombatDamageEvent(CardInstance source, CardInstance target, int damage)
    {
        if(source == null || target == null || damage <= 0)
        {
            return false;
        }
        if (!target.IsInPlay())
        {
            return false;
        }
        int healthBefore = target.GetCurrentHealth();
        if(!target.ModifyCurrentHealthWithoutDeathResolution(-damage, false))
        {
            return false;
        }
        bool healthWasReduced = target.GetCurrentHealth() < healthBefore;
        if(target.GetCurrentHealth() <= 0)
        {
            _board.ResolveLethalCard(target, source);
        }
        return healthWasReduced;
    }
    private bool ResolveCombatPuncture(CardInstance attacker)
    {
        bool hasPuncture = attacker.HasKeyword(Keywords.Puncture.Name);
            if (attacker.HasAquaticAmbush())
            {
                attacker.ConsumeAquaticAmbush();
                hasPuncture = true;
            }
        return hasPuncture;
    }
    private int ApplyProtectiveRibs(CardInstance source, CardInstance target, int damage, CombatState combatState)
    {
        if (!combatState.Attackers.Contains(source))
        {
            return damage;
        }
        if (!combatState.Blockers.TryGetValue(source, out List<CardInstance>? blockers) || !blockers.Contains(target))
        {
            return damage;
        }

        bool hasPuncture = source.HasKeyword(Keywords.Puncture.Name) || combatState.PunctureAttackers.Contains(source);
        if (!hasPuncture)
        {
            return damage;
        }

        int ribsCount = AdaptationPassiveEffects.CountAttachedAbilityKey(target, "protective-ribs-effect");
        return Math.Max(0, damage - ribsCount);
    }
    public List<PendingEffect> ApplyPendingCombatDamage(List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        return ApplyPendingCombatDamage(pendingDamage, combatState, -1, null);
    }
    public List<PendingEffect> ApplyPendingCombatDamage(List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState, int currentTurn, PlayerState? activePlayer)
    {
        List<PreparedCombatHit> preparedHits = PrepareCombatDamage(pendingDamage, combatState);
        return ApplyPreparedCombatDamage(preparedHits, combatState, currentTurn, activePlayer);
    }
    internal List<PreparedCombatHit> PrepareCombatDamage(List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        List<PreparedCombatHit> preparedHits = new List<PreparedCombatHit>();

        // Capture prevention and controllers before any simultaneous hit changes the board.
        foreach ((CardInstance source, CardInstance target, int damage) in pendingDamage)
        {
            if (_dinosaurCombatDamageCalculator.PreventsCombatDamage(source, target, combatState.Attackers.Contains(source)))
            {
                continue;
            }

            int remainingDamage = ApplyProtectiveRibs(source, target, damage, combatState);
            remainingDamage = combatState.ConsumeCombatDamagePrevention(target, remainingDamage);
            if (remainingDamage <= 0)
            {
                continue;
            }

            int lockingJawsCount = AdaptationPassiveEffects.CountAttachedAbilityKey(source, "locking-jaws-effect");
            preparedHits.Add(new PreparedCombatHit(source, target, remainingDamage, _board.GetController(source), _board.GetController(target), lockingJawsCount));
        }

        return preparedHits;
    }
    internal List<PendingEffect> ApplyPreparedCombatDamage(IReadOnlyList<PreparedCombatHit> preparedHits, CombatState combatState, int currentTurn, PlayerState? activePlayer)
    {
        List<PendingEffect> triggeredEffects = new List<PendingEffect>();
        List<(CardInstance source, CardInstance target)> gorgeEvents = new List<(CardInstance source, CardInstance target)>();

        foreach (PreparedCombatHit hit in preparedHits)
        {
            bool reducedHealth = ApplyCombatDamageEvent(hit.Source, hit.Target, hit.Damage);
            if (!reducedHealth)
            {
                continue;
            }
            if (hit.LockingJawsCount > 0 && hit.Target.IsInPlay() && hit.Target.GetCurrentHealth() > 0 &&
                hit.SourceController != null && hit.TargetController != null && hit.SourceController != hit.TargetController &&
                activePlayer != null && currentTurn > 0)
            {
                int expiresAfterTurn = currentTurn + (hit.TargetController == activePlayer ? 2 : 1);
                for (int index = 0; index < hit.LockingJawsCount; index++)
                {
                    hit.Target.AddNormalMigrationPenaltyUntilTurn(expiresAfterTurn);
                }
            }

            CombatDamageDealtEvent damageEvent = new CombatDamageDealtEvent
            {
                Source = hit.Source,
                Target = hit.Target,
                Controller = hit.SourceController,
                TargetController = hit.TargetController,
                Damage = hit.Damage,
                ReducedHealth = reducedHealth,
                Combat = combatState
            };

            _combatTriggeredAbilities.Resolve(damageEvent, currentTurn, activePlayer);
            PendingEffect? gorgonopsEffect = _combatTriggeredAbilities.CreateGorgonopsKillEffect(hit.Source, hit.Target, hit.SourceController, hit.TargetController);

            if (gorgonopsEffect != null)
            {
                triggeredEffects.Add(gorgonopsEffect);
            }
            if (hit.Target.IsInTarpits())
            {
                gorgeEvents.Add((hit.Source, hit.Target));
            }
        }

        foreach ((CardInstance source, CardInstance target) in gorgeEvents)
        {
            _combatTriggeredAbilities.ResolveGorgeTrigger(source, target);
        }

        return triggeredEffects;
    }
    private bool HasDoubleStrike(CardInstance card)
    {
        return card.HasKeyword(Keywords.DoubleStrike.Name);
    }
    private int GetDoubleStrikeHitDamage(int totalDamage, bool sourceHasDoubleStrike, bool secondHit)
    {
        if (secondHit)
        {
            if (!sourceHasDoubleStrike)
            {
                return 0;
            }
            return totalDamage / 2;
        }
        if (sourceHasDoubleStrike)
        {
            return (totalDamage + 1) / 2;
        }
        return totalDamage;
    }
    private void ResolveLockedSecondHit(CardInstance attacker, CombatState combatState, List<(CardInstance source, CardInstance target, int damage)> pendingDamage)
    {
        if(!combatState.LockedDamageAssignments.TryGetValue(attacker, out List<CombatDamageAssignment>? assignments))
        {
            return;
        }
        
        foreach(CombatDamageAssignment assignment in assignments)
        {
            if(!IsInPlay(assignment.Source) || !IsInPlay(assignment.Target))
            {
                continue;
            }
            int damage = GetDoubleStrikeHitDamage(assignment.TotalDamage, HasDoubleStrike(assignment.Source), true);
            if(damage <= 0)
            {
                continue;
            }
            if (assignment.Source != attacker && !IsActiveBlockerForAttacker(assignment.Source, attacker, combatState))
            {
                continue;
            }
            if (assignment.Target != attacker && !IsActiveBlockerForAttacker(assignment.Target, attacker, combatState))
            {
                continue;
            }
            pendingDamage.Add((assignment.Source, assignment.Target, damage));
        }
    }
    public List<(CardInstance source, CardInstance target, int damage)> ResolveFirstCombatHit(PlayerState defender, CombatState combatState)
    {
        return ResolveOneCombatHit(defender, combatState, false);
    }
    public List<(CardInstance source, CardInstance target, int damage)> ResolveSecondCombatHit(PlayerState defender, CombatState combatState)
    {
        return ResolveOneCombatHit(defender, combatState, true);
    }
    private bool CanDealSecondHit(CardInstance attacker, List<CardInstance> blockers)
    {
        if (HasDoubleStrike(attacker))
        {
            return true;
        }
        return blockers.Any(blocker => HasDoubleStrike(blocker));
    }
    private List<(CardInstance source, CardInstance target, int damage)> ResolveOneCombatHit(PlayerState defender, CombatState combatState, bool secondHit)
    {
        ArgumentNullException.ThrowIfNull(defender);
        ArgumentNullException.ThrowIfNull(combatState);
        List<(CardInstance source, CardInstance target, int damage)> pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        UpdateBeachedCombatRemoval(combatState);
        foreach (CardInstance attacker in combatState.Attackers)
        {
            if(!IsInPlay(attacker) || _board.IsBeached(attacker) || combatState.IsRemovedFromCombat(attacker))
            {
                continue;
            }
            if(!combatState.Blockers.TryGetValue(attacker, out List<CardInstance>? assignedBlockers))
            {
                continue;
            }
            if (combatState.CombatBiomes.TryGetValue(attacker, out BiomeType declaredBiome) && attacker.GetCurrentBiome() != declaredBiome)
            {
                continue;
            }
            List<CardInstance> activeBlockers = assignedBlockers.Where(blocker => IsActiveBlockerForAttacker(blocker, attacker, combatState)).ToList();
            if (!secondHit)
            {
                ApplyCounterattackCrush(attacker, activeBlockers);
            }
            if (secondHit && !CanDealSecondHit(attacker, activeBlockers))
            {
                continue;
            }
            if (attacker.HasKeyword(Keywords.DoubleStrike.Name) && attacker.HasKeyword(Keywords.Stampede.Name))
            {
                if (!secondHit)
                {
                    ApplyCrushToBlockers(attacker, activeBlockers);
                }
                ResolveDoubleStrikeStampedeHit(defender, attacker, activeBlockers, secondHit, pendingDamage, combatState);
                continue;
            }
            if (activeBlockers.Count == 0)
            {
                if (assignedBlockers.Count > 0)
                {
                    // The attacker remains blocked, but the migrated blocker cannot deal or receive combat damage.
                    if (attacker.HasKeyword(Keywords.Stampede.Name))
                    {
                        defender.TakeDamage(_dinosaurCombatDamageCalculator.GetAttackingAttack(attacker));
                    }
                    continue;
                }
                ResolveUnblockedAttack(defender, attacker);
                continue;
            }
            if (secondHit)
            {
                ResolveLockedSecondHit(attacker, combatState, pendingDamage);
                continue;
            }
            ResolveBlockedAttack(defender, attacker, activeBlockers, pendingDamage, combatState);
        }
        return pendingDamage;
    }
    internal bool ResolveCorrosiveSpit(CardInstance attacker, CardInstance blocker)
    {
        if (attacker.HasKeyword(Keywords.CorrosiveSpit.Name))
        {
            if (!_board.DestroyAttachedAdaptations(blocker))
            {
                return false;
            }
        }
        if (blocker.HasKeyword(Keywords.CorrosiveSpit.Name))
        {
            if (!_board.DestroyAttachedAdaptations(attacker))
            {
                return false;
            }
        }
        return true;
    }
    private bool IsPhenomenonActive(string abilityKey)
    {
        CardInstance phenomenon = _board.CurrentPhenomenon;
        if (!_board.IsCurrentPhenomenon(phenomenon))
        {
            return false;
        }
        foreach (string currentAbilityKey in phenomenon.GetCurrentAbilityKeys())
        {
            if (string.Equals(currentAbilityKey, abilityKey, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
    private bool IsMonsoonActive()
    {
        return IsPhenomenonActive(BuiltInPhenomenonEffectRegistry.MonsoonAbilityKey);
    }
    private bool IsIceAgeCombatRestricted(CardInstance dinosaur)
    {
        if (!IsPhenomenonActive(BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey))
        {
            return false;
        }
        if (DinosaurPhenomenonImmunity.IgnoresEffect(dinosaur, BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey))
        {
            return false;
        }
        if (!dinosaur.HasTrait(Traits.Aquatic))
        {
            return false;
        }
        return !dinosaur.HasTrait(Traits.Endotherm);
    }
    private BiomeType GetCombatBiome(CardInstance dinosaur)
    {
        if (IsMonsoonActive() && dinosaur.HasTrait(Traits.Aquatic))
        {
            return BiomeType.Wetlands;
        }
        return dinosaur.GetCurrentBiome();
    }
}
