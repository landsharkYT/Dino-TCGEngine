public static class CardZones
{
    public const string Tarpits = "tarpits";
    public const string InPlay = "inplay";
    public static readonly string[] AllZones = new string[]
    {
        "deck",
        "hand",
        "tarpits",
        "inplay",
        "exile",
        "biomass"
    };

    public static bool IsValidZone(string zone)
    {
        zone = zone.ToLower();
        return AllZones.Contains(zone);
    }
}