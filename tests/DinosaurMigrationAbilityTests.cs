using Xunit;

public sealed class DinosaurMigrationAbilityTests
{
    [Fact]
    public void PelagornisMigratesIntoWetlandsForFreeAndPaysForOtherDestinations()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        string[] abilityKeys = new[] { "pelagornis-effect" };
        CardInstance first = AddDinosaur(game, active, BiomeType.Tundra, abilityKeys);
        CardInstance second = AddDinosaur(game, active, BiomeType.Wetlands, abilityKeys);
        Assert.True(active.SpendBiomass(active.GetCurrentBiomass()));
        Assert.True(active.AddBiomass(1));
        Assert.False(game.MigrateCard(active, first, BiomeType.Plains));
        Assert.Equal(1, active.GetCurrentBiomass());
        Assert.Equal(BiomeType.Tundra, first.GetCurrentBiome());
        Assert.Equal(3, first.GetCurrentAttack());

        Assert.True(game.MigrateCard(active, second, BiomeType.Plains));
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(4, second.GetCurrentAttack());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.MigrateCard(active, first, BiomeType.Wetlands));
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(4, first.GetCurrentAttack());
    }
    [Fact]
    public void RunnerMigrationDamagesSmallEnemiesAndReducesEnemyAttackInTheDestination()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent, startingTurn: 2);
        CardInstance runner = AddDinosaur(game, active, BiomeType.Tundra, new[] { "hibbertopterus-scouleri-effect", "ichthyovenator-effect" }, new[] { Keywords.Runner });
        CardInstance lethalTarget = AddDinosaur(game, opponent, BiomeType.Wetlands, health: 1);
        CardInstance smallEnemy = AddDinosaur(game, opponent, BiomeType.Wetlands);
        CardInstance largeEnemy = AddDinosaur(game, opponent, BiomeType.Wetlands, size: 3);
        CardInstance ally = AddDinosaur(game, active, BiomeType.Wetlands);
        CardInstance otherBiomeEnemy = AddDinosaur(game, opponent, BiomeType.Tundra);

        Assert.False(runner.IsTapped());
        Assert.True(game.UseRunner(active, runner, BiomeType.Wetlands));
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Contains(lethalTarget, opponent.Tarpits.GetCards());
        Assert.False(game.Board.IsCardInPlay(lethalTarget));
        Assert.Equal(4, smallEnemy.GetCurrentHealth());
        Assert.Equal(2, smallEnemy.GetCurrentAttack());
        Assert.Equal(5, largeEnemy.GetCurrentHealth());
        Assert.Equal(2, largeEnemy.GetCurrentAttack());
        Assert.Equal(5, ally.GetCurrentHealth());
        Assert.Equal(3, ally.GetCurrentAttack());
        Assert.Equal(5, otherBiomeEnemy.GetCurrentHealth());
        Assert.Equal(3, otherBiomeEnemy.GetCurrentAttack());

        FinishTurn(game, active);
        Assert.Equal(3, smallEnemy.GetCurrentAttack());
        Assert.Equal(3, largeEnemy.GetCurrentAttack());
    }
    [Fact]
    public void MigrationBonusesTrackEachDinosaurAndTurnAcrossNormalAndEffectMoves()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        string[] abilityKeys = new[] { "metriacanthosaurus-effect", "nigersaurus-effect", "sinoceratops-effect" };
        CardInstance first = AddDinosaur(game, active, BiomeType.Tundra, abilityKeys);
        CardInstance second = AddDinosaur(game, active, BiomeType.Tundra, abilityKeys);
        Assert.True(active.AddBiomass(1));
        int initialBiomass = active.GetCurrentBiomass();

        Assert.True(game.MigrateCard(active, first, BiomeType.Wetlands));
        Assert.Equal(initialBiomass, active.GetCurrentBiomass());
        Assert.Equal(6, first.GetCurrentAttack());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.CardEffects.MigrateCard(first, BiomeType.Plains));
        Assert.Equal(initialBiomass, active.GetCurrentBiomass());
        Assert.Equal(8, first.GetCurrentAttack());
        Assert.True(game.CardEffects.MigrateCard(second, BiomeType.Wetlands));
        Assert.Equal(initialBiomass + 1, active.GetCurrentBiomass());
        Assert.Equal(6, second.GetCurrentAttack());

        FinishTurn(game, active);
        Assert.Equal(3, first.GetCurrentAttack());
        Assert.Equal(3, second.GetCurrentAttack());
        int nextTurnBiomass = active.GetCurrentBiomass();
        Assert.True(game.CardEffects.MigrateCard(first, BiomeType.Wetlands));
        Assert.Equal(nextTurnBiomass + 1, active.GetCurrentBiomass());
        Assert.Equal(6, first.GetCurrentAttack());
    }
    private static CardInstance AddDinosaur(GameInstance game, PlayerState controller, BiomeType biome, string[]? abilityKeys = null, KeywordType[]? keywords = null, int health = 5, int size = 2)
    {
        long instanceID = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Migration test dinosaur", TestCardIDs.FromInt((int)instanceID), 0, health, 3, 2, size, -1, "migration-test-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), keywords?.ToList() ?? new List<KeywordType>())
        {
            AbilityKeys = abilityKeys ?? Array.Empty<string>()
        };
        CardInstance card = new CardInstance(data, instanceID);
        Assert.True(game.Board.AddCardToBoard(controller, card, biome, Math.Max(1, game.GetTurnCount - 1)));
        return card;
    }
    private static void FinishTurn(GameInstance game, PlayerState active)
    {
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
    }
}
