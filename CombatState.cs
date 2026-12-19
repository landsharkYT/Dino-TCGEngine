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
    }

    public void BeginDamageStep()
    {
        Step = GameInstance.CombatStep.Damage;
    }

    public void EndCombat()
    {
        Step = GameInstance.CombatStep.None;
        Attackers.Clear();
        Blockers.Clear();
        LockedDamageAssignments.Clear();
        HunterTargets.Clear();
    }

    public void BeginBlockerDeclaration()
    {
        Step = GameInstance.CombatStep.DeclareBlockers;
    }

}
