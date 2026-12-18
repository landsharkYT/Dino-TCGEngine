public static class CardZones
{
    public const string Tarpits = "tarpits";
    public const string InPlay = "inplay";
    public const string Biomass = "biomass";
    public const string Void = "void";
    public static readonly string[] AllZones = new string[]
    {
        "deck",
        "hand",
        "tarpits",
        "inplay",
        "exile",
        "biomass",
        "void"
    };

    public static bool IsValidZone(string zone)
    {
        zone = zone.ToLower();
        return AllZones.Contains(zone);
    }
}