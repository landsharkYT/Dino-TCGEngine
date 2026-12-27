public sealed class BeachedUpkeepEffect : PendingEffect
{
    private readonly CardInstance _dinosaur;

    public BeachedUpkeepEffect(CardInstance dinosaur, PlayerState controller) : base(dinosaur, controller)
    {
        ArgumentNullException.ThrowIfNull(dinosaur);
        ArgumentNullException.ThrowIfNull(controller);
        _dinosaur = dinosaur;
    }
    public override string GetDisplaySummary()
    {
        return "If still Beached, this dinosaur loses 1 HP.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!game.Board.IsCardInPlay(_dinosaur))
        {
            return true;
        }
        if (!game.Board.IsBeached(_dinosaur))
        {
            return true;
        }
        if (!_dinosaur.ModifyCurrentHealthWithoutDeathResolution(-1, false))
        {
            return false;
        }
        if (_dinosaur.GetCurrentHealth() > 0)
        {
            return true;
        }
        return game.Board.ResolveLethalCard(_dinosaur);
    }
}
