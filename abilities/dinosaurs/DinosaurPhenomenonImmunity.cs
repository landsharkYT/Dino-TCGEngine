public static class DinosaurPhenomenonImmunity
{
    private const string SpinosaurusAbilityKey = "spinosaurus-effect";

    public static bool IgnoresEffect(CardInstance dinosaur, string phenomenonAbilityKey)
    {
        if (dinosaur == null || dinosaur.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (dinosaur.GetCurrentBiome() != BiomeType.Wetlands)
        {
            return false;
        }
        if (!dinosaur.GetCurrentAbilityKeys().Contains(SpinosaurusAbilityKey, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }
        bool isHeatwave = string.Equals(phenomenonAbilityKey, BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey, StringComparison.OrdinalIgnoreCase);
        bool isIceAge = string.Equals(phenomenonAbilityKey, BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey, StringComparison.OrdinalIgnoreCase);
        return isHeatwave || isIceAge;
    }
}
