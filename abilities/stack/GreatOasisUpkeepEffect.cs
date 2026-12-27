public sealed class GreatOasisUpkeepEffect : PendingEffect
{
    public GreatOasisUpkeepEffect(CardInstance phenomenon, PlayerState upkeepPlayer) : base(phenomenon, upkeepPlayer)
    {
        ArgumentNullException.ThrowIfNull(phenomenon);
        ArgumentNullException.ThrowIfNull(upkeepPlayer);
    }
    public override string GetDisplaySummary()
    {
        return "Dinosaurs in Wetlands and Plains heal 1 HP.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        foreach (CardInstance dinosaur in game.Board.CardsInPlay)
        {
            if (dinosaur.GetCardType() != CardType.Dino)
            {
                continue;
            }
            BiomeType biome = dinosaur.GetCurrentBiome();
            if (biome != BiomeType.Wetlands && biome != BiomeType.Plains)
            {
                continue;
            }
            if (!dinosaur.ModifyCurrentHealth(1, allowExceedingMax: false))
            {
                return false;
            }
        }
        return true;
    }
}
