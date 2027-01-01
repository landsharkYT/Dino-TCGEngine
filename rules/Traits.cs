public static class Traits
{
    public const String Carnivore = "carnivore";
    public const String Herbivore = "herbivore";
    public const String Omnivore = "omnivore";
    public const String Ectotherm = "ectotherm";
    public const String Endotherm = "endotherm";
    public const String Aquatic = "aquatic";
    public const String Flying = "flying";
    public const string Swarm = "swarm";
    public static readonly HashSet<String> AllTraits = new HashSet<String>() {
        Carnivore,
        Herbivore,
        Omnivore,
        Ectotherm,
        Endotherm,
        Aquatic,
        Flying,
        Swarm
    };
    public static bool IsValidTrait(String trait)
    {
        trait = trait.ToLower();
        return AllTraits.Contains(trait);
    }
}
