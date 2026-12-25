public sealed class RapidCellDivisionUpkeepEffect : PendingEffect
{
    private readonly CardInstance _host;
    public RapidCellDivisionUpkeepEffect(CardInstance adaptation, CardInstance host, PlayerState controller) : base(adaptation, controller)
    {
        ArgumentNullException.ThrowIfNull(adaptation);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(controller);
        _host = host;
    }

    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!game.Board.IsCardInPlay(_host))
        {
            return true;
        }
        return _host.ModifyCurrentHealth(2, allowExceedingMax: false);
    }
}