using Xunit;

public sealed class ShedSkinTests
{
    [Fact]
    public void ShedSkinGrantsOneHpAndReturnsToItsOwnerAtTheEndOfTheTurn()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState owner);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, owner, BiomeType.Plains, maxHealth: 4);
        CardInstance shedSkin = AdaptationAbilityTestFixtures.Attach(game, owner, host, "shed-skin-effect");
        Assert.Equal(5, host.GetMaxHealth());
        Assert.Equal(5, host.GetCurrentHealth());

        ResolveLethalDamage(game, host);
        Assert.True(host.IsInTarpits());
        Assert.True(owner.Tarpits.Contains(shedSkin));
        Assert.False(owner.Hand.Contains(shedSkin));

        AdvanceToCleanup(game, active, owner);
        Assert.Single(game.GetPendingEffectViews());
        Assert.True(owner.Tarpits.Contains(shedSkin));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(CardZones.Hand, shedSkin.GetCurrentZoneName());
        Assert.True(owner.Hand.Contains(shedSkin));
        Assert.False(owner.Tarpits.Contains(shedSkin));
        Assert.False(active.Hand.Contains(shedSkin));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.AdvancePhase());
        Assert.Same(owner, game.GetActivePlayer());
        AdvanceTurnToMain(game);
        AdvanceToCleanup(game, owner, active);
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void RegenerationKeepsShedSkinAttachedAndSchedulesNoReturn()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, keywords: new[] { Keywords.Regeneration });
        CardInstance shedSkin = AdaptationAbilityTestFixtures.Attach(game, active, host, "shed-skin-effect");
        Assert.True(active.AddBiomass(2));

        ResolveLethalDamage(game, host);
        Assert.True(game.Board.IsCardInPlay(host));
        Assert.Equal(host.GetMaxHealth(), host.GetCurrentHealth());
        Assert.Contains(shedSkin, host.GetAttachedCards());

        AdvanceToCleanup(game, active, opponent);
        Assert.False(game.HasPendingEffects());
        Assert.Equal(CardZones.Attached, shedSkin.GetCurrentZoneName());
    }
    [Fact]
    public void HostLeavingPlayWithoutDyingDoesNotScheduleShedSkin()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance shedSkin = AdaptationAbilityTestFixtures.Attach(game, active, host, "shed-skin-effect");

        Assert.True(game.Board.RemoveCardFromBoard(host));
        Assert.True(host.SendToHand());
        Assert.True(active.Hand.Push(host));
        Assert.True(active.Tarpits.Contains(shedSkin));

        AdvanceToCleanup(game, active, opponent);
        Assert.False(game.HasPendingEffects());
        Assert.True(active.Tarpits.Contains(shedSkin));
    }
    [Fact]
    public void ShedSkinRemainsExiledIfItLeavesTarpitsBeforeEndOfTurn()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance shedSkin = AdaptationAbilityTestFixtures.Attach(game, active, host, "shed-skin-effect");
        ResolveLethalDamage(game, host);

        Assert.Same(shedSkin, active.Tarpits.SearchAndRemove(card => card == shedSkin));
        Assert.True(shedSkin.SendToExile());
        Assert.True(active.Exile.Push(shedSkin));
        AdvanceToCleanup(game, active, opponent);
        Assert.Single(game.GetPendingEffectViews());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.False(game.HasPendingEffects());
        Assert.True(active.Exile.Contains(shedSkin));
        Assert.False(active.Hand.Contains(shedSkin));
    }
    private static void ResolveLethalDamage(GameInstance game, CardInstance host)
    {
        Assert.True(host.ModifyCurrentHealthWithoutDeathResolution(-host.GetCurrentHealth(), false));
        Assert.True(game.Board.ResolveLethalCard(host));
    }
    private static void AdvanceToCleanup(GameInstance game, PlayerState active, PlayerState defender)
    {
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.CommitProposedBlocks(defender));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.End, game.GetCurrentPhase);
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
    }
    private static void AdvanceTurnToMain(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
    }
}
