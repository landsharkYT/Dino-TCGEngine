public class ActivatedAbilityResolver
{
    private readonly GameInstance _game;

    public ActivatedAbilityResolver(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
    }

    public bool CanUseDinosaurAbility(PlayerState player, CardInstance source)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (player == null || source == null)
        {
            return false;
        }
        if (!_game.ControlsCard(player, source))
        {
            return false;
        }
        if (!source.CanActOnTurn(_game.GetTurnCount))
        {
            return false;
        }
        bool canUseDuringMain = _game.GetCurrentPhase == GameInstance.GamePhases.Main && _game.GetActivePlayer() == player && !_game.HasPendingEffects();
        bool canUseAtInstantSpeed = _game.IsResponseWindowOpen() && _game.GetPriorityPlayer() == player && (source.HasKeyword(Keywords.Haste.Name) || source.HasKeyword(Keywords.Prowler.Name));
        return canUseDuringMain || canUseAtInstantSpeed;
    }

    public bool UseRepair(PlayerState player, CardInstance source, CardInstance target)
    {
        if (target == null)
        {
            return false;
        }
        if (!CanUseDinosaurAbility(player, source))
        {
            return false;
        }
        if (_game.Board.GetController(target) != player)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(source) || !_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        int repairLevel = source.GetKeywordLevel(Keywords.Repair.Name);
        if (repairLevel <= 0)
        {
            return false;
        }
        if (source.GetCurrentBiome() != target.GetCurrentBiome())
        {
            return false;
        }
        return _game.CardEffects.RepairArmor(target, repairLevel);
    }

    public bool UseRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        if (!CanUseDinosaurAbility(player, card))
        {
            return false;
        }
        if (!_game.Board.MigrateWithRunner(player, card, destination))
        {
            return false;
        }
        _game.CombatResolver.UpdateBeachedCombatRemoval(_game.CombatState);
        _game.CheckWinCondition();
        return true;
    }

    public bool UseScavenge(PlayerState player, CardInstance source, CardInstance target)
    {
        if (!CanUseDinosaurAbility(player, source))
        {
            return false;
        }
        if (target == null)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(source))
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.Scavenge.Name))
        {
            return false;
        }
        if (source.HasUsedScavengeThisTurn())
        {
            return false;
        }
        // Remove the selected card from the player's Tarpits.
        CardInstance? removedCard = player.Tarpits.SearchAndRemove(card => card == target);
        if (removedCard == null)
        {
            return false;
        }
        if (!removedCard.SendToExile())
        {
            player.Tarpits.Push(removedCard);
            return false;
        }
        if (!source.Scavenge())
        {
            removedCard.SendToTarpits();
            player.Tarpits.Push(removedCard);
            return false;
        }
        player.Exile.Push(removedCard);
        return true;
    }
}