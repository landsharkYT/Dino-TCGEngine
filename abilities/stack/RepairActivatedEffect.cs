public sealed class RepairActivatedEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _target;
    private readonly BiomeType _declaredBiome;
    private readonly int _repairLevel;

    public CardInstance Target => _target;
    public RepairActivatedEffect(CardInstance source, PlayerState controller, CardInstance target, int repairLevel) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(target);
        if (repairLevel <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(repairLevel));
        }
        _target = target;
        _declaredBiome = source.GetCurrentBiome();
        _repairLevel = repairLevel;
    }
    public override string GetDisplaySummary()
    {
        return $"Repair {_repairLevel}: restore the target's armor.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!game.Board.IsCardInPlay(_target) || game.Board.GetController(_target) != Controller || _target.GetCurrentBiome() != _declaredBiome)
        {
            return true;
        }
        return game.CardEffects.RepairArmor(_target, _repairLevel);
    }
}
