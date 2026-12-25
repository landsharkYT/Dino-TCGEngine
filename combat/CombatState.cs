public record CombatDamageAssignment
{
    public CombatDamageAssignment(CardInstance source, CardInstance target, int totalDamage)
    {
        Source = source;
        Target = target;
        TotalDamage = totalDamage;
    }

    public CardInstance Source { get; init; }
    public CardInstance Target { get; init; }
    public int TotalDamage { get; init; }
}


public class CombatState
{
    public GameInstance.CombatStep Step{ get; set;}
    public List<CardInstance> Attackers{ get; } = new List<CardInstance>();

    public Dictionary<CardInstance, List<CardInstance>> Blockers { get; } = new Dictionary<CardInstance, List<CardInstance>>();
    public Dictionary<CardInstance, List<CombatDamageAssignment>> LockedDamageAssignments { get; } = new Dictionary<CardInstance, List<CombatDamageAssignment>>();
    public Dictionary<CardInstance, CardInstance> HunterTargets { get;} = new Dictionary<CardInstance, CardInstance>();
    public HashSet<CardInstance> PunctureAttackers {get; } = new HashSet<CardInstance>();
    public Dictionary<CardInstance, BiomeType> CombatBiomes { get;} = new Dictionary<CardInstance, BiomeType>();
    private readonly HashSet<CardInstance> _removedFromCombat = new HashSet<CardInstance>();

    public CombatState()
    {
        Step = GameInstance.CombatStep.None;
    }

    public void BeginCombat()
    {
        Step = GameInstance.CombatStep.DeclareAttackers;
        Attackers.Clear();
        Blockers.Clear();
        LockedDamageAssignments.Clear();
        HunterTargets.Clear();
        PunctureAttackers.Clear();
        _removedFromCombat.Clear();
    }

    public void BeginDamageStep()
    {
        Step = GameInstance.CombatStep.Damage;
        foreach(CardInstance attacker in Attackers)
        {
            CombatBiomes[attacker] = attacker.GetCurrentBiome();
            if(!Blockers.TryGetValue(attacker, out List<CardInstance>? blockers))
            {
                continue;
            }
            foreach(CardInstance blocker in blockers)
            {
                CombatBiomes[blocker] = blocker.GetCurrentBiome();
            }
        }
    }

    public void EndCombat()
    {
        Step = GameInstance.CombatStep.None;
        Attackers.Clear();
        Blockers.Clear();
        LockedDamageAssignments.Clear();
        HunterTargets.Clear();
        PunctureAttackers.Clear();
        _removedFromCombat.Clear();
    }

    public void BeginBlockerDeclaration()
    {
        Step = GameInstance.CombatStep.DeclareBlockers;
    }

    public bool MarkRemovedFromCombat(CardInstance card)
    {
        if (card == null)
        {
            return false;
        }
        _removedFromCombat.Add(card);
        return true;
    }

    public bool IsRemovedFromCombat(CardInstance? card)
    {
        if (card == null)
        {
            return false;
        }
        return _removedFromCombat.Contains(card);
    }

}
