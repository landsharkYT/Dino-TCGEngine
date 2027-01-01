using Xunit;

public sealed class GigatitanTokenTests
{
    [Fact]
    public void SummonAssignsDistinctIdsAndAppliesSummoningSickness()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;

        CardInstance first = Assert.IsType<CardInstance>(game.SummonDinosaurToken(fixture.Active, BiomeType.Plains, GigatitanToken.Create));
        CardInstance second = Assert.IsType<CardInstance>(game.SummonDinosaurToken(fixture.Active, BiomeType.Plains, GigatitanToken.Create));

        Assert.NotEqual(first.GetInstanceID(), second.GetInstanceID());
        Assert.True(first.IsToken());
        Assert.False(first.IsHatchling());
        Assert.Same(fixture.Active, game.Board.GetController(first));
        Assert.Equal(BiomeType.Plains, first.GetCurrentBiome());
        Assert.True(first.IsSummoningSickOnTurn(game.GetTurnCount));
        Assert.False(first.IsTapped());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GigatitanGoesToVoidWhenRemovedFromTheBoard(bool lethal)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance token = Assert.IsType<CardInstance>(game.SummonDinosaurToken(fixture.Active, BiomeType.Plains, GigatitanToken.Create));

        Assert.False(token.SendToHand());
        Assert.False(token.SendToExile());
        Assert.False(token.SendToTarpits());
        if (lethal)
        {
            Assert.True(token.ModifyCurrentHealth(-1, false));
            Assert.True(game.Board.ResolveLethalCard(token));
        }
        else
        {
            Assert.True(game.Board.RemoveCardFromBoard(token));
        }

        Assert.True(token.IsGone());
        Assert.False(game.Board.IsCardInPlay(token));
        Assert.Null(game.Board.GetController(token));
        Assert.DoesNotContain(token, fixture.Active.Tarpits.GetCards());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TokenDeathQueuesArchimylacrisWithoutTarpitsTriggers(bool hatchling)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance combatSource = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains, traits: new[] { Traits.Carnivore });
        Func<long, CardInstance> createToken = hatchling ? id => Hatchling.Create(combatSource, id) : GigatitanToken.Create;
        CardInstance token = Assert.IsType<CardInstance>(game.SummonDinosaurToken(active, BiomeType.Plains, createToken));
        CardInstance hostAttachment = AdaptationAbilityTestFixtures.Attach(game, opponent, token, "archimylacris-effect");
        CardInstance nearbyAttachment = AdaptationAbilityTestFixtures.Attach(game, opponent, combatSource, "archimylacris-effect");
        Assert.True(token.AddKeyword(Keywords.DeathThroes.Name, 1));
        Assert.True(token.AddKeyword(Keywords.Decompose.Name, 1));
        int sourceHealth = combatSource.GetCurrentHealth();

        Assert.True(token.ModifyCurrentHealthWithoutDeathResolution(-1, false));
        Assert.True(game.Board.ResolveLethalCard(token, combatSource));

        Assert.True(token.IsGone());
        Assert.False(active.Tarpits.Contains(token));
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(sourceHealth, combatSource.GetCurrentHealth());
        Assert.Equal(CardZones.PendingReturn, hostAttachment.GetCurrentZoneName());
        IReadOnlyList<PendingEffect> effects = game.Board.TakeArchimylacrisEffects();
        ArchimylacrisHostDeathChoiceEffect choice = Assert.Single(effects.OfType<ArchimylacrisHostDeathChoiceEffect>());
        Assert.Same(hostAttachment, choice.Source);
        Assert.Same(active, choice.Controller);
        Assert.Same(nearbyAttachment, Assert.Single(effects.OfType<ArchimylacrisBiomassEffect>()).Source);
    }
    [Fact]
    public void EffectRemovesTokenWithoutTriggeringArchimylacris()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance physicalCard = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        CardInstance token = Assert.IsType<CardInstance>(game.SummonDinosaurToken(active, BiomeType.Plains, GigatitanToken.Create));
        CardInstance attachment = AdaptationAbilityTestFixtures.Attach(game, opponent, token, "archimylacris-effect");
        AdaptationAbilityTestFixtures.Attach(game, opponent, physicalCard, "archimylacris-effect");

        Assert.False(game.Board.MoveTokenOutOfPlayByEffect(physicalCard));
        Assert.True(game.Board.MoveTokenOutOfPlayByEffect(token));
        Assert.True(token.IsGone());
        Assert.Null(game.Board.GetController(token));
        Assert.True(opponent.Tarpits.Contains(attachment));
        Assert.Empty(game.Board.TakeArchimylacrisEffects());
        Assert.False(game.Board.MoveTokenOutOfPlayByEffect(token));
    }
}
