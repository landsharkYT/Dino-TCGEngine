public static class AdaptationDeathEffects
{
    public static List<PendingEffect> CaptureArchimylacrisBiomassEffects(BoardState board, CardInstance dyingDinosaur, BiomeType deathBiome)
    {
        List<PendingEffect> effects = new List<PendingEffect>();

        if (dyingDinosaur.GetCardType() != CardType.Dino)
        {
            return effects;
        }

        foreach (CardInstance host in board.GetCardsInPlay())
        {
            if (host == dyingDinosaur)
            {
                continue;
            }

            BiomeType hostBiome;
            if (host.IsInPlay())
            {
                hostBiome = host.GetCurrentBiome();
            }
            else if (host.IsInTarpits() && host.TryGetLastInPlayCharacteristics(host.GetPlayGeneration(), out BiomeType lastBiome, out _, out _))
            {
                hostBiome = lastBiome;
            }
            else
            {
                continue;
            }

            if (hostBiome != deathBiome)
            {
                continue;
            }

            foreach (CardInstance adaptation in host.GetAttachedCards())
            {
                if (adaptation.GetCurrentZoneName() != CardZones.Attached ||
                    !adaptation.GetCurrentAbilityKeys().Contains("archimylacris-effect", StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                PlayerState? owner = board.GetController(adaptation);
                if (owner != null)
                {
                    effects.Add(new ArchimylacrisBiomassEffect(adaptation, owner));
                }
            }
        }

        return effects;
    }
}
