public sealed class HerdingCallInstantEffect : TargetedInstantEffect
{
    public HerdingCallInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}
    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (!TryGetLegalLivingDinosaurController(game, target, out _))
        {
            return false;
        }
        return target.HasTrait(Traits.Herbivore);
    }
    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        int defenseBonus = 2;
        string? targetSpeciesKey = target.GetSpeciesKey();
        if (!string.IsNullOrWhiteSpace(targetSpeciesKey) && ControlsAnotherDinosaurOfSameSpecies(game, target, targetSpeciesKey))
        {
            defenseBonus = 4;
        }
        int currentTurn = game.GetTurnCount;
        return target.AddTemporaryStatModifier(TemporaryStat.Defense, defenseBonus, currentTurn, TemporaryStatModifierDuration.EndOfTurn , currentTurn);
    }

    private bool ControlsAnotherDinosaurOfSameSpecies(GameInstance game, CardInstance target, string speciesKey)
    {
        foreach (CardInstance candidate in game.Board.GetCardsControlledBy(Controller))
        {
            if (candidate == target)
            {
                continue;
            }
            if (candidate.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (candidate.GetSpeciesKey() != speciesKey)
            {
                continue;
            }
            return true;
        }
        return false;
    }
}