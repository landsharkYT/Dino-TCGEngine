using Xunit;

public sealed class BeachedStatusTests
{
    [Theory]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Plains)]
    [InlineData(BiomeType.Scorched_Earth)]
    public void AquaticDinosaurInEachLandBiomeIsBeached(BiomeType biome)
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            board, controller, biome, aquatic: true);

        Assert.True(board.IsBeached(dinosaur));
    }

    [Fact]
    public void WetlandsAndNonAquaticDinosaursAreNotBeached()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance aquatic = BeachedTestFixtures.PutDinosaurInPlay(
            board, controller, BiomeType.Wetlands, aquatic: true);
        CardInstance terrestrial = BeachedTestFixtures.PutDinosaurInPlay(
            board, controller, BiomeType.Plains);

        Assert.False(board.IsBeached(aquatic));
        Assert.False(board.IsBeached(terrestrial));
    }

    [Fact]
    public void AmphibiousPreventsBeachedStatusAndStatusReturnsWhenRemoved()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            board,
            controller,
            BiomeType.Plains,
            aquatic: true,
            keywords: new[] { Keywords.Amphibious });

        Assert.False(board.IsBeached(dinosaur));
        Assert.True(dinosaur.RemoveKeyword(Keywords.Amphibious.Name, 1));
        Assert.True(board.IsBeached(dinosaur));
        Assert.True(dinosaur.AddKeyword(Keywords.Amphibious.Name, 1));
        Assert.False(board.IsBeached(dinosaur));
    }

    [Fact]
    public void GainingAndLosingAmphibiousRechecksStatusImmediately()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            board, controller, BiomeType.Plains, aquatic: true);

        Assert.True(board.IsBeached(dinosaur));
        Assert.True(dinosaur.AddKeyword(Keywords.Amphibious.Name, 1));
        Assert.False(board.IsBeached(dinosaur));
        Assert.True(dinosaur.RemoveKeyword(Keywords.Amphibious.Name, 1));
        Assert.True(board.IsBeached(dinosaur));
    }

    [Fact]
    public void RemovingAndRestoringAquaticRechecksStatusImmediately()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            board, controller, BiomeType.Plains, aquatic: true);

        Assert.True(board.IsBeached(dinosaur));
        Assert.True(dinosaur.RemoveTrait(Traits.Aquatic));
        Assert.False(board.IsBeached(dinosaur));
        Assert.True(dinosaur.AddTrait(Traits.Aquatic));
        Assert.True(board.IsBeached(dinosaur));
    }

    [Fact]
    public void CardOutsidePlayIsNotBeached()
    {
        BoardState board = new BoardState();
        CardInstance aquatic = BeachedTestFixtures.Dinosaur(
            BeachedTestFixtures.NextInstanceId(),
            traits: new[] { Traits.Aquatic });

        Assert.False(board.IsBeached(aquatic));
        Assert.True(aquatic.SendToHand());
        Assert.False(board.IsBeached(aquatic));
    }

    [Fact]
    public void BeachedStatusQueryDoesNotMutateCardOrCombatState()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains);
        Assert.True(dinosaur.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { dinosaur }));
        int health = dinosaur.GetCurrentHealth();
        string zone = dinosaur.GetCurrentZoneName();

        Assert.True(dinosaur.AddTrait(Traits.Aquatic));
        Assert.True(game.Board.IsBeached(dinosaur));

        Assert.Equal(health, dinosaur.GetCurrentHealth());
        Assert.Equal(zone, dinosaur.GetCurrentZoneName());
        Assert.Equal(BiomeType.Plains, dinosaur.GetCurrentBiome());
        Assert.Contains(dinosaur, game.CombatState.Attackers);
        Assert.False(game.CombatState.IsRemovedFromCombat(dinosaur));
    }
}

public sealed class BeachedMovementTests
{
    [Fact]
    public void NormalBoardAndGameMigrationRejectBeachedDinosaurWithoutSpendingBiomass()
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(dinosaur.UntapCard());
        Assert.True(active.AddBiomass(3));
        int biomassBefore = active.GetCurrentBiomass();

        Assert.False(game.Board.MigrateCard(dinosaur, BiomeType.Wetlands));
        Assert.False(game.MigrateCard(active, dinosaur, BiomeType.Wetlands));

        Assert.Equal(biomassBefore, active.GetCurrentBiomass());
        Assert.Equal(BiomeType.Plains, dinosaur.GetCurrentBiome());
        Assert.True(game.Board.IsBeached(dinosaur));
    }

    [Fact]
    public void EffectCanMoveBeachedDinosaurToWetlandsButNotToLand()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            board, controller, BiomeType.Plains, aquatic: true);

        Assert.False(board.MigrateCardByEffect(dinosaur, BiomeType.Scorched_Earth));
        Assert.Equal(BiomeType.Plains, dinosaur.GetCurrentBiome());
        Assert.True(board.IsBeached(dinosaur));

        Assert.True(board.MigrateCardByEffect(dinosaur, BiomeType.Wetlands));
        Assert.Equal(BiomeType.Wetlands, dinosaur.GetCurrentBiome());
        Assert.False(board.IsBeached(dinosaur));
    }

    [Fact]
    public void RunnerCanMoveBeachedDinosaurToWetlandsButNotToLand()
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            active,
            BiomeType.Plains,
            aquatic: true,
            keywords: new[] { Keywords.Runner });
        Assert.True(dinosaur.UntapCard());

        Assert.False(game.UseRunner(active, dinosaur, BiomeType.Scorched_Earth));
        Assert.Equal(BiomeType.Plains, dinosaur.GetCurrentBiome());
        Assert.False(dinosaur.IsTapped());

        Assert.True(game.UseRunner(active, dinosaur, BiomeType.Wetlands));
        Assert.Equal(BiomeType.Wetlands, dinosaur.GetCurrentBiome());
        Assert.False(game.Board.IsBeached(dinosaur));
        Assert.True(dinosaur.IsTapped());
    }

    [Fact]
    public void ReturnedDinosaurCanAttackInWetlands()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(game.Board.MigrateCardByEffect(dinosaur, BiomeType.Wetlands));
        Assert.False(game.Board.IsBeached(dinosaur));
        Assert.True(dinosaur.UntapCard());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { dinosaur }));
        Assert.Contains(dinosaur, game.CombatState.Attackers);
    }

    [Fact]
    public void AquaticEntryRestrictionRemainsSeparateFromBeachedStatus()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance aquatic = BeachedTestFixtures.Dinosaur(
            BeachedTestFixtures.NextInstanceId(),
            traits: new[] { Traits.Aquatic });

        Assert.False(board.AddCardToBoard(controller, aquatic, BiomeType.Plains));
        Assert.False(board.IsBeached(aquatic));

        CardInstance setupDinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            board, controller, BiomeType.Plains, aquatic: true);
        Assert.True(board.IsBeached(setupDinosaur));
    }
}
