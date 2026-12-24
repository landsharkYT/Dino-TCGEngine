    public record CardZoneType
    {
        public string Zone { get; init; }
        public BiomeType Biome { get; init; }
        public CardZoneType(string zone, BiomeType biome)
        {
            this.Zone = zone;
            this.Biome = biome;
        }
    }
