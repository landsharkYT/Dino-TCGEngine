using Xunit;

public sealed class MazothairosTests
{
    private const string AbilityKey = "mazothairos-effect";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EnemyAttachmentSuppressesPrintedAndBombusFeeder(bool bombusGrantsFeeder)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState active, out PlayerState opponent);
        KeywordType[] keywords = bombusGrantsFeeder ? Array.Empty<KeywordType>() : new[] { Keywords.Feeder };
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, traits: new[] { Traits.Herbivore }, keywords: keywords);
        if (bombusGrantsFeeder)
        {
            AdaptationAbilityTestFixtures.Attach(game, active, host, "bombus-cerdanyensis-effect");
        }
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);

        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.True(host.CanTriggerFeeder());
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(0, opponent.GetCurrentBiomass());
        Assert.True(game.Board.SacrificeAttachedAdaptation(host, adaptation));
        Assert.True(game.Board.ResolveFeeder(active));
        Assert.Equal(1, active.GetCurrentBiomass());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DeclaredAttackGrantsBiomassToTheAdaptationOwner(bool hostLeavesBeforeResolution)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, keywords: new[] { Keywords.Haste });
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);
        Assert.True(GameTestSetup.AdvanceToCombat(game));

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { host }));

        Assert.Equal(adaptation.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
        Assert.Equal(0, opponent.GetCurrentBiomass());
        if (hostLeavesBeforeResolution)
        {
            Assert.True(game.Board.SendCardToTarpits(host));
        }
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(1, opponent.GetCurrentBiomass());
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SuccessfulMigrationQueuesBiomassAndRejectedMigrationDoesNot(bool effectDriven)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);
        Assert.True(active.AddBiomass(1));

        bool rejected = effectDriven ? game.CardEffects.MigrateCard(host, BiomeType.Tundra) : game.MigrateCard(active, host, BiomeType.Tundra);
        Assert.False(rejected);
        Assert.Equal(BiomeType.Plains, host.GetCurrentBiome());
        Assert.False(game.HasPendingEffects());
        Assert.Equal(0, opponent.GetCurrentBiomass());

        bool migrated = effectDriven ? game.CardEffects.MigrateCard(host, BiomeType.Wetlands) : game.MigrateCard(active, host, BiomeType.Wetlands);
        Assert.True(migrated);
        Assert.Equal(BiomeType.Wetlands, host.GetCurrentBiome());
        Assert.Equal(adaptation.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
        Assert.Equal(0, opponent.GetCurrentBiomass());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(1, opponent.GetCurrentBiomass());
        Assert.Equal(effectDriven ? 1 : 0, active.GetCurrentBiomass());
        Assert.False(game.HasPendingEffects());
    }
}
