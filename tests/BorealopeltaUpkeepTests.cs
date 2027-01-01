using Xunit;

public sealed class BorealopeltaUpkeepTests
{
    [Fact]
    public void AttackingPreventsCamoRecoveryUntilAfterAnAttackFreeTurn()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState opponent);
        CardInstance borealopelta = AddBorealopelta(game, active);
        Assert.False(borealopelta.IsTapped());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { borealopelta }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(borealopelta.IsCamoActive());
        FinishCombatTurn(game);
        Assert.Same(opponent, game.GetActivePlayer());
        FinishTurnWithoutAttacking(game);

        ResolveBorealopeltaUpkeep(game);
        Assert.True(borealopelta.DidAttackSinceLastTurn());
        Assert.False(borealopelta.IsCamoActive());
        FinishTurnWithoutAttacking(game);
        FinishTurnWithoutAttacking(game);

        Assert.False(borealopelta.IsCamoActive());
        ResolveBorealopeltaUpkeep(game);
        Assert.False(borealopelta.DidAttackSinceLastTurn());
        Assert.True(borealopelta.IsCamoActive());
    }
    [Fact]
    public void BlockingBreaksCamoButDoesNotPreventRecoveryAtTheControllersUpkeep()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance borealopelta = AddBorealopelta(game, defender);
        CardInstance otherBorealopelta = AddBorealopelta(game, active);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains, attack: 1, keywords: new[] { Keywords.Haste });
        Assert.True(otherBorealopelta.BreakCamo());
        Assert.False(borealopelta.IsTapped());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, borealopelta));
        Assert.False(borealopelta.IsCamoActive());
        FinishCombatTurn(game);

        Assert.Same(defender, game.GetActivePlayer());
        ResolveBorealopeltaUpkeep(game);
        Assert.False(borealopelta.DidAttackSinceLastTurn());
        Assert.True(borealopelta.IsCamoActive());
        Assert.False(otherBorealopelta.IsCamoActive());
    }
    [Fact]
    public void UpkeepRechecksTheCamoKeywordBeforeRestoringIt()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out _, out PlayerState defender);
        CardInstance borealopelta = AddBorealopelta(game, defender);
        Assert.True(borealopelta.BreakCamo());
        FinishTurnWithoutAttacking(game);
        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());

        Assert.True(borealopelta.RemoveKeyword(Keywords.Camo.Name, 1));
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.True(borealopelta.AddKeyword(Keywords.Camo.Name, 1));
        Assert.False(borealopelta.IsCamoActive());
    }
    [Fact]
    public void LeavingPlayClearsBothAttackHistoryFlags()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance borealopelta = AddBorealopelta(game, active);
        Assert.True(borealopelta.MarkAttackedThisTurn());
        Assert.True(borealopelta.ResetForTurn());
        Assert.True(borealopelta.DidAttackSinceLastTurn());
        Assert.True(borealopelta.MarkAttackedThisTurn());

        Assert.True(game.Board.SendCardToTarpits(borealopelta));

        Assert.False(borealopelta.DidAttackSinceLastTurn());
        Assert.False(borealopelta.MarkAttackedThisTurn());
        Assert.True(borealopelta.ResetForTurn());
        Assert.False(borealopelta.DidAttackSinceLastTurn());
    }
    private static void ResolveBorealopeltaUpkeep(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.True(game.HasPendingEffects());
        Assert.False(game.AdvancePhase());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.False(game.HasPendingEffects());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    private static void FinishTurnWithoutAttacking(GameInstance game)
    {
        while (game.GetCurrentPhase != GameInstance.GamePhases.Main && game.GetCurrentPhase != GameInstance.GamePhases.Combat)
        {
            Assert.True(game.AdvancePhase());
        }
        if (game.GetCurrentPhase == GameInstance.GamePhases.Main)
        {
            Assert.True(GameTestSetup.AdvanceToCombat(game));
        }
        Assert.True(game.DeclareAttackers(game.GetActivePlayer()!, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        FinishCombatTurn(game);
    }
    private static void FinishCombatTurn(GameInstance game)
    {
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        GameTestSetup.DiscardDownToNine(game);
        Assert.True(game.AdvancePhase());
    }
    private static CardInstance AddBorealopelta(GameInstance game, PlayerState player)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Borealopelta", TestCardIDs.FromInt((int)id), 3, 4, 2, 1, 5, -1, "borealopelta", (int)TribeType.ArmoredDinosaurs, new List<string> { Traits.Herbivore }, new List<KeywordType> { Keywords.Camo })
        {
            AbilityKeys = new[] { "borealopelta-effect" }
        };
        CardInstance borealopelta = new CardInstance(data, id);
        Assert.True(game.Board.AddCardToBoard(player, borealopelta, BiomeType.Plains, Math.Max(1, game.GetTurnCount - 1)));
        return borealopelta;
    }
}
