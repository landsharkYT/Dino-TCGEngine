public class CombatResolver
{
    private readonly BoardState _board;
    public CombatResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        this._board = board;
    }

    public bool CanAttack(CardInstance attacker, int currentTurn)
    {
        if (attacker == null)
        {
            return false;
        }
        if (!attacker.CanActOnTurn(currentTurn))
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
        if(activePlayer == null)
        {
            return false;
        }
        if(!blocker.CanBlockOnTurn(currentTurn))
        {
            return false;
        }
        if(!CanPassBasicBlockingChecks(blocker, attacker, activePlayer))
        {
            return false;
        }
        if(!CanPassFlyingRestriction(blocker, attacker))
        {
            return false;
        }
        if(!CanPassAquaticRestriction(blocker, attacker))
        {
            return false;
        }
        if(!CanPassApexRestriction(blocker, attacker))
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
        if(!_board.CardsInPlay.Contains(blocker) || !_board.CardsInPlay.Contains(attacker))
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
        if(blocker.GetCurrentBiome() != attacker.GetCurrentBiome())
        {
            return false;
        }
        return true;
    }
    
    private bool CanPassFlyingRestriction(CardInstance blocker, CardInstance attacker)
    {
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
        BiomeType attackerBiome = attacker.GetCurrentBiome();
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
            if (!_board.CardsInPlay.Contains(attacker))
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
            if(remainingAttack <= 0)
            {
                break;
            }
        }
        ResolveStampedeDamage(defender, attacker, remainingAttack);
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

    private void ResolveBleedTrigger(CardInstance source, CardInstance target, CombatState combatState)
    {
        if(!IsInPlay(target))
        {
            return;
        }
        if(source.GetKeywordLevel(Keywords.Bleed.Name)<= 0)
        {
            return;
        }
        bool targetIsBlocker = combatState.Blockers.Values.Any(assignedBlockers => assignedBlockers.Contains(target));
        if (!targetIsBlocker)
        {
            return;
        }
        if (target.HasCounter(Counters.Bleed.Name))
        {
            return;
        }
        target.AddCounter(Counters.Bleed.Name, 1);
    }

    private void ResolveVenomousTrigger(CardInstance source, CardInstance target)
    {
        int venomousLevel = source.GetKeywordLevel(Keywords.Venomous.Name);
        if(venomousLevel <= 0)
        {
            return;
        }
        target.AddCounter(Counters.Poison.Name, venomousLevel);
    }

    private void ResolvePoisonousTrigger(CardInstance source, CardInstance target)
    {
        int poisonousLevel = target.GetKeywordLevel(Keywords.Poisonous.Name);
        if(poisonousLevel <= 0)
        {
            return;
        }
        bool sourceIsCarnivore = source.HasTrait(Traits.Carnivore);
        bool sourceIsOmnivore = source.HasTrait(Traits.Omnivore);
        if(!sourceIsCarnivore && !sourceIsOmnivore)
        {
            return;
        }
        source.AddCounter(Counters.Poison.Name, poisonousLevel);
    }

    private void ResolveGorgeTrigger(CardInstance source, CardInstance target)
    {
        if(source.GetKeywordLevel(Keywords.Gorge.Name) <= 0)
        {
            return;
        }
        if(!target.IsInTarpits())
        {
            return;
        }
        if(!IsInPlay(source))
        {
            return;
        }
        source.ModifyCurrentHealth(2, false);
    }

    public void ResolveCombatDamageTriggers(CardInstance source, CardInstance target, CombatState combatState)
    {
        if (target.HasKeyword(Keywords.ThickHide.Name))
        {
            return;
        }
        ResolveBleedTrigger(source, target, combatState);
        ResolveVenomousTrigger(source, target);
        ResolvePoisonousTrigger(source, target);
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
        foreach((CardInstance source, CardInstance target, int damage) in pendingDamage)
        {
            bool reducedHealth = ApplyCombatDamageEvent(source, target, damage);
            if (!reducedHealth)
            {
                continue;
            }
            ResolveCombatDamageTriggers(source, target, combatState);
            if(target.IsInTarpits())
            {
                gorgeEvents.Add((source, target));
            }
        } 
        foreach((CardInstance source, CardInstance target) in gorgeEvents)
        {
            ResolveGorgeTrigger(source, target);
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
        foreach (CardInstance attacker in combatState.Attackers)
        {
            if(!IsInPlay(attacker))
            {
                continue;
            }
            if(!combatState.Blockers.TryGetValue(attacker, out List<CardInstance>? assignedBlockers))
            {
                continue;
            }
            if(assignedBlockers.Any(blocker => blocker.GetCurrentBiome() != attacker.GetCurrentBiome()))
            {
                continue;
            }
            if(secondHit && !CanDealSecondHit(attacker, assignedBlockers))
            {
                continue;
            }
            if(assignedBlockers.Count == 0)
            {
                ResolveUnblockedAttack(defender, attacker);
                continue;
            }
            if (secondHit)
            {
                ResolveLockedSecondHit(attacker, combatState, pendingDamage);
                continue;
            }
            ResolveBlockedAttack(defender, attacker, assignedBlockers, pendingDamage, combatState);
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


}
