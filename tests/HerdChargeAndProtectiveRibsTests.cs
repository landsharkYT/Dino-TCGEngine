using Xunit;

public sealed class HerdChargeAndProtectiveRibsTests
{
    [Fact]
    public void HerdChargeRequiresHerbivoreAtAnnouncementAndResolution()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        CardInstance adaptation = AdaptationAbilityTestFixtures.CreateAdaptation(AdaptationAbilityTestFixtures.NextInstanceId(), "herd-charge-effect");
        GameEngineCliHarness.InHand(active, adaptation);

        Assert.False(game.PlayAdaptation(active, adaptation, host));
        Assert.Contains(adaptation, active.Hand.GetCards());
        Assert.False(game.IsResponseWindowOpen());

        Assert.True(host.AddTrait(Traits.Herbivore));
        Assert.True(game.PlayAdaptation(active, adaptation, host));
        Assert.True(host.RemoveTrait(Traits.Herbivore));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.DoesNotContain(adaptation, host.GetAttachedCards());
        Assert.Contains(adaptation, active.Tarpits.GetCards());
    }
    [Theory]
    [InlineData(BiomeType.Plains, true)]
    [InlineData(BiomeType.Tundra, false)]
    public void HerdChargeGrantsStampedeThroughCombatWhenHerbivoresAttackTogether(BiomeType otherBiome, bool grantsStampede)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState defender);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, traits: new[] { Traits.Herbivore }, keywords: new[] { Keywords.Haste });
        CardInstance other = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, otherBiome, traits: new[] { Traits.Herbivore }, keywords: new[] { Keywords.Haste });
        AdaptationAbilityTestFixtures.Attach(game, active, host, "herd-charge-effect");

        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { host, other }));
        Assert.Equal(grantsStampede, game.HasPendingEffects());
        Assert.False(host.HasKeyword(Keywords.Stampede.Name));
        if (grantsStampede)
        {
            AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        }

        Assert.Equal(grantsStampede, host.HasKeyword(Keywords.Stampede.Name));
        Assert.False(other.HasKeyword(Keywords.Stampede.Name));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.CommitProposedBlocks(defender));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.False(host.HasKeyword(Keywords.Stampede.Name));
    }
    [Theory]
    [InlineData(false, 3, 2, true)]
    [InlineData(true, 3, 2, true)]
    [InlineData(false, 1, 0, false)]
    public void ProtectiveRibsReducesPunctureHitsAndPreventsTriggersAtZeroDamage(bool useAmbush, int attack, int expectedDamage, bool expectsPoison)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState defender);
        KeywordType punctureSource = useAmbush ? Keywords.AquaticAmbush : Keywords.Puncture;
        CardInstance attacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, useAmbush ? BiomeType.Wetlands : BiomeType.Plains, attack: attack, keywords: new[] { Keywords.Haste, Keywords.Venomous, punctureSource });
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, BiomeType.Plains, attack: 0, defense: 3);
        AdaptationAbilityTestFixtures.Attach(game, defender, blocker, "protective-ribs-effect");
        Assert.False(blocker.IsTapped());

        if (useAmbush)
        {
            Assert.True(game.CardEffects.MigrateCard(attacker, BiomeType.Plains));
            Assert.True(attacker.HasAquaticAmbush());
        }

        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, blocker));
        Assert.True(game.CommitProposedBlocks(defender));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());

        Assert.False(attacker.HasAquaticAmbush());
        Assert.Equal(blocker.GetMaxHealth() - expectedDamage, blocker.GetCurrentHealth());
        Assert.Equal(expectsPoison, blocker.HasCounter(Counters.Poison.Name));
    }
}
