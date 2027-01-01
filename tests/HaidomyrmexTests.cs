using Xunit;

public sealed class HaidomyrmexTests
{
    private const string AbilityKey = "haidomyrmex-effect";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NormalMigrationTriggersForFriendlyAndEnemyDinosaurs(bool enemyHost)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        PlayerState hostController = enemyHost ? opponent : active;
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController, BiomeType.Wetlands);
        CardInstance migrating = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, hostController, host, AbilityKey);
        Assert.True(active.AddBiomass(1));

        Assert.True(game.MigrateCard(active, migrating, BiomeType.Wetlands));

        Assert.Equal(BiomeType.Wetlands, migrating.GetCurrentBiome());
        Assert.Equal(adaptation.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
        Assert.Equal(5, migrating.GetCurrentHealth());
        Assert.True(game.PassPriority(active));
        Assert.Equal(5, migrating.GetCurrentHealth());
        Assert.True(game.PassPriority(opponent));
        Assert.Equal(4, migrating.GetCurrentHealth());
        Assert.Equal(2, migrating.GetCurrentDefense());
        Assert.Equal(5, host.GetCurrentHealth());
    }
    [Fact]
    public void EffectDrivenMigrationQueuesOneTriggerPerAttachmentInControllerOrder()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Wetlands);
        CardInstance migrating = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        CardInstance opposingAdaptation = AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);
        CardInstance activeAdaptation = AdaptationAbilityTestFixtures.Attach(game, active, host, AbilityKey);

        Assert.True(game.CardEffects.MigrateCard(migrating, BiomeType.Wetlands));

        Assert.Collection(game.GetPendingEffectViews(),
            top => Assert.Equal(opposingAdaptation.GetInstanceID(), top.SourceInstanceId),
            bottom => Assert.Equal(activeAdaptation.GetInstanceID(), bottom.SourceInstanceId));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(4, migrating.GetCurrentHealth());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(3, migrating.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void LethalMigrationDamageUsesNormalTarpitsCleanup()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Wetlands);
        CardInstance migrating = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, maxHealth: 1);
        AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);

        Assert.True(game.CardEffects.MigrateCard(migrating, BiomeType.Wetlands));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(active.Tarpits.Contains(migrating));
        Assert.Null(game.Board.GetController(migrating));
    }
    [Fact]
    public void PendingDamageDoesNothingWhenTheMigratingDinosaurLeavesPlay()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Wetlands);
        CardInstance migrating = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);

        Assert.True(game.CardEffects.MigrateCard(migrating, BiomeType.Wetlands));
        Assert.True(game.HasPendingEffects());
        Assert.True(game.Board.SendCardToTarpits(migrating));
        int healthAfterLeaving = migrating.GetCurrentHealth();
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(active.Tarpits.Contains(migrating));
        Assert.Equal(healthAfterLeaving, migrating.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void MigratingHostDoesNotTriggerItsOwnAttachment()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);

        Assert.True(game.CardEffects.MigrateCard(host, BiomeType.Wetlands));

        Assert.Equal(BiomeType.Wetlands, host.GetCurrentBiome());
        Assert.False(game.HasPendingEffects());
        Assert.Equal(5, host.GetCurrentHealth());
    }
}
