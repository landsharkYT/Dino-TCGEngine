public class CombatTriggeredAbilityResolver
{
    private readonly BoardState _board;

    public CombatTriggeredAbilityResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }

    private void ResolveBleedTrigger(CardInstance source, CardInstance target, CombatState combatState)
    {
        if (!_board.IsCardInPlay(target))
        {
            return;
        }
        if (source.GetKeywordLevel(Keywords.Bleed.Name) <= 0)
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
        if (venomousLevel <= 0)
        {
            return;
        }
        target.AddCounter(Counters.Poison.Name, venomousLevel);
    }

    private void ResolvePoisonousTrigger(CardInstance source, CardInstance target)
    {
        int poisonousLevel = target.GetKeywordLevel(Keywords.Poisonous.Name);
        if (poisonousLevel <= 0)
        {
            return;
        }
        bool sourceIsCarnivore = source.HasTrait(Traits.Carnivore);

        bool sourceIsOmnivore = source.HasTrait(Traits.Omnivore);
        if (!sourceIsCarnivore && !sourceIsOmnivore)
        {
            return;
        }
        source.AddCounter(Counters.Poison.Name, poisonousLevel);
    }

    public void ResolveGorgeTrigger(CardInstance source, CardInstance target)
    {
        if (source.GetKeywordLevel(Keywords.Gorge.Name) <= 0)
        {
            return;
        }
        if (!target.IsInTarpits())
        {
            return;
        }
        if (!_board.IsCardInPlay(source))
        {
            return;
        }
        source.ModifyCurrentHealth(2, false);
    }

    public void Resolve(CombatDamageDealtEvent damageEvent)
    {
        if (damageEvent == null || damageEvent.Source == null || damageEvent.Target == null || damageEvent.Combat == null)
        {
            return;
        }
        CardInstance source = damageEvent.Source;
        CardInstance target = damageEvent.Target;
        CombatState combatState = damageEvent.Combat;
        if (target.HasKeyword(Keywords.ThickHide.Name))
        {
            return;
        }
        ResolveBleedTrigger(source, target, combatState);
        ResolveVenomousTrigger(source, target);
        ResolvePoisonousTrigger(source, target);
    }
}