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
        if(target == null || amount <= 0)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        return target.ModifyCurrentHealth(amount, false);
    }

    public bool TapCard(CardInstance target){
        if(target == null)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        return target.TapCard();
    }

    public bool AddCounter(CardInstance target, string counterName, int amount)
    {
        if(target == null || string.IsNullOrWhiteSpace(counterName) || amount <= 0)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        return target.AddCounter(counterName, amount);
    }

    public bool RemoveCounter(CardInstance target, string counterName, int amount)
    {
        if (target == null || string.IsNullOrWhiteSpace(counterName) || amount <= 0)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        return target.RemoveCounter(counterName, amount);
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
        if (target == null)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(target))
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
