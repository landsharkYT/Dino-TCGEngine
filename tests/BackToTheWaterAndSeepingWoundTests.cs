using Xunit;

public sealed class BackToTheWaterAndSeepingWoundTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BackToTheWaterReturnsBeachedDinosaurDirectlyAndLeavesItTapped(bool startsTapped)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Scorched_Earth, aquatic: true);
        CardInstance instant = AddInstant(active, "back-to-the-water-effect");
        Assert.False(target.IsTapped());
        if (startsTapped)
        {
            Assert.True(target.TapCard());
        }

        Assert.True(game.Board.IsBeached(target));
        Assert.False(game.CardEffects.MigrateCard(target, BiomeType.Wetlands));
        Assert.True(game.OpenResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant, target: target));
        Assert.Equal(BiomeType.Scorched_Earth, target.GetCurrentBiome());

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(BiomeType.Wetlands, target.GetCurrentBiome());
        Assert.False(game.Board.IsBeached(target));
        Assert.True(target.IsTapped());
        Assert.Contains(instant, active.Tarpits.GetCards());
    }
    [Fact]
    public void BackToTheWaterResolvesWithoutMovingOrTappingWhenGrappleRestrictsMigration()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Scorched_Earth, aquatic: true);
        CardInstance instant = AddInstant(active, "back-to-the-water-effect");
        Assert.False(target.IsTapped());
        Assert.True(game.OpenResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant, target: target));
        Assert.True(target.RecordGrappledBy(BeachedTestFixtures.NextInstanceId(), preventsMigration: true, preventsHealing: false));

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(BiomeType.Scorched_Earth, target.GetCurrentBiome());
        Assert.False(target.IsTapped());
        Assert.Contains(instant, active.Tarpits.GetCards());
    }
    [Theory]
    [InlineData(BiomeType.Plains, false, true)]
    [InlineData(BiomeType.Plains, true, false)]
    [InlineData(BiomeType.Tundra, false, false)]
    public void SeepingWoundRequiresLocalVenomousAndTheThirdCounterUsesBoardCleanup(BiomeType venomousBiome, bool gainsImmune, bool dies)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, venomousBiome, keywords: new[] { Keywords.Venomous });
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Plains);
        CardInstance instant = AddInstant(active, "seeping-wound-effect");

        Assert.True(game.OpenResponseWindow(active));
        Assert.False(game.PlayMappedInstant(active, instant, target: target));
        Assert.True(target.AddCounter(Counters.Poison.Name, 2));
        if (venomousBiome != target.GetCurrentBiome())
        {
            Assert.False(game.PlayMappedInstant(active, instant, target: target));
            Assert.Contains(instant, active.Hand.GetCards());
            return;
        }

        Assert.True(game.PlayMappedInstant(active, instant, target: target));
        Assert.True(game.Board.IsCardInPlay(target));
        if (gainsImmune)
        {
            Assert.True(target.AddKeyword(Keywords.Immune.Name, 1));
        }

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(dies, target.IsInTarpits());
        Assert.Equal(!dies, game.Board.IsCardInPlay(target));
        Assert.Equal(!dies, game.Board.CardsInPlay.Contains(target));
        Assert.Equal(dies, opponent.Tarpits.Contains(target));
        Assert.Same(dies ? null : opponent, game.Board.GetController(target));
        Assert.Contains(instant, active.Tarpits.GetCards());
    }
    private static CardInstance AddInstant(PlayerState controller, string abilityKey)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(abilityKey, TestCardIDs.FromInt((int)id), 0, -1, CardType.Instant)
        {
            AbilityKeys = new[] { abilityKey }
        };
        return GameEngineCliHarness.InHand(controller, new CardInstance(data, id));
    }
}
