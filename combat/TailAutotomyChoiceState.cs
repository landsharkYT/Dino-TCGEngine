internal sealed class TailAutotomyChoiceState
{
    private readonly TailAutotomyOpportunity _opportunity;
    private readonly List<PreparedCombatHit> _preparedHits;
    private bool _submitted;

    public PendingCardChoice Choice { get; }
    public CardInstance Host => _opportunity.Host;
    public PlayerState Controller => _opportunity.Controller;

    public TailAutotomyChoiceState(TailAutotomyOpportunity opportunity, List<PreparedCombatHit> preparedHits)
    {
        ArgumentNullException.ThrowIfNull(opportunity);
        ArgumentNullException.ThrowIfNull(preparedHits);

        _opportunity = opportunity;
        _preparedHits = preparedHits;

        Choice = new PendingCardChoice("Choose a Tail Autotomy to sacrifice, or choose none to take the damage.", opportunity.Controller, opportunity.Adaptations, opportunity.Adaptations, allowsNoSelection: true);
    }
    public bool Submit(BoardState board, PlayerState player, CardInstance? selected)
    {
        if (_submitted || player != _opportunity.Controller)
        {
            return false;
        }

        if (selected == null)
        {
            _submitted = true;
            return true;
        }

        if (!Choice.SelectableCards.Contains(selected) ||
            !AdaptationCombatEffects.GetTailAutotomies(board, _opportunity.Host).Contains(selected) ||
            board.GetController(selected) != player)
        {
            return false;
        }

        long totalDamage = 0;
        foreach (PreparedCombatHit hit in _preparedHits)
        {
            if (hit.Target == _opportunity.Host)
            {
                totalDamage += hit.Damage;
            }
        }

        int currentHealth = _opportunity.Host.GetCurrentHealth();
        if (currentHealth <= 0 || totalDamage < currentHealth)
        {
            _submitted = true;
            return true;
        }

        if (!board.SacrificeAttachedAdaptation(_opportunity.Host, selected))
        {
            return false;
        }

        long damageToPrevent = totalDamage - currentHealth + 1;
        for (int index = _preparedHits.Count - 1; index >= 0 && damageToPrevent > 0; index--)
        {
            PreparedCombatHit hit = _preparedHits[index];
            if (hit.Target != _opportunity.Host)
            {
                continue;
            }

            long prevented = Math.Min((long)hit.Damage, damageToPrevent);
            int remainingDamage = hit.Damage - (int)prevented;

            if (remainingDamage == 0)
            {
                _preparedHits.RemoveAt(index);
            }
            else
            {
                _preparedHits[index] = hit with { Damage = remainingDamage };
            }

            damageToPrevent -= prevented;
        }

        _submitted = true;
        return true;
    }
}
