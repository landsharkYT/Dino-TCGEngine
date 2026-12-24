public sealed class ApexRoarInstantEffect : InstantEffect, ITargetedPendingEffect
{
    public CardInstance Target { get; }

    public ApexRoarInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller)
    {
        ArgumentNullException.ThrowIfNull(target);
        Target = target;
    }
    public override bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!IsValidCarnivoreTarget(game))
        {
            return false;
        }
        return game.CanRedirectTopPendingInstant(Controller);
    }

    protected override bool ResolveInstant(GameInstance game)
    {
        if (!IsValidCarnivoreTarget(game))
        {
            return true;
        }
        game.TryRedirectTopPendingInstantTarget(Controller, Target);
        return true;
    }

    private bool IsValidCarnivoreTarget(GameInstance game)
    {
        if (Target.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!Target.HasTrait(Traits.Carnivore))
        {
            return false;
        }
        if (!game.Board.IsCardInPlay(Target))
        {
            return false;
        }
        if (Target.GetCurrentHealth() <= 0)
        {
            return false;
        }
        return game.Board.GetController(Target) == Controller;
    }
}