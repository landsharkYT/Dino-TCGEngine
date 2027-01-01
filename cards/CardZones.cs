public static class CardZones
{
    public const string Tarpits = "tarpits";
    public const string InPlay = "inplay";
    public const string Biomass = "biomass";
    public const string Void = "void";
    public const string Attached = "attached";
    public const string PendingReturn = "pendingreturn";
    public const string Hand = "hand";
    public const string Stack = "stack";
    public const string Deck = "deck"; // for card selection for card choices
    public static readonly string[] AllZones = new string[]
    {
        "deck",
        "hand",
        "tarpits",
        "inplay",
        "exile",
        "biomass",
        "void",
        "attached",
        "stack",
        PendingReturn
    };

    public static bool IsValidZone(string zone)
    {
        zone = zone.ToLower();
        return AllZones.Contains(zone);
    }
}
