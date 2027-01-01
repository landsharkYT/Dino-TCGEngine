using Xunit;

public sealed class SwarmInstantTests
{
    private const string Bojophlebia = "bojophlebia-prokopi-effect";
    private const string Meganeura = "meganeura-effect";

    [Theory]
    [InlineData(false, false, 2, 4, 0)]
    [InlineData(true, false, 2, 4, 1)]
    [InlineData(false, true, 2, 4, 1)]
    [InlineData(true, false, 5, 5, 1)]
    public void BojophlebiaHealsAndDrawsForAquaticOrAmphibiousHosts(bool aquatic, bool amphibious, int startingHealth, int expectedHealth, int cardsDrawn)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Wetlands, aquatic: aquatic);
        if (amphibious)
        {
            Assert.True(target.AddKeyword(Keywords.Amphibious.Name, 1));
        }
        Assert.True(target.ModifyCurrentHealthWithoutDeathResolution(startingHealth - target.GetCurrentHealth(), false));
        CardInstance instant = AddInstant(active, Bojophlebia);
        int deckBefore = active.Deck.Size();
        int handBefore = active.Hand.Size();

        PlayAndResolve(game, active, instant, target);

        Assert.Equal(expectedHealth, target.GetCurrentHealth());
        Assert.Equal(deckBefore - cardsDrawn, active.Deck.Size());
        Assert.Equal(handBefore - 1 + cardsDrawn, active.Hand.Size());
    }
    [Fact]
    public void BojophlebiaRejectsAnEnemyDinosaur()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Wetlands, aquatic: true);
        CardInstance instant = AddInstant(active, Bojophlebia);

        AssertRejectedBeforePayment(game, active, instant, target);
    }
    [Fact]
    public void BojophlebiaStillHealsBeforeAnEmptyDeckDrawLosesTheGame()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Wetlands, aquatic: true);
        Assert.True(target.ModifyCurrentHealthWithoutDeathResolution(-3, false));
        while (active.Deck.Size() > 0)
        {
            active.Deck.Pop();
        }
        CardInstance instant = AddInstant(active, Bojophlebia);

        PlayAndResolve(game, active, instant, target);

        Assert.Equal(4, target.GetCurrentHealth());
        Assert.Equal(GameInstance.GameStatus.lost, game.GetResultFor(active));
        Assert.Same(opponent, game.GetWinningPlayer());
    }
    [Theory]
    [InlineData(5, false)]
    [InlineData(2, true)]
    public void MeganeuraDamagesEnemyFlyingDinosaurAndUsesLethalCleanup(int health, bool lethal)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Plains, health: health, defense: 5);
        Assert.True(target.AddTrait(Traits.Flying));
        CardInstance attachment = AdaptationAbilityTestFixtures.Attach(game, opponent, target);
        CardInstance instant = AddInstant(active, Meganeura);

        PlayAndResolve(game, active, instant, target);

        if (!lethal)
        {
            Assert.Equal(health - 2, target.GetCurrentHealth());
        }
        Assert.Equal(!lethal, game.Board.IsCardInPlay(target));
        Assert.Equal(lethal, opponent.Tarpits.Contains(target));
        Assert.Equal(lethal, opponent.Tarpits.Contains(attachment));
        Assert.Same(lethal ? null : opponent, game.Board.GetController(target));
    }
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    public void MeganeuraRejectsFriendlyGroundedOrConcealedTargets(bool friendly, bool flying, bool camo)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, friendly ? active : opponent, BiomeType.Plains);
        if (flying)
        {
            Assert.True(target.AddTrait(Traits.Flying));
        }
        if (camo)
        {
            Assert.True(target.AddKeyword(Keywords.Camo.Name, 1));
        }
        CardInstance instant = AddInstant(active, Meganeura);

        AssertRejectedBeforePayment(game, active, instant, target);
    }
    [Fact]
    public void MeganeuraResolvesWithoutDamageIfTheTargetLeavesPlay()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Plains);
        Assert.True(target.AddTrait(Traits.Flying));
        CardInstance instant = AddInstant(active, Meganeura);
        Assert.True(game.OpenResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant, target));
        Assert.True(game.Board.SendCardToTarpits(target));
        int healthAfterLeaving = target.GetCurrentHealth();

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(healthAfterLeaving, target.GetCurrentHealth());
        Assert.True(opponent.Tarpits.Contains(target));
        Assert.True(active.Tarpits.Contains(instant));
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(Bojophlebia)]
    [InlineData(Meganeura)]
    public void IceAgeRejectsSwarmInstantsBeforePayment(string abilityKey)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData iceAgeData = new EffectCardData("Ice Age", TestCardIDs.FromInt((int)id), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey }
        };
        CardInstance iceAge = GameEngineCliHarness.InHand(active, new CardInstance(iceAgeData, id));
        Assert.True(game.PlayCard(active, iceAge, BiomeType.None));
        GameTestSetup.CloseEmptyResponseWindow(game);

        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, abilityKey == Bojophlebia ? active : opponent, BiomeType.Plains);
        Assert.True(target.AddTrait(Traits.Flying));
        CardInstance instant = AddInstant(active, abilityKey);

        AssertRejectedBeforePayment(game, active, instant, target);

        Assert.True(game.Board.DestroyCurrentPhenomenon());
        Assert.True(game.PlayMappedInstant(active, instant, target));
    }
    private static CardInstance AddInstant(PlayerState controller, string abilityKey)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(abilityKey, TestCardIDs.FromInt((int)id), 2, -1, CardType.Instant)
        {
            AbilityKeys = new[] { abilityKey },
            Traits = new[] { Traits.Swarm }
        };
        Assert.True(controller.AddBiomass(2));
        return GameEngineCliHarness.InHand(controller, new CardInstance(data, id));
    }
    private static void PlayAndResolve(GameInstance game, PlayerState active, CardInstance instant, CardInstance target)
    {
        Assert.True(game.OpenResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant, target));
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.True(active.Tarpits.Contains(instant));
        Assert.False(game.HasPendingEffects());
    }
    private static void AssertRejectedBeforePayment(GameInstance game, PlayerState active, CardInstance instant, CardInstance target)
    {
        int biomass = active.GetCurrentBiomass();
        Assert.True(game.OpenResponseWindow(active));
        Assert.False(game.PlayMappedInstant(active, instant, target));
        Assert.Equal(biomass, active.GetCurrentBiomass());
        Assert.Equal(CardZones.Hand, instant.GetCurrentZoneName());
        Assert.True(active.Hand.Contains(instant));
        Assert.False(game.HasPendingEffects());
    }
}
