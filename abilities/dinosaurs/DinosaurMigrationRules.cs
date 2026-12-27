internal sealed class DinosaurMigrationRules
{
    private const string CastoroidesAbilityKey = "castoroides-effect";
    private readonly BoardState _board;

    public DinosaurMigrationRules(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public bool CanMigrateIntoBiome(CardInstance migratingDinosaur, BiomeType destinationBiome)
    {
        if (migratingDinosaur == null || migratingDinosaur.GetCardType() != CardType.Dino || !_board.IsCardInPlay(migratingDinosaur))
        {
            return false;
        }
        PlayerState? migratingController = _board.GetController(migratingDinosaur);
        if (migratingController == null)
        {
            return false;
        }
        foreach (CardInstance resident in _board.GetCardsInBiome(destinationBiome))
        {
            if (!_board.IsCardInPlay(resident) || resident.GetCardType() != CardType.Dino || !resident.GetCurrentAbilityKeys().Contains(CastoroidesAbilityKey, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }
            PlayerState? residentController = _board.GetController(resident);
            if (residentController == null || residentController != migratingController)
            {
                return false;
            }
        }
        return true;
    }
}
