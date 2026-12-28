public sealed class CorythosaurusActivatedEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _target;
    private readonly BiomeType _destination;

    public CardInstance Target => _target;
    public CorythosaurusActivatedEffect(CardInstance source, PlayerState controller, CardInstance target, BiomeType destination) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(target);
        _target = target;
        _destination = destination;
    }
    public override string GetDisplaySummary()
    {
        return $"Migrate the chosen Herbivore to {_destination}.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!game.Board.IsCardInPlay(_target) || game.Board.GetController(_target) != Controller || !_target.HasTrait(Traits.Herbivore))
        {
            return true;
        }
        if (!Biome.AreAdjacent(_target.GetCurrentBiome(), _destination))
        {
            return true;
        }
        // CardEffects queues migration triggers. GameInstance handles combat cleanup and win checks.
        game.CardEffects.MigrateCard(_target, _destination);
        return true;
    }
}
