public sealed class ToxicSporesInstantEffect : InstantEffect
{
    public ToxicSporesInstantEffect(CardInstance instantCard, PlayerState controller) : base(instantCard, controller){}

    public override bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!base.CanPlay(game))
        {
            return false;
        }
        if (game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (game.GetCurrentPhase == GameInstance.GamePhases.End || game.GetCurrentPhase == GameInstance.GamePhases.Cleanup)
        {
            return false;
        }
        return true;
    }
    protected override bool ResolveInstant(GameInstance game)
    {
        return game.ScheduleToxicSporesEffect();
    }
}