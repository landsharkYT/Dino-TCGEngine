using Xunit;

public sealed class TitanomyrmaTests
{
    private const string AbilityKey = "titanomyrma-effect";

    [Theory]
    [InlineData(3, 2)]
    [InlineData(0, 0)]
    public void AttackPenaltyIsFlooredAtZeroAndRemovedOnDetach(int attack, int expectedAttackWhileAttached)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState owner, out PlayerState hostController);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController, attack: attack);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, owner, host, AbilityKey);

        Assert.Equal(expectedAttackWhileAttached, host.GetCurrentAttack());
        Assert.True(game.Board.SacrificeAttachedAdaptation(host, adaptation));
        Assert.Equal(attack, host.GetCurrentAttack());
    }
    [Fact]
    public void HostUpkeepQueuesDamageWithTheAdaptationOwnerAsController()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState owner, out PlayerState hostController);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController);
        AdaptationAbilityTestFixtures.Attach(game, owner, host, AbilityKey);

        Assert.True(game.AdvancePhase());
        Assert.Same(owner, game.GetActivePlayer());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.False(game.HasPendingEffects());
        Assert.Equal(5, host.GetCurrentHealth());

        GameTestSetup.AdvanceEmptyTurns(game, game.GetTurnCount + 1);
        Assert.Same(hostController, game.GetActivePlayer());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.Single(game.GetPendingEffectViews());
        Assert.Same(hostController, game.GetPriorityPlayer());
        Assert.Equal(5, host.GetCurrentHealth());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(4, host.GetCurrentHealth());
        Assert.Equal(2, host.GetCurrentDefense());
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void LethalUpkeepDamageSendsTheHostAndAdaptationToTheirRespectiveTarpits()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState hostController, out PlayerState owner);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController, maxHealth: 1);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, owner, host, AbilityKey);
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(hostController.Tarpits.Contains(host));
        Assert.True(owner.Tarpits.Contains(adaptation));
        Assert.Null(game.Board.GetController(host));
        Assert.Null(game.Board.GetController(adaptation));
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void PendingUpkeepDamageDoesNothingWhenTheHostLeavesPlay()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState hostController, out PlayerState owner);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController);
        AdaptationAbilityTestFixtures.Attach(game, owner, host, AbilityKey);
        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());
        Assert.True(game.Board.SendCardToTarpits(host));
        int healthAfterLeaving = host.GetCurrentHealth();

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(healthAfterLeaving, host.GetCurrentHealth());
        Assert.True(hostController.Tarpits.Contains(host));
        Assert.False(game.HasPendingEffects());
    }
}
