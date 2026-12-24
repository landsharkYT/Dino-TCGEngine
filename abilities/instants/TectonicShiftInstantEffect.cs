public sealed class TectonicShiftInstantEffect : TargetedInstantEffect
{
    public TectonicShiftInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return game.Board.IsCurrentPhenomenon(target);
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        if (!game.Board.DestroyCurrentPhenomenon())
        {
            return false;
        }

        if (!ControlsDinosaurSizeEightOrGreater(game))
        {
            return true;
        }

        return game.ResolveEffectDraw(Controller);
    }
    private bool ControlsDinosaurSizeEightOrGreater(GameInstance game)
    {
        foreach (CardInstance dinosaur in game.Board.GetCardsControlledBy(Controller))
        {
            if (dinosaur.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (!dinosaur.IsInPlay())
            {
                continue;
            }
            if (dinosaur.GetCurrentSize() >= 8)
            {
                return true;
            }
        }
        return false;
    }
}