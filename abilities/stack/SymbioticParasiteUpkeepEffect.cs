public sealed class SymbioticParasiteUpkeepEffect : PendingEffect
{
    private readonly CardInstance _host;
    public SymbioticParasiteUpkeepEffect(CardInstance adaptation, CardInstance host, PlayerState controller) : base(adaptation, controller)
    {
        ArgumentNullException.ThrowIfNull(adaptation);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(controller);
        _host = host;
    }

    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (game.Board.IsCardInPlay(_host))
        {
            if (!_host.ModifyCurrentHealthWithoutDeathResolution(-1, false))
            {
                return false;
            }
            if (_host.GetCurrentHealth() <= 0 && !game.Board.ResolveLethalCard(_host))
            {
                return false;
            }
        }
        return game.ResolveEffectDraw(Controller);
    }
}