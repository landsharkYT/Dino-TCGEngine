public sealed class CorneredBeastInstantEffect : TargetedInstantEffect
{
    public CorneredBeastInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        if (target.GetCurrentHealth() > 2)
        {
            return true;
        }
        int currentTurn = game.GetTurnCount;
        bool addedPuncture = target.AddTemporaryKeywordModifier(new KeywordType(Keywords.Puncture.Name, 1), currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn);
        if (!addedPuncture)
        {
            return false;
        }
        return target.AddTemporaryKeywordModifier(new KeywordType(Keywords.DoubleStrike.Name, 1), currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn);
    }
}