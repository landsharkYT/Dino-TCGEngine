using Xunit;

public sealed class AdaptationPassiveTests
{
    [Fact]
    public void InsularDwarfismReducesSizeButNeverBelowOne()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            size: 2);

        Assert.Equal(2, host.GetCurrentSize());
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "insular-dwarfism-effect");

        Assert.Equal(1, host.GetCurrentSize());
    }

    [Fact]
    public void InsularDwarfismAllowsOneFreeAdjacentMigrationPerTurn()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Tundra);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "insular-dwarfism-effect");
        Assert.True(active.AddBiomass(5));

        Assert.True(game.MigrateCard(active, host, BiomeType.Wetlands));

        Assert.Equal(BiomeType.Wetlands, host.GetCurrentBiome());
        Assert.Equal(5, active.GetCurrentBiomass());
        Assert.False(game.MigrateCard(active, host, BiomeType.Plains));
        Assert.Equal(BiomeType.Wetlands, host.GetCurrentBiome());
        Assert.Equal(5, active.GetCurrentBiomass());
    }

    [Fact]
    public void InvalidInsularDwarfismMigrationDoesNotSpendOrConsumeItsUse()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Tundra);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "insular-dwarfism-effect");
        Assert.True(active.AddBiomass(4));

        Assert.False(game.MigrateCard(active, host, BiomeType.Scorched_Earth));
        Assert.Equal(BiomeType.Tundra, host.GetCurrentBiome());
        Assert.Equal(4, active.GetCurrentBiomass());
        Assert.True(game.MigrateCard(active, host, BiomeType.Wetlands));
        Assert.Equal(BiomeType.Wetlands, host.GetCurrentBiome());
        Assert.Equal(4, active.GetCurrentBiomass());
    }

    [Fact]
    public void InsularDwarfismDoesNotBypassNormalMigrationRestrictions()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Tundra);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "insular-dwarfism-effect");
        Assert.True(active.AddBiomass(3));

        Assert.False(game.MigrateCard(opponent, host, BiomeType.Wetlands));
        Assert.Equal(BiomeType.Tundra, host.GetCurrentBiome());
        Assert.Equal(3, active.GetCurrentBiomass());
        Assert.True(game.AddPendingEffect(
            new AdaptationNoOpPendingEffect(active),
            active));
        Assert.False(game.MigrateCard(active, host, BiomeType.Wetlands));
        Assert.Equal(BiomeType.Tundra, host.GetCurrentBiome());
        Assert.Equal(3, active.GetCurrentBiomass());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Combat, game.GetCurrentPhase);
        Assert.False(game.MigrateCard(active, host, BiomeType.Wetlands));
        Assert.Equal(BiomeType.Tundra, host.GetCurrentBiome());
        Assert.Equal(3, active.GetCurrentBiomass());
    }

    [Fact]
    public void BeachedHostCannotUseInsularDwarfismMigration()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Plains);
        Assert.True(host.AddTrait(Traits.Aquatic));
        Assert.True(game.Board.IsBeached(host));
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "insular-dwarfism-effect");
        Assert.True(active.AddBiomass(3));

        Assert.False(game.MigrateCard(active, host, BiomeType.Wetlands));

        Assert.Equal(BiomeType.Plains, host.GetCurrentBiome());
        Assert.Equal(3, active.GetCurrentBiomass());
    }

    [Fact]
    public void NormalMigrationWithoutInsularDwarfismCostsOneBiomass()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Tundra);
        Assert.True(active.AddBiomass(3));

        Assert.True(game.MigrateCard(active, host, BiomeType.Wetlands));

        Assert.Equal(BiomeType.Wetlands, host.GetCurrentBiome());
        Assert.Equal(2, active.GetCurrentBiomass());
    }

    [Fact]
    public void RemovingInsularDwarfismRemovesItsSizeAndFreeMigrationBenefits()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Tundra);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "insular-dwarfism-effect");
        Assert.True(active.AddBiomass(3));

        Assert.Equal(1, host.GetCurrentSize());
        Assert.True(game.Board.DestroyAttachedAdaptations(host));

        Assert.Equal(2, host.GetCurrentSize());
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.True(game.MigrateCard(active, host, BiomeType.Wetlands));
        Assert.Equal(BiomeType.Wetlands, host.GetCurrentBiome());
        Assert.Equal(2, active.GetCurrentBiomass());
    }

    [Fact]
    public void MultipleInsularDwarfismAdaptationsStillAllowOnlyOneMigration()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Tundra);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "insular-dwarfism-effect");
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "insular-dwarfism-effect");

        Assert.True(game.MigrateCard(active, host, BiomeType.Wetlands));
        Assert.False(game.MigrateCard(active, host, BiomeType.Plains));
        Assert.Equal(BiomeType.Wetlands, host.GetCurrentBiome());
    }

    [Fact]
    public void GigantismAddsTwoSizeAndTwoCurrentAndMaximumHp()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            size: 2);
        Assert.Equal(5, host.GetMaxHealth());
        Assert.Equal(5, host.GetCurrentHealth());

        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "gigantism-effect");

        Assert.Equal(4, host.GetCurrentSize());
        Assert.Equal(7, host.GetMaxHealth());
        Assert.Equal(7, host.GetCurrentHealth());
    }

    [Fact]
    public void GigantismAddsTwoCurrentHpWhenAttachedToDamagedHost()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Damage(host, 2);
        Assert.Equal(3, host.GetCurrentHealth());

        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "gigantism-effect");

        Assert.Equal(7, host.GetMaxHealth());
        Assert.Equal(5, host.GetCurrentHealth());
    }

    [Fact]
    public void GigantismHealingCapsAtModifiedMaximumHp()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "gigantism-effect");
        AdaptationAbilityTestFixtures.Damage(host, 4);

        Assert.True(host.ModifyCurrentHealth(100, false));

        Assert.Equal(7, host.GetMaxHealth());
        Assert.Equal(7, host.GetCurrentHealth());
    }

    [Fact]
    public void RemovingGigantismLowersMaximumHpAndClampsCurrentHp()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "gigantism-effect");
        CardInstance adaptation = Assert.Single(host.GetAttachedCards());
        Assert.Equal(7, host.GetCurrentHealth());

        Assert.True(game.Board.DestroyAttachedAdaptations(host));

        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Equal(5, host.GetMaxHealth());
        Assert.Equal(5, host.GetCurrentHealth());
    }

    [Fact]
    public void MultipleGigantismAdaptationsStackTheirBonuses()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "gigantism-effect");
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "gigantism-effect");

        Assert.Equal(6, host.GetCurrentSize());
        Assert.Equal(9, host.GetMaxHealth());
        Assert.Equal(9, host.GetCurrentHealth());
    }

    [Fact]
    public void RegenerationRestoresGigantismModifiedMaximumHp()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            keywords: new[] { Keywords.Regeneration });
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "gigantism-effect");
        Assert.True(active.AddBiomass(2));
        AdaptationAbilityTestFixtures.Damage(host, host.GetCurrentHealth());

        Assert.True(game.Board.ResolveLethalCard(host));

        Assert.True(game.Board.IsCardInPlay(host));
        Assert.Equal(7, host.GetMaxHealth());
        Assert.Equal(7, host.GetCurrentHealth());
    }

    [Fact]
    public void GigantismBonusDoesNotRemainAfterHostLeavesAndReturnsToPlay()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "gigantism-effect");
        Assert.Equal(4, host.GetCurrentSize());
        Assert.Equal(7, host.GetCurrentHealth());

        Assert.True(game.Board.SendCardToTarpits(host));

        Assert.Equal(2, host.GetCurrentSize());
        Assert.Equal(5, host.GetMaxHealth());
        Assert.Equal(5, host.GetCurrentHealth());
        Assert.True(game.Board.AddCardToBoard(active, host, BiomeType.Wetlands));
        Assert.Equal(2, host.GetCurrentSize());
        Assert.Equal(5, host.GetMaxHealth());
        Assert.Equal(5, host.GetCurrentHealth());
    }
}
