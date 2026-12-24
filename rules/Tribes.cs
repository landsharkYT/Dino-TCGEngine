public enum TribeType
{
    Unknown = 0,
    Allosaurs = 1,
    Amphibians = 2,
    ArmoredDinosaurs = 3,
    Arthropods = 4,
    Birds = 5,
    Cephalopods = 6,
    Compsognathids = 7,
    CrestedHunters = 8,
    CrocodileKin = 9,
    Dimetrodonts = 10,
    Domeheads = 11,
    Duckbills = 12,
    Fish = 13,
    HornedDinosaurs = 14,
    HornedHunters = 15,
    Iguanodonts = 16,
    Lizards = 17,
    Longnecks = 18,
    Mammals = 19,
    OstrichDinosaurs = 20,
    Oviraptors = 21,
    Pterosaurs = 22,
    Raptors = 23,
    SeaReptiles = 24,
    Snakes = 25,
    Spinosaurs = 26,
    Therizinosaurs = 27,
    Turtles = 28,
    Tyrannosaurs = 29
}

public static class TribeRegistry
{
    private static readonly Dictionary<string, TribeType> Tribes = new Dictionary<string, TribeType>(StringComparer.OrdinalIgnoreCase)
        {
            ["Allosaurs"] = TribeType.Allosaurs,
            ["Amphibians"] = TribeType.Amphibians,
            ["Armored Dinosaurs"] = TribeType.ArmoredDinosaurs,
            ["Arthropods"] = TribeType.Arthropods,
            ["Birds"] = TribeType.Birds,
            ["Cephalopods"] = TribeType.Cephalopods,
            ["Compsognathids"] = TribeType.Compsognathids,
            ["Crested Hunters"] = TribeType.CrestedHunters,
            ["Crocodile Kin"] = TribeType.CrocodileKin,
            ["Dimetrodonts"] = TribeType.Dimetrodonts,
            ["Domeheads"] = TribeType.Domeheads,
            ["Duckbills"] = TribeType.Duckbills,
            ["Fish"] = TribeType.Fish,
            ["Horned Dinosaurs"] = TribeType.HornedDinosaurs,
            ["Horned Hunters"] = TribeType.HornedHunters,
            ["Iguanodonts"] = TribeType.Iguanodonts,
            ["Lizards"] = TribeType.Lizards,
            ["Longnecks"] = TribeType.Longnecks,
            ["Mammals"] = TribeType.Mammals,
            ["Ostrich Dinosaurs"] = TribeType.OstrichDinosaurs,
            ["Oviraptors"] = TribeType.Oviraptors,
            ["Pterosaurs"] = TribeType.Pterosaurs,
            ["Raptors"] = TribeType.Raptors,
            ["Sea Reptiles"] = TribeType.SeaReptiles,
            ["Snakes"] = TribeType.Snakes,
            ["Spinosaurs"] = TribeType.Spinosaurs,
            ["Therizinosaurs"] = TribeType.Therizinosaurs,
            ["Turtles"] = TribeType.Turtles,
            ["Tyrannosaurs"] = TribeType.Tyrannosaurs
        };

    public static bool TryGetTribeID(string tribeName, out int tribeID)
    {
        if (Tribes.TryGetValue(tribeName.Trim(), out TribeType tribe))
        {
            tribeID = (int)tribe;
            return true;
        }
        tribeID = (int)TribeType.Unknown;
        return false;
    }
}