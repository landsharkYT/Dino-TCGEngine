public sealed class SymbioticParasiteUpkeepEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _host;
    public CardInstance Target => _host;
    bool ITargetedPendingEffect.HasDeclaredTarget => false;
    public SymbioticParasiteUpkeepEffect(CardInstance adaptation, CardInstance host, PlayerState controller) : base(adaptation, controller)
    {
        ArgumentNullException.ThrowIfNull(adaptation);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(controller);
        _host = host;
    }
    public override string GetDisplaySummary()
    {
        return "Symbiotic Parasite: the host loses 1 HP if present, then its controller draws a card.";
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
