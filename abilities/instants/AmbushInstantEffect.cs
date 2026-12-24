public sealed class AmbushInstantEffect : TargetedInstantEffect
{
    public AmbushInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller, target){}

    public override bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        BiomeType targetBiome = Target.GetCurrentBiome();
        if (!IsAmbushBiome(targetBiome))
        {
            return false;
        }
        return HasFriendlyDinosaurInBiome(game, targetBiome);
    }

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        if (game.GetCurrentPhase != GameInstance.GamePhases.Combat)
        {
            return false;
        }
        GameInstance.CombatStep combatStep = game.CombatState.Step;
        if (combatStep != GameInstance.CombatStep.DeclareBlockers && combatStep != GameInstance.CombatStep.Damage)
        {
            return false;
        }
        if (!game.CombatState.Attackers.Contains(target))
        {
            return false;
        }
        if (!game.Board.IsCardInPlay(target) || target.GetCardType() != CardType.Dino || target.GetCurrentHealth() <= 0)
        {
            return false;
        }
        PlayerState? targetController = game.Board.GetController(target);
        if (targetController == null || targetController == Controller)
        {
            return false;
        }
        if (target.IsCamoActive())
        {
            return false;
        }
        return IsAmbushBiome(target.GetCurrentBiome());
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        int currentTurn = game.GetTurnCount;
        bool suppressedApex = target.AddTemporaryKeywordModifier(Keywords.Apex.Name, 0, currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn);
        if (!suppressedApex)
        {
            return false;
        }
        return target.AddTemporaryKeywordModifier( Keywords.Camo.Name, 0, currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn);
    }

    private bool HasFriendlyDinosaurInBiome(GameInstance game, BiomeType biome)
    {
        foreach (CardInstance card in game.Board.GetCardsControlledBy(Controller))
        {
            if (card.GetCardType() == CardType.Dino && card.IsInPlay() && card.GetCurrentHealth() > 0 && card.GetCurrentBiome() == biome)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAmbushBiome(BiomeType biome)
    {
        return biome == BiomeType.Plains || biome == BiomeType.Wetlands;
    }
}