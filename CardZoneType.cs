    public record CardZoneType
    {
        public string zone { get; init; }
        public BiomeType biome { get; init; }
        public CardZoneType(string zone, BiomeType biome)
        {
            this.zone = zone;
            this.biome = biome;
        }
    }
