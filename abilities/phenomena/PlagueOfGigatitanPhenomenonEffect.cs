public sealed class PlagueOfGigatitanPhenomenonEffect
{
    public bool Resolve(GameInstance game, PlayerState controller)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(controller);

        BiomeType[] biomes =
        {
            BiomeType.Tundra,
            BiomeType.Wetlands,
            BiomeType.Plains,
            BiomeType.Scorched_Earth
        };

        foreach (BiomeType biome in biomes)
        {
            CardInstance? token = game.SummonDinosaurToken(controller, biome, GigatitanToken.Create);
            if (token == null)
            {
                return false;
            }
        }

        int currentTurn = game.GetTurnCount;
        foreach (CardInstance dinosaur in game.Board.GetCardsInPlay())
        {
            if (dinosaur.GetCardType() != CardType.Dino || game.Board.GetController(dinosaur) == controller)
            {
                continue;
            }

            if (!dinosaur.AddTemporaryStatModifier(TemporaryStat.Attack, -1, currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn))
            {
                return false;
            }
        }

        return true;
    }
}
