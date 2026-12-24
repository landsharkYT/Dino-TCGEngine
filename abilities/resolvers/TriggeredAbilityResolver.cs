public class TriggeredAbilityResolver
{
    private readonly GameInstance _game;
    public TriggeredAbilityResolver(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
    }

    public bool ResolveCardEnteredPlay(CardEnteredPlayEvent entryEvent)
    {
        if(entryEvent == null)
        {
            return false;
        }
        if(entryEvent.Source == null || entryEvent.Controller == null)
        {
            return false;
        }
        CardInstance card = entryEvent.Source;
        PlayerState player = entryEvent.Controller;
        CardInstance? target = entryEvent.Target;
        if(card.HasKeyword(Keywords.Symbiosis.Name) && target != null)
        {
            _game.Board.ResolveSymbiosisEntry(player, card, target);

        }
        if(card.HasKeyword(Keywords.SwallowWhole.Name) && target != null)
        {
            _game.Board.ResolveSwallowWhole(card, target);
        }
        if(card.HasKeyword(Keywords.Intimidate.Name) && target != null)
        {
            _game.Board.ResolveIntimidate(card, target, _game.GetTurnCount);
        }
        _game.CheckWinCondition();
        return true;
    }
}