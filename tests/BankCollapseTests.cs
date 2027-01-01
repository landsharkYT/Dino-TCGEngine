using Xunit;

public sealed class BankCollapseTests
{
    [Theory]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Plains)]
    public void BankCollapseBeachesAnAquaticAfterPriorityPasses(BiomeType destination)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Wetlands, aquatic: true);
        CardInstance instant = AddBankCollapse(active);

        Assert.True(game.RequestMainPhaseResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant, target: target, selectedBiome: destination));
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(BiomeType.Wetlands, target.GetCurrentBiome());
        Assert.False(game.Board.IsBeached(target));

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(destination, target.GetCurrentBiome());
        Assert.True(game.Board.IsBeached(target));
        Assert.Contains(instant, active.Tarpits.GetCards());
    }
    [Theory]
    [InlineData(BiomeType.Wetlands, null)]
    [InlineData(BiomeType.Wetlands, BiomeType.Scorched_Earth)]
    [InlineData(BiomeType.Wetlands, BiomeType.Wetlands)]
    [InlineData(BiomeType.Plains, BiomeType.Tundra)]
    public void BankCollapseRejectsInvalidMovesBeforePayment(BiomeType origin, BiomeType? destination)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, origin);
        CardInstance instant = AddBankCollapse(active);

        Assert.True(game.RequestMainPhaseResponseWindow(active));
        Assert.False(game.PlayMappedInstant(active, instant, target: target, selectedBiome: destination));

        Assert.Equal(1, active.GetCurrentBiomass());
        Assert.True(active.Hand.Contains(instant));
        Assert.Equal(origin, target.GetCurrentBiome());
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(GameInstance.GamePhases.Main, false)]
    [InlineData(GameInstance.GamePhases.Combat, true)]
    public void BankCollapseRequiresTheControllersOwnMainPhase(GameInstance.GamePhases phase, bool useActivePlayer)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(phase);
        GameInstance game = fixture.Game;
        PlayerState caster = useActivePlayer ? fixture.Active : fixture.Opponent;
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, fixture.Active, BiomeType.Wetlands);
        CardInstance instant = AddBankCollapse(caster);

        Assert.True(game.OpenResponseWindow(caster));
        Assert.False(game.PlayMappedInstant(caster, instant, target: target, selectedBiome: BiomeType.Plains));

        Assert.Equal(1, caster.GetCurrentBiomass());
        Assert.True(caster.Hand.Contains(instant));
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void BankCollapseResolvesWithoutMovingIfTargetBecomesGrappled()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Wetlands, aquatic: true);
        CardInstance instant = AddBankCollapse(active);

        Assert.True(game.RequestMainPhaseResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant, target: target, selectedBiome: BiomeType.Plains));
        Assert.True(target.RecordGrappledBy(BeachedTestFixtures.NextInstanceId(), preventsMigration: true, preventsHealing: false));

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(BiomeType.Wetlands, target.GetCurrentBiome());
        Assert.False(game.Board.IsBeached(target));
        Assert.Contains(instant, active.Tarpits.GetCards());
        Assert.False(game.HasPendingEffects());
    }
    private static CardInstance AddBankCollapse(PlayerState controller)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Bank Collapse", TestCardIDs.FromInt((int)id), 1, -1, CardType.Instant)
        {
            AbilityKeys = new[] { "bank-collapse-effect" }
        };
        Assert.True(controller.AddBiomass(1));
        return GameEngineCliHarness.InHand(controller, new CardInstance(data, id));
    }
}
