using Xunit;

public sealed class DimetrodonReassignmentTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void MigrationClearsTheGrantAndOffersAnOptionalReplacement(bool migrateDimetrodon, bool chooseReplacement)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        PlayerState controller = opponent;
        BiomeType replacementBiome = BiomeType.Plains;
        if (migrateDimetrodon)
        {
            controller = active;
            replacementBiome = BiomeType.Wetlands;
        }
        CardInstance dimetrodon = AddDimetrodon(game, controller, BiomeType.Plains);
        CardInstance oldTarget = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains);
        CardInstance replacement = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, replacementBiome);
        Assert.True(game.Board.AssignDimetrodon(dimetrodon, oldTarget));
        Assert.True(active.AddBiomass(1));

        CardInstance migrant = oldTarget;
        if (migrateDimetrodon)
        {
            migrant = dimetrodon;
        }
        Assert.True(game.MigrateCard(active, migrant, BiomeType.Wetlands));

        Assert.False(oldTarget.HasTrait(Traits.Ectotherm));
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(controller));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(replacement, Assert.Single(choice.SelectableCards));
        Assert.False(game.SubmitPendingCardChoice(controller, oldTarget));

        CardInstance? selection = null;
        if (chooseReplacement)
        {
            selection = replacement;
        }
        Assert.True(game.SubmitPendingCardChoice(controller, selection));
        Assert.Equal(chooseReplacement, replacement.HasTrait(Traits.Ectotherm));
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Fact]
    public void DesperateMigrationQueuesBothReassignmentChoices()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance firstDimetrodon = AddDimetrodon(game, opponent, BiomeType.Plains);
        CardInstance secondDimetrodon = AddDimetrodon(game, opponent, BiomeType.Tundra);
        CardInstance firstTarget = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains);
        CardInstance secondTarget = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Tundra);
        CardInstance firstReplacement = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Plains);
        CardInstance secondReplacement = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Tundra);
        Assert.True(game.Board.AssignDimetrodon(firstDimetrodon, firstTarget));
        Assert.True(game.Board.AssignDimetrodon(secondDimetrodon, secondTarget));

        long instantID = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Desperate Migration", TestCardIDs.FromInt((int)instantID), 2, -1, CardType.Instant);
        CardInstance instant = new CardInstance(data, instantID);
        DinosaurMigrationChoice[] moves = { new DinosaurMigrationChoice(firstTarget, BiomeType.Scorched_Earth), new DinosaurMigrationChoice(secondTarget, BiomeType.Wetlands) };
        DesperateMigrationInstantEffect effect = new DesperateMigrationInstantEffect(instant, active, moves);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(2));
        Assert.True(game.OpenResponseWindow(active));
        Assert.True(game.PlayInstant(active, instant, effect));
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.False(firstTarget.HasTrait(Traits.Ectotherm));
        Assert.False(secondTarget.HasTrait(Traits.Ectotherm));
        Assert.Null(game.GetPendingCardChoice(active));
        Assert.True(game.SubmitPendingCardChoice(opponent, secondReplacement));
        Assert.True(game.SubmitPendingCardChoice(opponent, firstReplacement));
        Assert.True(firstReplacement.HasTrait(Traits.Ectotherm));
        Assert.True(secondReplacement.HasTrait(Traits.Ectotherm));
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALinkedTargetLeavingPlayOffersAReplacement(bool lethalDamage)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance dimetrodon = AddDimetrodon(game, opponent, BiomeType.Plains);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains);
        CardInstance replacement = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Plains);
        Assert.True(game.Board.AssignDimetrodon(dimetrodon, target));

        if (lethalDamage)
        {
            Assert.True(target.ModifyCurrentHealthWithoutDeathResolution(-target.GetCurrentHealth(), false));
            Assert.True(game.Board.ResolveLethalCard(target));
            Assert.True(active.Tarpits.Contains(target));
        }
        else
        {
            Assert.True(game.Board.RemoveCardFromBoard(target));
        }

        Assert.False(target.HasTrait(Traits.Ectotherm));
        Assert.Null(game.GetPendingCardChoice(active));
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(opponent));
        Assert.Same(replacement, Assert.Single(choice.SelectableCards));
        Assert.True(game.SubmitPendingCardChoice(opponent, replacement));
        Assert.True(replacement.HasTrait(Traits.Ectotherm));
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Fact]
    public void ADepartingDimetrodonRemovesItsGrantWithoutOpeningAChoice()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance dimetrodon = AddDimetrodon(game, active, BiomeType.Plains);
        CardInstance target = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Plains);
        Assert.True(game.Board.AssignDimetrodon(dimetrodon, target));

        Assert.True(game.Board.SendCardToTarpits(dimetrodon));

        Assert.False(target.HasTrait(Traits.Ectotherm));
        Assert.False(game.IsResponseWindowOpen());
    }
    [Fact]
    public void CollectingMultipleDepartingTargetsKeepsBothChoices()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance firstDimetrodon = AddDimetrodon(game, active, BiomeType.Plains);
        CardInstance secondDimetrodon = AddDimetrodon(game, opponent, BiomeType.Tundra);
        CardInstance firstTarget = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains);
        CardInstance secondTarget = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Tundra);
        CardInstance firstReplacement = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Plains);
        CardInstance secondReplacement = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Tundra);
        Assert.True(game.Board.AssignDimetrodon(firstDimetrodon, firstTarget));
        Assert.True(game.Board.AssignDimetrodon(secondDimetrodon, secondTarget));
        Assert.True(firstTarget.SendToTarpits());
        Assert.True(secondTarget.SendToTarpits());

        Assert.True(game.Board.CollectCardsSentToTarpits());

        Assert.True(game.SubmitPendingCardChoice(active, firstReplacement));
        Assert.True(game.SubmitPendingCardChoice(opponent, secondReplacement));
        Assert.True(firstReplacement.HasTrait(Traits.Ectotherm));
        Assert.True(secondReplacement.HasTrait(Traits.Ectotherm));
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    private static CardInstance AddDimetrodon(GameInstance game, PlayerState controller, BiomeType biome)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Dimetrodon", TestCardIDs.FromInt((int)id), 0, 5, 3, 2, 2, 0, "dimetrodon", (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType>())
        {
            AbilityKeys = new[] { "dimetrodon-effect" }
        };
        CardInstance dimetrodon = new CardInstance(data, id);
        Assert.True(game.Board.AddCardToBoard(controller, dimetrodon, biome, game.GetTurnCount));
        return dimetrodon;
    }
}
