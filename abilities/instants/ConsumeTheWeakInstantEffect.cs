public sealed class ConsumeTheWeakInstantEffect : TargetedInstantEffect
{
    public CardInstance Sacrifice { get; }

    public ConsumeTheWeakInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target, CardInstance sacrifice) : base(instantCard, controller, target)
    {
        ArgumentNullException.ThrowIfNull(sacrifice);
        Sacrifice = sacrifice;
    }

    public override bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!base.CanPlay(game))
        {
            return false;
        }
        return IsLegalSacrifice(game);
    }

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        if (!IsLegalSacrifice(game))
        {
            return true;
        }
        int healingAmount = Sacrifice.GetMaxHealth();
        if (!game.Board.SendCardToTarpits(Sacrifice))
        {
            return false;
        }
        // The sacrifice can trigger effects that remove or kill the healing target.
        if (!TryGetLegalLivingDinosaurController(game, target, out _))
        {
            return true;
        }
        return game.CardEffects.HealCard(target, healingAmount);
    }

    private bool IsLegalSacrifice(GameInstance game)
    {
        if (Sacrifice == Target)
        {
            return false;
        }
        if (Sacrifice.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!game.Board.IsCardInPlay(Sacrifice))
        {
            return false;
        }
        if (game.Board.GetController(Sacrifice) != Controller)
        {
            return false;
        }
        return Sacrifice.GetCurrentHealth() > 0;
    }
}