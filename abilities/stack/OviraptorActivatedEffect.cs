public sealed class OviraptorActivatedEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _target;
    private readonly BiomeType _declaredBiome;
    private readonly int _bonus;
    private readonly int _activatedOnTurn;

    public CardInstance Target => _target;
    public OviraptorActivatedEffect(CardInstance source, PlayerState controller, CardInstance target, int bonus, int activatedOnTurn) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(target);
        _target = target;
        _declaredBiome = source.GetCurrentBiome();
        _bonus = bonus;
        _activatedOnTurn = activatedOnTurn;
    }
    public override string GetDisplaySummary()
    {
        return "Transfer Oviraptor's current Bone Collector DEF bonus.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (Source == null || !game.Board.IsCardInPlay(Source) || !game.Board.IsCardInPlay(_target) || game.Board.GetController(_target) != Controller || _target.GetCurrentBiome() != _declaredBiome)
        {
            return true;
        }
        int expirationTurn = _activatedOnTurn + 2;
        if (_bonus > 0 && !_target.AddTemporaryStatModifier(TemporaryStat.Defense, _bonus, _activatedOnTurn, TemporaryStatModifierDuration.StartOfTurn, expirationTurn, TemporaryStatModifierOperation.Add, Source.GetInstanceID()))
        {
            return false;
        }
        if (!Source.AddTemporaryKeywordModifier(Keywords.BoneCollector.Name, 0, _activatedOnTurn, TemporaryStatModifierDuration.StartOfTurn, expirationTurn))
        {
            if (_bonus > 0)
            {
                _target.RemoveTemporaryStatModifiersAppliedBy(Source.GetInstanceID());
            }
            return false;
        }
        return true;
    }
}
