public sealed class PseudopulexUpkeepEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _adaptation;
    private readonly CardInstance _host;

    public CardInstance Target => _host;
    bool ITargetedPendingEffect.HasDeclaredTarget => false;
    public PseudopulexUpkeepEffect(CardInstance adaptation, CardInstance host, PlayerState adaptationOwner) : base(adaptation, adaptationOwner)
    {
        ArgumentNullException.ThrowIfNull(adaptation);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(adaptationOwner);

        _adaptation = adaptation;
        _host = host;
    }
    public override string GetDisplaySummary()
    {
        return "Pseudopulex: its host takes increasing damage at the start of its controller's turn.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (!game.Board.IsCardInPlay(_host) ||
            _adaptation.GetCurrentZoneName() != CardZones.Attached ||
            !_host.GetAttachedCards().Contains(_adaptation))
        {
            return true;
        }

        int damage = _adaptation.GetPseudopulexNextDamage();
        if (!_host.ModifyCurrentHealthWithoutDeathResolution(-damage, false))
        {
            return false;
        }

        _adaptation.AdvancePseudopulexDamage();
        if (_host.GetCurrentHealth() <= 0)
        {
            return game.Board.ResolveLethalCard(_host);
        }

        return true;
    }
}
