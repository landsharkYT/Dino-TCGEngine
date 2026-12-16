public static class Keywords
{
    public static readonly KeywordType Amphibious = new KeywordType("amphibious", 1);
    public static readonly KeywordType Apex = new KeywordType("apex", 1);
    public static readonly KeywordType Aquatic = new KeywordType("aquatic", 1);
    public static readonly KeywordType AquaticAmbush = new KeywordType("aquatic ambush", 1);
    public static readonly KeywordType Bleed = new KeywordType("bleed", 1);
    public static readonly KeywordType BoneCollector = new KeywordType("bone collector", 1);
    public static readonly KeywordType Camo = new KeywordType("camo", 1);
    public static readonly KeywordType CorrosiveSpit = new KeywordType("corrosive spit", 1);
    public static readonly KeywordType DeathThroes = new KeywordType("death throes", 1);
    public static readonly KeywordType Decompose = new KeywordType("decompose", 1);
    public static readonly KeywordType Devastate = new KeywordType("devastate", 1);
    public static readonly KeywordType DoubleBiomass = new KeywordType("double biomass", 1);
    public static readonly KeywordType DoubleStrike = new KeywordType("double strike", 1);
    public static readonly KeywordType Fearsome = new KeywordType("fearsome", 1);
    public static readonly KeywordType Feeder = new KeywordType("feeder", 1);
    public static readonly KeywordType Flying = new KeywordType("flying", 1);
    public static readonly KeywordType Frenzied = new KeywordType("frenzied", 1);
    public static readonly KeywordType Gorge = new KeywordType("gorge", 1);
    public static readonly KeywordType Grappler = new KeywordType("grappler", 1);
    public static readonly KeywordType Haste = new KeywordType("haste", 1);
    public static readonly KeywordType Herd = new KeywordType("herd", 1);
    public static readonly KeywordType Hunter = new KeywordType("hunter", 1);
    public static readonly KeywordType Immune = new KeywordType("immune", 1);
    public static readonly KeywordType Intimidate = new KeywordType("intimidate", 1);
    public static readonly KeywordType KeenEyes = new KeywordType("keen eyes", 1);
    public static readonly KeywordType Nesting = new KeywordType("nesting", 1);
    public static readonly KeywordType PackAnimal = new KeywordType("pack animal", 1);
    public static readonly KeywordType Prowler = new KeywordType("prowler", 1);
    public static readonly KeywordType Puncture = new KeywordType("puncture", 1);
    public static readonly KeywordType Reach = new KeywordType("reach", 1);
    public static readonly KeywordType Regeneration = new KeywordType("regeneration", 1);
    public static readonly KeywordType Runner = new KeywordType("runner", 1);
    public static readonly KeywordType Scavenge = new KeywordType("scavenge", 1);
    public static readonly KeywordType Spiked = new KeywordType("spiked", 1);
    public static readonly KeywordType Stampede = new KeywordType("stampede", 1);
    public static readonly KeywordType SwallowWhole = new KeywordType("swallow whole", 1);
    public static readonly KeywordType Symbiosis = new KeywordType("symbiosis", 1);
    public static readonly KeywordType Territorial = new KeywordType("territorial", 1);
    public static readonly KeywordType ThickHide = new KeywordType("thick hide", 1);
    public static readonly KeywordType Unearthed = new KeywordType("unearthed", 1);
    public static readonly KeywordType Crush = new KeywordType("crush", 1);
    public static readonly KeywordType Venomous = new KeywordType("venomous", 1);

    public static readonly KeywordType Poisonous = new KeywordType("poisonous", 1);
    public static readonly KeywordType Repair = new KeywordType("repair", 1);
    public static readonly HashSet<KeywordType> AllKeywords = new HashSet<KeywordType>() {
        Amphibious,
        Apex,
        Aquatic,
        AquaticAmbush,
        Bleed,
        BoneCollector,
        Camo,
        CorrosiveSpit,
        Crush,
        DeathThroes,
        Decompose,
        Devastate,
        DoubleBiomass,
        DoubleStrike,
        Fearsome,
        Feeder,
        Flying,
        Frenzied,
        Gorge,
        Grappler,
        Haste,
        Herd,
        Hunter,
        Immune,
        Intimidate,
        KeenEyes,
        Nesting,
        PackAnimal,
        Poisonous,
        Prowler,
        Puncture,
        Reach,
        Regeneration,
        Repair,
        Runner,
        Scavenge,
        Spiked,
        Stampede,
        SwallowWhole,
        Symbiosis,
        Territorial,
        ThickHide,
        Unearthed,
        Venomous
    };

    public static bool isValidKeyword(String keyword)
    {
        keyword = keyword.ToLower();
        return AllKeywords.Contains(new KeywordType(keyword, 1));
    }
}
