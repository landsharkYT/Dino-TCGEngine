public sealed class RunnerActivatedEffect : PendingEffect
{
    private readonly BiomeType _destination;

    public RunnerActivatedEffect(CardInstance source, PlayerState controller, BiomeType destination) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        _destination = destination;
    }
    public override string GetDisplaySummary()
    {
        return $"Migrate the Runner to {_destination}.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (Source == null || !game.Board.IsCardInPlay(Source) || game.Board.GetController(Source) != Controller)
        {
            return true;
        }
        if (!Biome.AreAdjacent(Source.GetCurrentBiome(), _destination))
        {
            return true;
        }
        // An illegal move resolves without retrying the effect.
        game.CardEffects.MigrateCard(Source, _destination);
        return true;
    }
}
