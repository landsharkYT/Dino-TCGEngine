internal static partial class SmokeTests
{
    private static CardInstance CreateLethalRegenerationCandidate(long id, bool regeneration = true)
    {
        var keywords = regeneration
            ? new List<KeywordType> { Keywords.Regeneration }
            : new List<KeywordType>();
        var card = Instance(id, keywords: keywords);
        Check(card.DinoEnterPlay(BiomeType.Tundra), "The regeneration candidate should enter play.");
        Check(card.ModifyCurrentHealthWithoutDeathResolution(-5, false), "The regeneration candidate should receive lethal damage without resolving death.");
        return card;
    }

    private static void RegenerationSmoke()
    {
        var healthy = Instance(500, keywords: new List<KeywordType> { Keywords.Regeneration });
        Check(healthy.DinoEnterPlay(BiomeType.Tundra) && !healthy.Regenerate(),
            "A healthy dinosaur should not regenerate.");

        var Tarpits = Instance(501, keywords: new List<KeywordType> { Keywords.Regeneration });
        Check(Tarpits.SendToTarpits() && !Tarpits.Regenerate(),
            "A dinosaur in the tarpits should not regenerate.");

        var regenerated = CreateLethalRegenerationCandidate(502);
        Check(regenerated.Regenerate(),
            "A lethal dinosaur with Regeneration should restore to maximum health.");
        Check(regenerated.GetCurrentHealth() == 5,
            "Regeneration should restore the dinosaur to maximum HP.");
        Check(regenerated.IsTapped(),
            "Regeneration should tap the dinosaur.");

        var preservedState = CreateLethalRegenerationCandidate(503);
        Check(preservedState.AddCounter(Counters.Poison.Name, 1) &&
            preservedState.AddCounter(Counters.Bleed.Name, 1) &&
            preservedState.ApplyArmorDamage(1) &&
            preservedState.Regenerate(),
            "Regeneration should succeed while preserving damage and counters.");
        Check(preservedState.HasCounter(Counters.Poison.Name) &&
            preservedState.HasCounter(Counters.Bleed.Name) &&
            preservedState.GetCurrentDefense() == 1,
            "Regeneration should not remove Poison, Bleed, or armor damage.");

        var oncePerTurn = CreateLethalRegenerationCandidate(504);
        Check(oncePerTurn.Regenerate() && !oncePerTurn.Regenerate(),
            "Regeneration should only be usable once per turn.");
        Check(oncePerTurn.ResetForTurn() &&
            oncePerTurn.ModifyCurrentHealthWithoutDeathResolution(-5, false) &&
            oncePerTurn.Regenerate(),
            "ResetForTurn should allow Regeneration to be used again.");

        var noRegeneration = CreateLethalRegenerationCandidate(505, regeneration: false);
        Check(!noRegeneration.Regenerate(),
            "A dinosaur without Regeneration should not regenerate.");
    }
}
