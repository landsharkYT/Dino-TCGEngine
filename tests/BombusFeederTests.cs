using Xunit;

public sealed class BombusFeederTests
{
    private const string AbilityKey = "bombus-cerdanyensis-effect";

    [Theory]
    [InlineData(0, false, false, 0)]
    [InlineData(1, false, false, 1)]
    [InlineData(2, false, false, 2)]
    [InlineData(0, true, false, 1)]
    [InlineData(1, true, false, 2)]
    [InlineData(2, true, false, 3)]
    [InlineData(2, true, true, 0)]
    public void MainPhaseResolvesBombusAndFeederTogether(int bombusCount, bool hasPrintedFeeder, bool tapped, int expectedBiomass)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState active, out _);
        KeywordType[] keywords = hasPrintedFeeder ? new[] { Keywords.Feeder } : Array.Empty<KeywordType>();
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, traits: new[] { Traits.Herbivore }, keywords: keywords);
        for (int index = 0; index < bombusCount; index++)
        {
            AdaptationAbilityTestFixtures.Attach(game, active, host, AbilityKey);
        }

        Assert.Equal(hasPrintedFeeder || bombusCount > 0, host.HasKeyword(Keywords.Feeder.Name));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        if (tapped)
        {
            Assert.True(host.TapCard());
        }
        Assert.Equal(0, active.GetCurrentBiomass());

        Assert.True(game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.Equal(expectedBiomass, active.GetCurrentBiomass());
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BombusAddsBiomassToFeederFromOtherGrants(bool ongoing)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState active, out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, traits: new[] { Traits.Herbivore });
        AdaptationAbilityTestFixtures.Attach(game, active, host, AbilityKey);
        if (ongoing)
        {
            Assert.True(host.AddOngoingKeywordGrant(AdaptationAbilityTestFixtures.NextInstanceId(), Keywords.Feeder));
        }
        else
        {
            Assert.True(host.AddTemporaryKeywordModifier(Keywords.Feeder, game.GetTurnCount, TemporaryStatModifierDuration.EndOfTurn, game.GetTurnCount));
        }

        Assert.True(game.Board.ResolveFeeder(active));

        Assert.Equal(2, active.GetCurrentBiomass());
    }
    [Fact]
    public void DetachingTheLastBombusRemovesItsFeeder()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState active, out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, traits: new[] { Traits.Herbivore });
        CardInstance bombus = AdaptationAbilityTestFixtures.Attach(game, active, host, AbilityKey);
        Assert.True(host.HasKeyword(Keywords.Feeder.Name));

        Assert.True(game.Board.SacrificeAttachedAdaptation(host, bombus));

        Assert.False(host.HasKeyword(Keywords.Feeder.Name));
        Assert.False(game.Board.ResolveFeeder(active));
        Assert.Equal(0, active.GetCurrentBiomass());
    }
}
