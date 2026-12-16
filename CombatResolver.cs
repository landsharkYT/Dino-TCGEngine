public class CombatResolver
{
    private readonly BoardState board;
    public CombatResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        this.board = board;
    }

    public bool CanAttack(CardInstance attacker)
    {
        if(attacker.hasTrait(Traits.Ectotherm) &&
           attacker.GetCurrentBiome() == BiomeType.Tundra)
        {
            return false;
        }
        return true;
    }

    public bool CanBlock(CardInstance blocker, CardInstance attacker, PlayerState? activePlayer)
    {
        if(activePlayer == null)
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
        if(!board.cardsInPlay.Contains(blocker) || !board.cardsInPlay.Contains(attacker))
        {
            return false;
        }
        if(activePlayer == null)
        {
            return false;
        }
        if (blocker.IsTapped())
        {
            return false;
        }
        if(board.GetController(attacker) != activePlayer)
        {
            return false;
        }
        if(board.GetController(blocker) == activePlayer)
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
        if (!attacker.hasTrait(Traits.Flying))
        {
            return true;
        }
        if (blocker.hasTrait(Traits.Flying))
        {
            return true;
        }
        if(blocker.hasKeyword(Keywords.Reach.name)){
            return true;
        }
        return false;
        
    }

    private bool CanPassAquaticRestriction(CardInstance blocker, CardInstance attacker)
    {
        if(attacker.GetCurrentBiome() != BiomeType.Wetlands)
        {
            return true;
        }
        bool attackerIsAquatic = attacker.hasTrait(Traits.Aquatic);
        bool blockerIsAquatic = blocker.hasTrait(Traits.Aquatic);
        if(attackerIsAquatic == blockerIsAquatic)
        {
            return true;
        }
        if(attacker.hasKeyword(Keywords.Amphibious.name) || blocker.hasKeyword(Keywords.Amphibious.name))
        {
            return true;
        }
        return false;
    }

    private bool CanPassApexRestriction(CardInstance blocker, CardInstance attacker)
    {
        if (!attacker.hasKeyword(Keywords.Apex.name))
        {
            return true;
        }
        return blocker.GetCurrentSize() >= attacker.GetCurrentSize();
    }

    public bool DeclareAttackers(PlayerState player, List<CardInstance> selectedAttackers, PlayerState? activePlayer, CombatState combatState)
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
        foreach(CardInstance attacker in selectedAttackers)
        {
            if(attacker is null)
            {
                return false;
            }
            if (!board.cardsInPlay.Contains(attacker))
            {
                return false;
            }
            if (!board.cardsInPlay.Contains(attacker))
            {
                return false;
            }
            if(board.GetController(attacker) != player)
            {
                return false;
            }
            if (attacker.IsTapped())
            {
                return false;
            }
            if (!CanAttack(attacker))
            {
                return false;
            }
        }
        foreach(CardInstance attacker in selectedAttackers)
        {
            attacker.tapCard();
            combatState.Attackers.Add(attacker);
            combatState.Blockers[attacker] = new List<CardInstance>();
        }
        combatState.BeginBlockerDeclaration();
        return true;
    }

    public bool DeclareBlocker(PlayerState defender, PlayerState? nonActivePlayer, PlayerState? activePlayer, CardInstance attacker, CardInstance blocker, CombatState combatState)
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
        if(board.GetController(blocker) != defender)
        {
            return false;
        }
        if(!CanBlock(blocker, attacker, activePlayer))
        {
            return false;
        }
        if(combatState.Blockers.Values.Any(existingBlockers => existingBlockers.Contains(blocker)))
        {
            return false;
        }
        if(combatState.Blockers[attacker].Count >= 1 && !attacker.hasKeyword(Keywords.Fearsome.name))
        {
            return false;
        }
        combatState.Blockers[attacker].Add(blocker);
        blocker.tapCard();
        ResolveSpikedDamage(attacker, blocker);
        return true;
    }

    public List<(CardInstance source, CardInstance target, int damage)> ResolveCombatAttacks(PlayerState defender, CombatState combatState)
    {
        ArgumentNullException.ThrowIfNull(defender);
        ArgumentNullException.ThrowIfNull(combatState);
        List<(CardInstance source, CardInstance target, int damage)> pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        foreach(CardInstance attacker in combatState.Attackers)
        {
            List<CardInstance> assignedBlockers = combatState.Blockers[attacker];
            if(assignedBlockers.Count == 0)
            {
                ResolveUnblockedAttack(defender, attacker);
                continue;
            }
            ResolveBlockedAttack(defender, attacker, assignedBlockers, pendingDamage, combatState);
        }
        return pendingDamage;
    }

    private void ResolveSpikedDamage(CardInstance attacker, CardInstance blocker)
    {
        if (!blocker.hasKeyword(Keywords.Spiked.name))
        {
            return;
        }
        attacker.ModifyCurrentHealth(-2, false);
        board.CollectCardsSentToTarpits();
    }

    public bool FinishBlockerDeclaration(CombatState combatState)
    {
        if(combatState == null)
        {
            return false;
        }
        foreach(CardInstance attacker in combatState.Attackers)
        {
            if(!combatState.Blockers.TryGetValue(attacker, out List<CardInstance>? blockers))
            {
                return false;
            }
            if(attacker.hasKeyword(Keywords.Fearsome.name) && blockers.Count < 2)
            {
                return false;
            }
        }
        combatState.BeginDamageStep();
        return true;
    }

    public void ResolveUnblockedAttack(PlayerState defender, CardInstance attacker)
    {
        defender.TakeDamage(attacker.GetCurrentAttack());
    }

    public void ResolveStampedeDamage(PlayerState defender, CardInstance attacker, int remainingAttack)
    {
        if(attacker.hasKeyword(Keywords.Stampede.name) && remainingAttack > 0)
        {
            defender.TakeDamage(remainingAttack);
        }
    }

    private void ApplyCrushToBlockers(CardInstance attacker, List<CardInstance> assignedBlockers)
    {
        int crushLevel = attacker.GetKeywordLevel(Keywords.Crush.name);
        if(crushLevel <= 0)
        {
            return;
        }
        foreach(CardInstance blocker in assignedBlockers)
        {
            blocker.ApplyArmorDamage(crushLevel);
        }
    }

    public void ResolveDamageAgainstBlocker(CardInstance attacker, CardInstance blocker, bool hasPuncture, ref int remainingAttack, List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        int requiredAttack = blocker.GetCurrentHealth();
        if (!hasPuncture)
        {
            requiredAttack += blocker.GetCurrentDefense();
        }
        int assignedAttack = Math.Min(remainingAttack, requiredAttack);
        int damageToBlocker = assignedAttack;
        if (!hasPuncture)
        {
            damageToBlocker -= blocker.GetCurrentDefense();
        }
        damageToBlocker = Math.Max(0,damageToBlocker);
        int damageToAttacker = blocker.GetCurrentAttack() - attacker.GetCurrentDefense();
        damageToAttacker = Math.Max(0, damageToAttacker);
        if(!combatState.LockedDamageAssignments.TryGetValue(attacker, out List<CombatDamageAssignment>? assignments))
        {
            assignments = new List<CombatDamageAssignment>();
            combatState.LockedDamageAssignments[attacker] = assignments;
        }
        assignments.Add(new CombatDamageAssignment(attacker, blocker, damageToBlocker));
        assignments.Add(new CombatDamageAssignment(blocker, attacker, damageToAttacker));
        pendingDamage.Add((attacker, blocker, GetDoubleStrikeHitDamage(damageToBlocker, HasDoubleStrike(attacker), false)));
        pendingDamage.Add((blocker, attacker, GetDoubleStrikeHitDamage(damageToAttacker,HasDoubleStrike(blocker), false)));
        remainingAttack -= assignedAttack;
    }

    public void ResolveBlockedAttack(PlayerState defender, CardInstance attacker, List<CardInstance> assignedBlockers, List<(CardInstance source, CardInstance target, int damage)> pendingDamage, CombatState combatState)
    {
        if(attacker.GetCurrentZoneName() == CardZones.Tarpits)
        {
            return;
        }
        int remainingAttack = attacker.GetCurrentAttack();
        bool hasPuncture = attacker.hasKeyword(Keywords.Puncture.name);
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
        int healthBefore = target.GetCurrentHealth();
        if(!target.ModifyCurrentHealth(-damage, false))
        {
            return false;
        }
        return target.GetCurrentHealth() < healthBefore;
    }

    private void ResolveBleedTrigger(CardInstance source, CardInstance target, CombatState combatState)
    {
        if(target.GetCurrentZoneName() != CardZones.InPlay)
        {
            return;
        }
        if(source.GetKeywordLevel("bleed" )<= 0)
        {
            return;
        }
        bool targetIsBlocker = combatState.Blockers.Values.Any(assignedBlockers => assignedBlockers.Contains(target));
        if (!targetIsBlocker)
        {
            return;
        }
        if (target.hasCounter("bleed"))
        {
            return;
        }
        target.addCounter("bleed", 1);
    }

    private void ResolveVenomousTrigger(CardInstance source, CardInstance target)
    {
        int venomousLevel = source.GetKeywordLevel(Keywords.Venomous.name);
        if(venomousLevel <= 0)
        {
            return;
        }
        target.addCounter("poison", venomousLevel);
    }

    private void ResolvePoisonousTrigger(CardInstance source, CardInstance target)
    {
        int poisonousLevel = target.GetKeywordLevel(Keywords.Poisonous.name);
        if(poisonousLevel <= 0)
        {
            return;
        }
        bool sourceIsCarnivore = source.hasTrait(Traits.Carnivore);
        bool sourceIsOmnivore = source.hasTrait(Traits.Omnivore);
        if(!sourceIsCarnivore && !sourceIsOmnivore)
        {
            return;
        }
        source.addCounter("poison", poisonousLevel);
    }

    private void ResolveGorgeTrigger(CardInstance source, CardInstance target)
    {
        if(source.GetKeywordLevel(Keywords.Gorge.name) <= 0)
        {
            return;
        }
        if(target.GetCurrentZoneName() != CardZones.Tarpits)
        {
            return;
        }
        if(source.GetCurrentZoneName() != CardZones.InPlay)
        {
            return;
        }
        source.ModifyCurrentHealth(2, false);
    }

    public void ResolveCombatDamageTriggers(CardInstance source, CardInstance target, CombatState combatState)
    {
        if (target.hasKeyword(Keywords.ThickHide.name))
        {
            return;
        }
        ResolveBleedTrigger(source, target, combatState);
        ResolveVenomousTrigger(source, target);
        ResolvePoisonousTrigger(source, target);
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
            if(target.GetCurrentZoneName() == CardZones.Tarpits)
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
        return card.hasKeyword(Keywords.DoubleStrike.name);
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
            if(assignment.source.GetCurrentZoneName() != CardZones.InPlay || assignment.target.GetCurrentZoneName() != CardZones.InPlay)
            {
                continue;
            }
            int damage = GetDoubleStrikeHitDamage(assignment.totalDamage, HasDoubleStrike(assignment.source), true);
            if(damage <= 0)
            {
                continue;
            }
            pendingDamage.Add((assignment.source, assignment.target, damage));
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

    private void ResolveUnblockedHit(PlayerState defender,CardInstance attacker)
    {
        defender.TakeDamage(attacker.GetCurrentAttack());
    }

    private List<(CardInstance source, CardInstance target, int damage)> ResolveOneCombatHit(PlayerState defender, CombatState combatState, bool secondHit)
    {
        List<(CardInstance source, CardInstance target, int damage)> pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        foreach (CardInstance attacker in combatState.Attackers)
        {
            if(attacker.GetCurrentZoneName() != CardZones.InPlay)
            {
                continue;
            }
            if(!combatState.Blockers.TryGetValue(attacker, out List<CardInstance>? assignedBlockers))
            {
                continue;
            }
            if(secondHit && !CanDealSecondHit(attacker, assignedBlockers))
            {
                continue;
            }
            if(assignedBlockers.Count == 0)
            {
                ResolveUnblockedHit(defender, attacker);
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


}