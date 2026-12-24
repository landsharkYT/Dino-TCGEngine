public sealed class FeedingFrenzyInstantEffect : TargetedInstantEffect
{
    public FeedingFrenzyInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (!TryGetLegalLivingDinosaurController(game, target, out _))
        {
            return false;
        }
        return target.HasTrait(Traits.Carnivore);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        int currentTurn = game.GetTurnCount;
        return target.AddTemporaryKeywordModifier(new KeywordType(Keywords.Gorge.Name, 1), currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn);
    }
}