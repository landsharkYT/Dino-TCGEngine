public sealed class AdrenalineSurgeInstantEffect : TargetedInstantEffect
{
    public AdrenalineSurgeInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        if (target.IsTapped() && !target.UntapCard())
        {
            return false;
        }
        int currentTurn = game.GetTurnCount;
        bool addedHaste = target.AddTemporaryKeywordModifier(new KeywordType(Keywords.Haste.Name, 1), currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn);
        if (!addedHaste)
        {
            return false;
        }
        return target.AddTemporaryKeywordModifier(new KeywordType(Keywords.Frenzied.Name, 1), currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn);
    }
}