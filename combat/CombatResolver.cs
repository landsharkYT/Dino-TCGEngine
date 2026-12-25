public class CombatResolver
{
    private readonly BoardState _board;
    private readonly CombatTriggeredAbilityResolver _combatTriggeredAbilities;
    public CombatResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        this._board = board;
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
        if (GetCombatBiome(blocker) != GetCombatBiome(attacker))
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
        if(blocker.HasKeyword(Keywords.Reach.Name)){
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
        return false;
    }

    private bool CanPassApexRestriction(CardInstance blocker, CardInstance attacker)
    {
        if (!attacker.HasKeyword(Keywords.Apex.Name))
        {
            return true;
        }
        return blocker.GetCurrentSize() >= attacker.GetCurrentSize();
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
        if (GetCombatBiome(blocker) != GetCombatBiome(attacker))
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
                if(hunterTargets.Values.Count(existingTarget => existingTarget == target) > 1)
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

    public bool DeclareBlocker(PlayerState defender, PlayerState? nonActivePlayer, PlayerState? activePlayer, CardInstance attacker, CardInstance blocker, CombatState combatState, int currentTurn, CardInstance? grapplerTarget = null)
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
        if(combatState.Blockers.Values.Any(existingBlockers => existingBlockers.Contains(blocker)))
        {
            return false;
        }
        if(combatState.Blockers[attacker].Count >= 1 && !attacker.HasKeyword(Keywords.Fearsome.Name))
        {
            return false;
        }
        if(!ResolveCorrosiveSpit(attacker, blocker))
        {
            return false;
        }
        blocker.BreakCamo();
        combatState.Blockers[attacker].Add(blocker);
        blocker.TapCard();
        if(blocker.HasKeyword(Keywords.Grappler.Name) && grapplerTarget != null)
        {
            _board.ResolveGrappler(blocker, grapplerTarget, currentTurn);
        }
        ResolveSpikedDamage(attacker, blocker);
        return true;
    }

    private void ResolveSpikedDamage(CardInstance attacker, CardInstance blocker)
    {
        if (!blocker.HasKeyword(Keywords.Spiked.Name))
        {
            return;
        }
        ApplyDamageAndResolveLethal(attacker, 2);
    }

    private bool HunterRequirementIsSatisfied(CardInstance attacker, List<CardInstance> blockers, CombatState combatState, PlayerState activePlayer, int currentTurn)
    {
        if(!combatState.HunterTargets.TryGetValue(attacker, out CardInstance? hunterTarget))
        {
            return true;
        }

        // if target no longer legal blocker, hunter doesnt force
        if(!CanBlock(hunterTarget, attacker, activePlayer, currentTurn))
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

    public bool FinishBlockerDeclaration(CombatState combatState, PlayerState? activePlayer, int currentTurn)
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
            if(attacker.HasKeyword(Keywords.Fearsome.Name) && blockers.Count < 2)
            {
                return false;
            }
            if(!HunterRequirementIsSatisfied(attacker, blockers, combatState, activePlayer, currentTurn))
            {
                return false;
            }
        }
        combatState.BeginDamageStep();
        return true;
    }

    public void ResolveUnblockedAttack(PlayerState defender, CardInstance attacker)
    {
        ResolveCombatPuncture(attacker);
        defender.TakeDamage(_board.GetEffectiveAttack(attacker));
    }

    public void ResolveStampedeDamage(PlayerState defender, CardInstance attacker, int remainingAttack)
    {
        if(attacker.HasKeyword(Keywords.Stampede.Name) && remainingAttack > 0)
        {
            defender.TakeDamage(remainingAttack);
        }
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

    public void ResolveDamageAgainstBlocker(CardInstance attacker, CardInstance blocker, bool hasPuncture, ref int remainingAttack, List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        int requiredAttack = blocker.GetCurrentHealth();
        int blockerDefense = _board.GetEffectiveDefense(blocker);
        int attackerDefense = _board.GetEffectiveDefense(attacker);
        if (!hasPuncture)
        {
            requiredAttack += blockerDefense;
        }
        int assignedAttack = Math.Min(remainingAttack, requiredAttack);
        int damageToBlocker = assignedAttack;
        if (!hasPuncture)
        {
            damageToBlocker -= blockerDefense;
        }
        damageToBlocker = Math.Max(0,damageToBlocker);
        int damageToAttacker = _board.GetEffectiveAttack(blocker) - attackerDefense;
        damageToAttacker = Math.Max(0, damageToAttacker);
        LockDamageAssignments(attacker, blocker, damageToBlocker, damageToAttacker, combatState);
        pendingDamage.Add((attacker, blocker, GetDoubleStrikeHitDamage(damageToBlocker, HasDoubleStrike(attacker), false)));
        pendingDamage.Add((blocker, attacker, GetDoubleStrikeHitDamage(damageToAttacker,HasDoubleStrike(blocker), false)));
        remainingAttack -= assignedAttack;
    }

    public void ResolveBlockedAttack(PlayerState defender, CardInstance attacker, List<CardInstance> assignedBlockers, List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        if(attacker.IsInTarpits())
        {
            return;
        }
        int remainingAttack = _board.GetEffectiveAttack(attacker);
        bool hasPuncture = ResolveCombatPuncture(attacker);
        ApplyCrushToBlockers(attacker, assignedBlockers);
        foreach(CardInstance blocker in assignedBlockers)
        {
            ResolveDamageAgainstBlocker(attacker, blocker, hasPuncture, ref remainingAttack, pendingDamage, combatState);
        }
        ResolveStampedeDamage(defender, attacker, remainingAttack);
    }

    private void ResolveDoubleStrikeStampedeHit(PlayerState defender, CardInstance attacker, List<CardInstance> assignedBlockers, bool secondHit, List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        if (!IsInPlay(attacker))
        {
            return;
        }
        int attack = _board.GetEffectiveAttack(attacker);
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
            int blockerDefense = _board.GetEffectiveDefense(blocker);
            int requiredAttack = blocker.GetCurrentHealth();
            if (!hasPuncture)
            {
                requiredAttack += blockerDefense;
            }
            int assignedAttack = Math.Min(remainingAttack, requiredAttack);
            int damageToBlocker = assignedAttack;
            if (!hasPuncture)
            {
                damageToBlocker -= blockerDefense;
            }
            damageToBlocker = Math.Max(0, damageToBlocker);
            if (damageToBlocker > 0)
            {
                pendingDamage.Add((attacker, blocker, damageToBlocker));
            }
            if (!secondHit || HasDoubleStrike(blocker))
            {
                int damageToAttacker = _board.GetEffectiveAttack(blocker) - _board.GetEffectiveDefense(attacker);
                damageToAttacker = Math.Max(0, damageToAttacker);
                if (damageToAttacker > 0)
                {
                    pendingDamage.Add(
                        (blocker, attacker, damageToAttacker));
                }
            }
            remainingAttack -= assignedAttack;
            if (remainingAttack <= 0)
            {
                break;
            }
        }
        if (remainingAttack > 0)
        {
            defender.TakeDamage(remainingAttack);
        }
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

    public void ApplyPendingCombatDamage(List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        List<(CardInstance source, CardInstance target)> gorgeEvents = new List<(CardInstance source, CardInstance target)>();
        foreach ((CardInstance source, CardInstance target, int damage) in pendingDamage)
        {
            bool reducedHealth = ApplyCombatDamageEvent(source, target, damage);
            if (!reducedHealth)
            {
                continue;
            }
            CombatDamageDealtEvent damageEvent = new CombatDamageDealtEvent
                {
                    Source = source,
                    Target = target,
                    Damage = damage,
                    ReducedHealth = reducedHealth,
                    Combat = combatState
                };
            _combatTriggeredAbilities.Resolve(damageEvent);
            if (target.IsInTarpits())
            {
                gorgeEvents.Add((source, target));
            }
        }
        foreach ((CardInstance source, CardInstance target) in gorgeEvents)
        {
            _combatTriggeredAbilities.ResolveGorgeTrigger(source, target);
        }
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
                        defender.TakeDamage(_board.GetEffectiveAttack(attacker));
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


    private bool ApplyDamageAndResolveLethal(CardInstance target, int damage) //resolve regen
    {
        if(target == null || damage <= 0)
        {
            return false;
        }
        if(!target.ModifyCurrentHealthWithoutDeathResolution(-damage, false))
        {
            return false;
        }
        if(target.GetCurrentHealth() <= 0)
        {
            _board.ResolveLethalCard(target);
        }
        return true;
    }

    private bool ResolveCorrosiveSpit(CardInstance attacker, CardInstance blocker)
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
