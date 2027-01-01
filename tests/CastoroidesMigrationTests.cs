using Xunit;

public sealed class CastoroidesMigrationTests
{
    [Theory]
    [InlineData("normal")]
    [InlineData("Runner")]
    [InlineData("effect")]
    public void EnemyCastoroidesBlocksMigrationAndFriendlyCastoroidesAllowsIt(string migration)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent, startingTurn: 2);
        AddCastoroides(game, active);
        CardInstance enemy = AddCastoroides(game, opponent);
        CardInstance migrant = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains, keywords: new[] { Keywords.Runner });
        Assert.False(migrant.IsTapped());
        Assert.True(active.AddBiomass(1));

        Assert.False(Migrate(game, active, migrant, migration));
        Assert.Equal(BiomeType.Plains, migrant.GetCurrentBiome());
        Assert.Equal(1, active.GetCurrentBiomass());
        Assert.False(migrant.IsTapped());
        Assert.False(migrant.HasUsedRunnerThisTurn());

        Assert.True(game.Board.SendCardToTarpits(enemy));
        Assert.True(Migrate(game, active, migrant, migration));
        if (migration == "Runner")
        {
            BeachedTestFixtures.ResolveTopEffect(game);
        }
        Assert.Equal(BiomeType.Wetlands, migrant.GetCurrentBiome());
    }
    [Fact]
    public void RunnerCannotEnterABiomeAnEnemyCastoroidesOccupiesBeforeResolution()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent, startingTurn: 2);
        CardInstance migrant = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains, keywords: new[] { Keywords.Runner });
        Assert.False(migrant.IsTapped());
        Assert.True(game.UseRunner(active, migrant, BiomeType.Wetlands));

        AddCastoroides(game, opponent);
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.Equal(BiomeType.Plains, migrant.GetCurrentBiome());
        Assert.True(migrant.IsTapped());
        Assert.True(migrant.HasUsedRunnerThisTurn());
    }
    [Fact]
    public void EnemyCastoroidesAllowsCardPlayIntoItsBiome()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        AddCastoroides(game, opponent);
        CardInstance entrant = BeachedTestFixtures.Dinosaur(BeachedTestFixtures.NextInstanceId());
        Assert.True(entrant.SendToHand());
        Assert.True(active.Hand.Push(entrant));

        Assert.True(game.PlayCard(active, entrant, BiomeType.Wetlands));
        Assert.True(game.Board.IsCardInPlay(entrant));
        Assert.Equal(BiomeType.Wetlands, entrant.GetCurrentBiome());
    }
    private static bool Migrate(GameInstance game, PlayerState player, CardInstance dinosaur, string migration)
    {
        return migration switch
        {
            "normal" => game.MigrateCard(player, dinosaur, BiomeType.Wetlands),
            "Runner" => game.UseRunner(player, dinosaur, BiomeType.Wetlands),
            "effect" => game.CardEffects.MigrateCard(dinosaur, BiomeType.Wetlands),
            _ => throw new ArgumentOutOfRangeException(nameof(migration))
        };
    }
    private static CardInstance AddCastoroides(GameInstance game, PlayerState player)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Castoroides", TestCardIDs.FromInt((int)id), 3, 5, 2, 2, 2, -1, "castoroides", (int)TribeType.Mammals, new List<string>(), new List<KeywordType>())
        {
            AbilityKeys = new[] { "castoroides-effect" }
        };
        CardInstance castoroides = new CardInstance(data, id);
        Assert.True(game.Board.AddCardToBoard(player, castoroides, BiomeType.Wetlands, game.GetTurnCount));
        return castoroides;
    }
}
