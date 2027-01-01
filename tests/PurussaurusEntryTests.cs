using Xunit;

public sealed class PurussaurusEntryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EntryDefersPurussaurusOnlyWhileAnOptionalChoiceIsPending(bool hasLegalTarget)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance purussaurus = AddPurussaurus(game, opponent, BiomeType.Wetlands);
        CardInstance source = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Wetlands, keywords: new[] { Keywords.Intimidate });
        if (hasLegalTarget)
        {
            Assert.True(source.ModifyCurrentSize(purussaurus.GetCurrentSize()));
        }
        Assert.Equal(hasLegalTarget, source.GetCurrentSize() > purussaurus.GetCurrentSize());

        Assert.True(game.TriggeredAbilities.ResolveCardEnteredPlay(new CardEnteredPlayEvent
        {
            Source = source,
            Controller = active,
            Biome = BiomeType.Wetlands
        }));

        Assert.Single(game.GetPendingEffectViews());
        if (hasLegalTarget)
        {
            PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active));
            Assert.Same(purussaurus, Assert.Single(choice.SelectableCards));
            Assert.True(game.SubmitPendingCardChoice(active, purussaurus));
            Assert.Equal(2, game.GetPendingEffectViews().Count);
            Assert.True(purussaurus.CanBlockOnTurn(game.GetTurnCount));
        }

        Assert.Null(game.GetPendingCardChoice(active));
        Assert.Equal(5, source.GetCurrentHealth());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(4, source.GetCurrentHealth());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EnemyPlayQueuesDamageEvenIfPurussaurusLeavesBeforeItResolves(bool removeSource)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance purussaurus = AddPurussaurus(game, opponent, BiomeType.Wetlands);
        CardInstance dinosaur = PlayDinosaurFromHand(game, active, BiomeType.Wetlands);

        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(active, game.GetPriorityPlayer());
        Assert.Equal(5, dinosaur.GetCurrentHealth());
        if (removeSource)
        {
            Assert.True(game.Board.SendCardToTarpits(purussaurus));
        }
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(4, dinosaur.GetCurrentHealth());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Theory]
    [InlineData("normal")]
    [InlineData("Runner")]
    [InlineData("effect")]
    public void SuccessfulMigrationIntoAnEnemyPurussaurusBiomeQueuesDamage(string migration)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent, startingTurn: 2);
        AddPurussaurus(game, opponent, BiomeType.Wetlands);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains, keywords: new[] { Keywords.Runner });
        Assert.False(dinosaur.IsTapped());
        Assert.True(active.AddBiomass(1));

        bool migrated = migration switch
        {
            "normal" => game.MigrateCard(active, dinosaur, BiomeType.Wetlands),
            "Runner" => game.UseRunner(active, dinosaur, BiomeType.Wetlands),
            "effect" => game.CardEffects.MigrateCard(dinosaur, BiomeType.Wetlands),
            _ => throw new ArgumentOutOfRangeException(nameof(migration))
        };

        Assert.True(migrated);
        if (migration == "Runner")
        {
            Assert.Equal(BiomeType.Plains, dinosaur.GetCurrentBiome());
            BeachedTestFixtures.ResolveTopEffect(game);
        }
        Assert.Equal(BiomeType.Wetlands, dinosaur.GetCurrentBiome());
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(active, game.GetPriorityPlayer());
        Assert.Equal(5, dinosaur.GetCurrentHealth());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(4, dinosaur.GetCurrentHealth());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Fact]
    public void FriendlyPurussaurusAndEnemyPurussaurusInOtherBiomesDoNotTrigger()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        AddPurussaurus(game, active, BiomeType.Wetlands);
        AddPurussaurus(game, opponent, BiomeType.Plains);
        CardInstance playedDinosaur = PlayDinosaurFromHand(game, active, BiomeType.Wetlands);
        Assert.True(game.IsResponseWindowOpen());
        Assert.False(game.HasPendingEffects());
        Assert.Same(opponent, game.GetPriorityPlayer());
        Assert.Equal(5, playedDinosaur.GetCurrentHealth());
        GameTestSetup.CloseEmptyResponseWindow(game);

        CardInstance migratingDinosaur = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains);
        Assert.True(game.CardEffects.MigrateCard(migratingDinosaur, BiomeType.Wetlands));
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(5, migratingDinosaur.GetCurrentHealth());
    }
    [Fact]
    public void EachEnemyPurussaurusQueuesItsOwnDamage()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        AddPurussaurus(game, opponent, BiomeType.Wetlands);
        AddPurussaurus(game, opponent, BiomeType.Wetlands);
        CardInstance dinosaur = PlayDinosaurFromHand(game, active, BiomeType.Wetlands);

        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(4, dinosaur.GetCurrentHealth());
        Assert.True(game.IsResponseWindowOpen());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(3, dinosaur.GetCurrentHealth());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LethalDamageUsesRegenerationOrSendsTheDinosaurToTarpits(bool regeneration)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        AddPurussaurus(game, opponent, BiomeType.Wetlands);
        AddPurussaurus(game, opponent, BiomeType.Wetlands);
        CardInstance dinosaur = PlayDinosaurFromHand(game, active, BiomeType.Wetlands, health: 1);
        if (regeneration)
        {
            Assert.True(dinosaur.AddKeyword(Keywords.Regeneration.Name, 1));
            Assert.True(active.AddBiomass(2));
        }

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(regeneration, game.Board.IsCardInPlay(dinosaur));
        Assert.Equal(!regeneration, active.Tarpits.Contains(dinosaur));
        if (regeneration)
        {
            Assert.Equal(1, dinosaur.GetCurrentHealth());
            Assert.Equal(0, active.GetCurrentBiomass());
        }
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.True(dinosaur.IsInTarpits());
        Assert.Null(game.Board.GetController(dinosaur));
        Assert.Same(dinosaur, Assert.Single(active.Tarpits.GetCards()));
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    private static CardInstance PlayDinosaurFromHand(GameInstance game, PlayerState player, BiomeType biome, int health = 5)
    {
        CardInstance dinosaur = BeachedTestFixtures.Dinosaur(BeachedTestFixtures.NextInstanceId(), health: health);
        Assert.True(dinosaur.SendToHand());
        Assert.True(player.Hand.Push(dinosaur));
        Assert.True(game.PlayCard(player, dinosaur, biome));
        return dinosaur;
    }
    private static CardInstance AddPurussaurus(GameInstance game, PlayerState player, BiomeType biome)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Purussaurus", TestCardIDs.FromInt((int)id), 6, 6, 4, 2, 8, -1, "purussaurus", (int)TribeType.CrocodileKin, new List<string> { Traits.Carnivore, Traits.Ectotherm }, new List<KeywordType> { Keywords.Amphibious, Keywords.Gorge, Keywords.Intimidate })
        {
            AbilityKeys = new[] { "purussaurus-effect" }
        };
        CardInstance purussaurus = new CardInstance(data, id);
        Assert.True(game.Board.AddCardToBoard(player, purussaurus, biome, game.GetTurnCount));
        return purussaurus;
    }
}
