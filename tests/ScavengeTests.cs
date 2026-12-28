using System.Reflection;
using Xunit;

internal static partial class SmokeTests
{
    private static bool TryUseScavenge(GameInstance game, PlayerState player, CardInstance source, CardInstance target)
    {
        MethodInfo? method = typeof(GameInstance).GetMethod("UseScavenge", new[] { typeof(PlayerState), typeof(CardInstance), typeof(CardInstance) });

        if (method == null)
        {
            return false;
        }

        try
        {
            return method.Invoke(game, new object[] { player, source, target }) is bool result && result;
        }
        catch (TargetInvocationException)
        {
            return false;
        }
    }
    private static (GameInstance game, PlayerState player, CardInstance source, CardInstance target) CreateScavengeGame(bool withKeyword = true)
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var source = player.Hand.Peek();
        Check(player.AddBiomass(10) && game.PlayCard(player, source, BiomeType.Tundra), "The Scavenge source should enter play.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        if (withKeyword)
        {
            Check(source.AddKeyword(Keywords.Scavenge.Name, 1), "The source should gain Scavenge for the fixture.");
        }

        var target = Instance(25000);
        Check(target.SendToTarpits() && player.AddCardToTarpits(target), "The selected card should begin in the controller's tarpits.");
        Check(source.ModifyCurrentHealthWithoutDeathResolution(-3, false), "The source should begin damaged but still in play.");
        return (game, player, source, target);
    }
    private static void ScavengeHealsAndExilesSmoke()
    {
        var fixture = CreateScavengeGame();
        Check(fixture.source.GetCurrentHealth() == 2 && fixture.target.GetCurrentZoneName() == CardZones.Tarpits, "The Scavenge fixture should be damaged with its target in the tarpits.");
        Check(TryUseScavenge(fixture.game, fixture.player, fixture.source, fixture.target), "Scavenge should queue its healing effect.");
        Check(fixture.source.GetCurrentHealth() == 2 && fixture.source.HasUsedScavengeThisTurn(), "Activation should mark Scavenge used and leave HP unchanged.");
        Check(fixture.target.GetCurrentZoneName() == "exile" && fixture.player.Tarpits.Size() == 0 && fixture.player.Exile.Size() == 1, "Activation should exile exactly the chosen card.");
        PlayerState opponent = fixture.game.GetNonActivePlayer()!;
        Check(fixture.game.GetPriorityPlayer() == opponent && fixture.game.PassPriority(opponent), "The opponent should get priority first.");
        Check(fixture.source.GetCurrentHealth() == 2, "The first pass should leave HP unchanged.");
        Check(fixture.game.PassPriority(fixture.player) && fixture.source.GetCurrentHealth() == 5, "The second pass should restore Scavenge's source to maximum HP.");
        GameTestSetup.CloseEmptyResponseWindow(fixture.game);
    }
    private static void ScavengeRestrictionsSmoke()
    {
        var noKeyword = CreateScavengeGame(false);
        Check(!TryUseScavenge(noKeyword.game, noKeyword.player, noKeyword.source, noKeyword.target) && noKeyword.source.GetCurrentHealth() == 2 && noKeyword.target.GetCurrentZoneName() == CardZones.Tarpits, "A source without Scavenge should be rejected without changing either card.");

        var outsideMain = CreateScavengeGame();
        Check(GameTestSetup.AdvanceToCombat(outsideMain.game) && !TryUseScavenge(outsideMain.game, outsideMain.player, outsideMain.source, outsideMain.target) && outsideMain.source.GetCurrentHealth() == 2 && outsideMain.target.GetCurrentZoneName() == CardZones.Tarpits, "Scavenge should be rejected outside Main without changing either card.");

        var duringPriority = CreateScavengeGame();
        Check(duringPriority.source.AddKeyword(Keywords.Haste.Name, 1) && duringPriority.game.OpenResponseWindow(duringPriority.player), "The source should have Haste and response priority.");
        Check(!TryUseScavenge(duringPriority.game, duringPriority.player, duringPriority.source, duringPriority.target) && !duringPriority.source.HasUsedScavengeThisTurn() && duringPriority.player.Tarpits.Contains(duringPriority.target), "Scavenge should require normal Main timing even with Haste.");

        var missingTarget = CreateScavengeGame();
        var elsewhere = Instance(25001);
        Check(elsewhere.SendToTarpits() && !TryUseScavenge(missingTarget.game, missingTarget.player, missingTarget.source, elsewhere) && missingTarget.source.GetCurrentHealth() == 2 && missingTarget.target.GetCurrentZoneName() == CardZones.Tarpits && elsewhere.GetCurrentZoneName() == CardZones.Tarpits, "A target not in the controller's tarpits should be rejected and preserve both cards.");
    }
    private static void ScavengeControllerAndTurnSmoke()
    {
        var fixture = CreateScavengeGame();
        var opponent = new PlayerState(new Deck());
        var opponentTarget = Instance(25002);
        Check(opponentTarget.SendToTarpits() && opponent.AddCardToTarpits(opponentTarget), "The opponent should have an independent tarpits card.");
        Check(!TryUseScavenge(fixture.game, opponent, fixture.source, fixture.target) && fixture.source.GetCurrentHealth() == 2 && fixture.target.GetCurrentZoneName() == CardZones.Tarpits, "Only the source controller should be able to use Scavenge.");

        Check(TryUseScavenge(fixture.game, fixture.player, fixture.source, fixture.target), "The controller should be able to use Scavenge once.");
        BeachedTestFixtures.ResolveTopEffect(fixture.game);
        GameTestSetup.CloseEmptyResponseWindow(fixture.game);
        var secondTarget = Instance(25003);
        Check(secondTarget.SendToTarpits() && fixture.player.AddCardToTarpits(secondTarget) && fixture.source.ModifyCurrentHealthWithoutDeathResolution(-2, false) && !TryUseScavenge(fixture.game, fixture.player, fixture.source, secondTarget), "Scavenge should not be usable twice in one turn.");
    }
    private static void ScavengeCapAndResetSmoke()
    {
        var fixture = CreateScavengeGame();
        Check(fixture.source.ModifyCurrentHealthWithoutDeathResolution(20, false) && fixture.source.GetCurrentHealth() == 5, "The source should already be capped at maximum HP when fully healed.");
        Check(TryUseScavenge(fixture.game, fixture.player, fixture.source, fixture.target), "Scavenge should be usable at full health.");
        BeachedTestFixtures.ResolveTopEffect(fixture.game);
        GameTestSetup.CloseEmptyResponseWindow(fixture.game);
        Check(fixture.source.GetCurrentHealth() == 5, "Scavenge should keep HP at its maximum.");

        var resetTarget = Instance(25004);
        Check(resetTarget.SendToTarpits() && fixture.player.AddCardToTarpits(resetTarget) && fixture.source.ModifyCurrentHealthWithoutDeathResolution(-2, false) && fixture.source.ResetForTurn() && TryUseScavenge(fixture.game, fixture.player, fixture.source, resetTarget), "ResetForTurn should allow Scavenge to be used again.");
        BeachedTestFixtures.ResolveTopEffect(fixture.game);
        Check(fixture.source.GetCurrentHealth() == 5 && resetTarget.GetCurrentZoneName() == "exile", "A reset Scavenge use should heal to maximum and exile its new target.");
    }
}

public sealed class ScavengeActivatedEffectTests
{
    [Fact]
    public void ScavengeKeepsItsCostExiledIfTheSourceLeavesPlay()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Scavenge });
        CardInstance cost = GameEngineCliHarness.Dinosaur();
        Assert.True(cost.SendToTarpits() && fixture.Active.AddCardToTarpits(cost));
        Assert.True(source.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        Assert.True(game.UseScavenge(fixture.Active, source, cost));

        Assert.True(game.Board.SendCardToTarpits(source));
        int healthAfterLeavingPlay = source.GetCurrentHealth();
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.Equal(healthAfterLeavingPlay, source.GetCurrentHealth());
        Assert.True(fixture.Active.Exile.Contains(cost));
        Assert.False(fixture.Active.Tarpits.Contains(cost));
    }
}
