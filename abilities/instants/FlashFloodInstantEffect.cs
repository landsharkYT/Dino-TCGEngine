public sealed class FlashFloodInstantEffect : InstantEffect
{
    public BiomeType SelectedBiome { get; }

    public FlashFloodInstantEffect(CardInstance instantCard, PlayerState controller, BiomeType selectedBiome) : base(instantCard, controller)
    {
        SelectedBiome = selectedBiome;
    }
    public override bool CanPlay(GameInstance game)
    {
        if (!base.CanPlay(game))
        {
            return false;
        }
        return SelectedBiome == BiomeType.Wetlands || Biome.AreAdjacent(BiomeType.Wetlands, SelectedBiome);
    }

    protected override bool ResolveInstant(GameInstance game)
    {
        foreach (CardInstance card in game.Board.GetCardsInBiome(SelectedBiome))
        {
            if (!card.IsInPlay() || card.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (card.HasTrait(Traits.Flying) || card.IsTapped())
            {
                continue;
            }
            card.TapCard();
        }
        return true;
    }
}