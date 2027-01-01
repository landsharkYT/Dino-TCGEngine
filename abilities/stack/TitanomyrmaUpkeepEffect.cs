public sealed class TitanomyrmaUpkeepEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _host;

    public CardInstance Target => _host;
    bool ITargetedPendingEffect.HasDeclaredTarget => false;
    public TitanomyrmaUpkeepEffect(CardInstance adaptation, CardInstance host, PlayerState adaptationOwner) : base(adaptation, adaptationOwner)
    {
        ArgumentNullException.ThrowIfNull(host);
        _host = host;
    }
    public override string GetDisplaySummary()
    {
        return "Titanomyrma: its host loses 1 HP during the host controller's Upkeep.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (!game.Board.IsCardInPlay(_host))
        {
            return true;
        }

        if (!_host.ModifyCurrentHealthWithoutDeathResolution(-1, false))
        {
            return false;
        }

        if (_host.GetCurrentHealth() <= 0)
        {
            return game.Board.ResolveLethalCard(_host);
        }

        return true;
    }
}
