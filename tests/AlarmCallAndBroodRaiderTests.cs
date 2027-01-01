using Xunit;

public sealed class AlarmCallAndBroodRaiderTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void AlarmCallOffersAnotherSameBiomeBlockerAfterCommit(bool select, bool removeBeforeChoice)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance firstAttacker = AddAttacker(game, active, BiomeType.Plains);
        CardInstance secondAttacker = AddAttacker(game, active, BiomeType.Plains);
        CardInstance remoteAttacker = AddAttacker(game, active, BiomeType.Tundra);
        CardInstance host = AddBlocker(game, defender, BiomeType.Plains);
        CardInstance target = AddBlocker(game, defender, BiomeType.Plains);
        CardInstance remote = AddBlocker(game, defender, BiomeType.Tundra);
        AdaptationAbilityTestFixtures.Attach(game, defender, host, "alarm-call-effect");
        int startingAttack = target.GetCurrentAttack();

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { firstAttacker, secondAttacker, remoteAttacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, firstAttacker, host));
        Assert.True(game.ProposeBlock(defender, secondAttacker, target));
        Assert.True(game.ProposeBlock(defender, remoteAttacker, remote));
        Assert.False(game.HasPendingEffects());

        Assert.True(game.CommitProposedBlocks(defender));
        Assert.True(game.HasPendingEffects());
        Assert.Equal(startingAttack, target.GetCurrentAttack());
        BeachedTestFixtures.ResolveTopEffect(game);

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(defender));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(target, Assert.Single(choice.SelectableCards));
        Assert.Null(game.GetPendingCardChoice(active));
        Assert.False(game.SubmitPendingCardChoice(defender, remote));
        if (removeBeforeChoice)
        {
            Assert.True(game.CombatState.MarkRemovedFromCombat(target));
        }

        Assert.True(game.SubmitPendingCardChoice(defender, select ? target : null));
        Assert.Equal(startingAttack + (select && !removeBeforeChoice ? 2 : 0), target.GetCurrentAttack());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.Equal(startingAttack, target.GetCurrentAttack());
    }
    [Theory]
    [InlineData(1, false, true)]
    [InlineData(1, true, true)]
    [InlineData(2, false, false)]
    public void BroodRaiderTriggersOncePerCopyForSizeOneBlockers(int size, bool corrosiveSpit, bool triggers)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddAttacker(game, active, BiomeType.Plains, Keywords.Fearsome);
        CardInstance firstBlocker = AddBlocker(game, defender, BiomeType.Plains, size, corrosiveSpit ? new[] { Keywords.CorrosiveSpit } : Array.Empty<KeywordType>());
        CardInstance secondBlocker = AddBlocker(game, defender, BiomeType.Plains, size);
        CardInstance firstCopy = AdaptationAbilityTestFixtures.Attach(game, active, attacker, "brood-raider-effect");
        CardInstance secondCopy = AdaptationAbilityTestFixtures.Attach(game, active, attacker, "brood-raider-effect");
        int health = defender.GetHealth();

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, firstBlocker));
        Assert.True(game.ProposeBlock(defender, attacker, secondBlocker));
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.True(game.CommitProposedBlocks(defender));
        Assert.Equal(health, defender.GetHealth());
        Assert.Equal(corrosiveSpit, active.Tarpits.Contains(firstCopy));
        Assert.Equal(corrosiveSpit, active.Tarpits.Contains(secondCopy));
        Assert.Equal(triggers ? 2 : 0, game.GetPendingEffectViews().Count);

        if (triggers)
        {
            BeachedTestFixtures.ResolveTopEffect(game);
            BeachedTestFixtures.ResolveTopEffect(game);
        }

        Assert.False(game.HasPendingEffects());
        Assert.Equal(health - (triggers ? 2 : 0), defender.GetHealth());
    }
    private static CardInstance AddAttacker(GameInstance game, PlayerState controller, BiomeType biome, params KeywordType[] extraKeywords)
    {
        return AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, controller, biome, keywords: extraKeywords.Prepend(Keywords.Haste));
    }
    private static CardInstance AddBlocker(GameInstance game, PlayerState controller, BiomeType biome, int size = 2, KeywordType[]? keywords = null)
    {
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, controller, biome, size: size, keywords: keywords);
        Assert.False(blocker.IsTapped());
        return blocker;
    }
}
