public sealed class SecondWindEndTurnEffect : PendingEffect
{
    private readonly CardInstance _host;

    public SecondWindEndTurnEffect(CardInstance adaptation, CardInstance host, PlayerState controller) : base(adaptation, controller)
    {
        _host = host;
    }
    public override string GetDisplaySummary()
    {
        return "Second Wind untaps the dinosaur that attacked this turn.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!game.Board.IsCardInPlay(_host) || !_host.IsTapped())
        {
            return true;
        }

        return _host.UntapCard();
    }
}
