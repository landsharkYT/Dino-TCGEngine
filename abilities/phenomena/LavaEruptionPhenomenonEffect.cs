public sealed class LavaEruptionPhenomenonEffect
{
    public bool Resolve(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        foreach (CardInstance dinosaur in board.GetCardsInPlay())
        {
            if (dinosaur.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (dinosaur.GetCurrentBiome() == BiomeType.Scorched_Earth)
            {
                if (!board.SendCardToTarpits(dinosaur))
                {
                    return false;
                }
                continue;
            }
            // Apply HP loss directly so DEF does not reduce the 4 damage.
            if (!dinosaur.ModifyCurrentHealthWithoutDeathResolution(
                    -4,
                    allowExceedingMax: false))
            {
                return false;
            }
            if (dinosaur.GetCurrentHealth() <= 0 &&
                !board.ResolveLethalCard(dinosaur))
            {
                return false;
            }
        }
        return true;
    }
}