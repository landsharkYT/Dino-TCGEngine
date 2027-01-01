public sealed class SeepingWoundInstantEffect : TargetedInstantEffect
{
    public SeepingWoundInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target)
    {
    }
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (!TryGetLegalLivingDinosaurController(game, target, out PlayerState? targetController))
        {
            return false;
        }
        if (targetController == Controller || !target.HasCounter(Counters.Poison.Name))
        {
            return false;
        }

        foreach (CardInstance dinosaur in game.Board.GetCardsInBiome(target.GetCurrentBiome()))
        {
            if (dinosaur.GetCardType() == CardType.Dino &&
                game.Board.GetController(dinosaur) == Controller &&
                dinosaur.HasKeyword(Keywords.Venomous.Name))
            {
                return true;
            }
        }
        return false;
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        if (target.HasKeyword(Keywords.Immune.Name))
        {
            return true;
        }
        if (!target.AddCounter(Counters.Poison.Name, 1))
        {
            return false;
        }

        return game.Board.CollectCardsSentToTarpits();
    }
}
