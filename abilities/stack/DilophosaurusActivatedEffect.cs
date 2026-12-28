public sealed class DilophosaurusActivatedEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _target;
    private readonly BiomeType _declaredBiome;

    public CardInstance Target => _target;
    public DilophosaurusActivatedEffect(CardInstance source, PlayerState controller, CardInstance target) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(target);
        _target = target;
        _declaredBiome = source.GetCurrentBiome();
    }
    public override string GetDisplaySummary()
    {
        return "Put one Poison counter on the target dinosaur.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (Source == null || !game.Board.IsCardInPlay(Source) || !game.Board.IsCardInPlay(_target) || _target.GetCurrentBiome() != _declaredBiome)
        {
            return true;
        }
        PlayerState? targetController = game.Board.GetController(_target);
        if (targetController == null)
        {
            return true;
        }
        if (targetController != Controller && !game.Board.CanTargetCard(Source, _target))
        {
            return true;
        }
        if (_target.HasKeyword(Keywords.Immune.Name))
        {
            return true;
        }
        if (!_target.AddCounter(Counters.Poison.Name, 1))
        {
            return false;
        }
        if (_target.IsInTarpits())
        {
            return game.Board.CollectCardsSentToTarpits();
        }
        return true;
    }
}
