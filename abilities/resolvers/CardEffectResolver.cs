public class CardEffectResolver
{
    private readonly GameInstance _game;

    public CardEffectResolver(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
    }
    public bool HealCard(CardInstance target, int amount)
    {
        if (target == null || amount <= 0)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        return target.ModifyCurrentHealth(amount, false);
    }
    public bool RepairArmor(CardInstance target, int amount)
    {
        if (target == null || amount <= 0)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        return target.RepairArmor(amount);
    }
    public bool MoveBeachedAquaticToWetlands(CardInstance target)
    {
        if (target == null || !_game.Board.IsBeached(target))
        {
            return false;
        }

        BiomeType previousBiome = target.GetCurrentBiome();
        if (!_game.Board.MoveBeachedAquaticToWetlands(target))
        {
            return false;
        }

        _game.ResolveSuccessfulDinosaurMigration(target, previousBiome, BiomeType.Wetlands);
        return true;
    }
    public bool MigrateCard(CardInstance target, BiomeType destination)
    {
        if (target == null || !_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        BiomeType previousBiome = target.GetCurrentBiome();
        if (!_game.Board.MigrateCardByEffect(target, destination))
        {
            return false;
        }
        _game.ResolveSuccessfulDinosaurMigration(target, previousBiome, destination);
        return true;
    }
    public bool MoveWetlandsDinosaurToLand(CardInstance target, BiomeType destination)
    {
        if (!_game.Board.CanMoveWetlandsDinosaurToLandByEffect(target, destination))
        {
            return false;
        }

        BiomeType previousBiome = target.GetCurrentBiome();

        if (!_game.Board.MoveWetlandsDinosaurToLandByEffect(target, destination))
        {
            return false;
        }

        _game.ResolveSuccessfulDinosaurMigration(target, previousBiome, destination);
        return true;
    }
}
