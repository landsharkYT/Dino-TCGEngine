public sealed class PurussaurusEntryDamageEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _target;
    public CardInstance Target => _target;
    bool ITargetedPendingEffect.HasDeclaredTarget => false;

    public PurussaurusEntryDamageEffect(CardInstance purussaurus, CardInstance target, PlayerState controller) : base(purussaurus, controller)
    {
        ArgumentNullException.ThrowIfNull(purussaurus);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(controller);

        _target = target;
    }
    public override string GetDisplaySummary()
    {
        return "Purussaurus entry trigger: target loses 1 HP if still in play.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (!game.Board.IsCardInPlay(_target))
        {
            return true;
        }
        if (_target.GetCardType() != CardType.Dino)
        {
            return true;
        }
        if (!_target.ModifyCurrentHealthWithoutDeathResolution(-1, false))
        {
            return false;
        }
        if (_target.GetCurrentHealth() > 0)
        {
            return true;
        }
        return game.Board.ResolveLethalCard(_target);
    }
}
