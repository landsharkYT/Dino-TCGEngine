public sealed record DatabaseCardDefinition
{
    public string Slug {get; init;} = "";
    public string Name {get; init;} = "";
    public string CardType {get; init;} = "";
    public string Status {get; init;} = "";
    public int BiomassCost {get; init; }
    public int? MaxHealth {get; init; }
    public int? Attack {get; init; }
    public int? Defense {get; init; }
    public int? Size {get; init; }
    public List<int> BoosterPackNumbers { get; init; } = new();
    public string? SpeciesName {get; init; }
    public string? SpeciesFamily {get; init; }
    public string? TribeName { get; init; }
    public string? RulesText {get; init; }
    public string? FlavorText {get; init; }
    public string? ArtUrl {get; init; }
    public string? Artist {get; init; }
    public Guid CardID { get; init; }
    public List<DatabaseFeatureDefinition> Features {get; init; } = new();
}

public sealed record DatabaseFeatureDefinition
{
    public string Slug {get; init;} = "";
    public string Name {get; init;} = "";
    public int? Value {get; init;}
}