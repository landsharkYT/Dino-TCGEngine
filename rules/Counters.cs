public static class Counters
{
    public static readonly CounterType Poison = new CounterType("poison", 1);
    public static readonly CounterType Bleed = new CounterType("bleed", 1);
    public static readonly HashSet<CounterType> AllCounters = new HashSet<CounterType>() {
        Poison,
        Bleed
    };
    public static bool IsValidCounter(CounterType counter)
    {
        counter = new CounterType(counter.Name.ToLower(), counter.Amount);
        return AllCounters.Contains(counter);
    }
}