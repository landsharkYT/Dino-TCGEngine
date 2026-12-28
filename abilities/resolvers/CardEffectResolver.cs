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
}
