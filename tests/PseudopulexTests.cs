using Xunit;

public sealed class PseudopulexTests
{
    private const string AbilityKey = "pseudopulex-effect";

    [Fact]
    public void DamageDoublesEachHostUpkeepUntilLethalCleanup()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState hostController, out PlayerState owner);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController, maxHealth: 15);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, owner, host, AbilityKey);

        foreach (int healthAfterDamage in new[] { 14, 12, 8 })
        {
            int healthBeforeDamage = host.GetCurrentHealth();
            Assert.True(game.AdvancePhase());
            Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
            Assert.Equal(adaptation.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
            Assert.Same(hostController, game.GetPriorityPlayer());
            Assert.Equal(healthBeforeDamage, host.GetCurrentHealth());
            AdaptationAbilityTestFixtures.ResolveTopEffect(game);
            Assert.Equal(healthAfterDamage, host.GetCurrentHealth());
            GameTestSetup.CloseEmptyResponseWindow(game);

            GameTestSetup.AdvanceEmptyTurns(game, game.GetTurnCount + 1);
            Assert.Same(owner, game.GetActivePlayer());
            Assert.True(game.AdvancePhase());
            Assert.False(game.HasPendingEffects());
            Assert.Equal(healthAfterDamage, host.GetCurrentHealth());
            GameTestSetup.AdvanceEmptyTurns(game, game.GetTurnCount + 1);
        }

        Assert.True(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(hostController.Tarpits.Contains(host));
        Assert.True(owner.Tarpits.Contains(adaptation));
        Assert.Null(game.Board.GetController(host));
        Assert.Null(game.Board.GetController(adaptation));
        Assert.Equal(1, adaptation.GetPseudopulexNextDamage());
    }
    [Fact]
    public void RemovingTheAttachmentBeforeResolutionCancelsDamageAndResetsIt()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState hostController, out PlayerState owner);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, owner, host, AbilityKey);
        Assert.True(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);
        GameTestSetup.AdvanceEmptyTurns(game, game.GetTurnCount + 2);

        Assert.Equal(2, adaptation.GetPseudopulexNextDamage());
        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());
        Assert.True(game.Board.SacrificeAttachedAdaptation(host, adaptation));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(4, host.GetCurrentHealth());
        Assert.Equal(1, adaptation.GetPseudopulexNextDamage());
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void PendingTransferKeepsTheAttachmentOwnerAndResetsDamage()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, active, host, AbilityKey);
        adaptation.AdvancePseudopulexDamage();
        PseudopulexBlockTransferEffect effect = new(adaptation, host, blocker, active);

        Assert.True(game.AddPendingEffect(effect, active));
        Assert.Equal(2, adaptation.GetPseudopulexNextDamage());
        Assert.Same(adaptation, Assert.Single(host.GetAttachedCards()));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Empty(host.GetAttachedCards());
        Assert.Same(adaptation, Assert.Single(blocker.GetAttachedCards()));
        Assert.Equal(CardZones.Attached, adaptation.GetCurrentZoneName());
        Assert.Same(active, game.Board.GetController(adaptation));
        Assert.Equal(1, adaptation.GetPseudopulexNextDamage());
    }
    [Fact]
    public void TransferToThickHideLeavesTheAttachmentAndDamageWithTheOriginalHost()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, keywords: new[] { Keywords.ThickHide });
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, active, host, AbilityKey);
        adaptation.AdvancePseudopulexDamage();

        Assert.False(game.Board.TransferPseudopulex(host, blocker, adaptation));

        Assert.Same(adaptation, Assert.Single(host.GetAttachedCards()));
        Assert.Empty(blocker.GetAttachedCards());
        Assert.Equal(2, adaptation.GetPseudopulexNextDamage());
    }
    [Fact]
    public void PendingTransferFinishesWithoutMovingTheAttachmentWhenTheBlockerLeaves()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, active, host, AbilityKey);
        adaptation.AdvancePseudopulexDamage();
        Assert.True(game.AddPendingEffect(new PseudopulexBlockTransferEffect(adaptation, host, blocker, active), active));
        Assert.True(game.Board.SendCardToTarpits(blocker));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Same(adaptation, Assert.Single(host.GetAttachedCards()));
        Assert.Equal(2, adaptation.GetPseudopulexNextDamage());
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void TransferFinishesHarmlesslyIfTheFinalizedBlockerGainsThickHide()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, keywords: new[] { Keywords.Haste });
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, active, attacker, AbilityKey);
        adaptation.AdvancePseudopulexDamage();

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, blocker));
        Assert.True(game.CommitProposedBlocks(defender));
        Assert.Equal(blocker.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).TargetInstanceId);
        Assert.True(blocker.AddKeyword(Keywords.ThickHide.Name, 1));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.False(game.HasPendingEffects());
        Assert.Same(adaptation, Assert.Single(attacker.GetAttachedCards()));
        Assert.Empty(blocker.GetAttachedCards());
        Assert.Equal(2, adaptation.GetPseudopulexNextDamage());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
    }
    [Theory]
    [InlineData(false, false, 0)]
    [InlineData(true, false, 1)]
    [InlineData(true, true, -1)]
    public void FinalizedFearsomeBlockQueuesTransferToTheFirstEligibleBlocker(bool firstHasThickHide, bool secondHasThickHide, int destinationIndex)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, keywords: new[] { Keywords.Haste, Keywords.Fearsome });
        CardInstance firstBlocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, keywords: firstHasThickHide ? new[] { Keywords.ThickHide } : null);
        CardInstance secondBlocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, keywords: secondHasThickHide ? new[] { Keywords.ThickHide } : null);
        CardInstance friendlyAdaptation = AdaptationAbilityTestFixtures.Attach(game, active, attacker, AbilityKey);
        CardInstance enemyAdaptation = AdaptationAbilityTestFixtures.Attach(game, defender, attacker, AbilityKey);
        friendlyAdaptation.AdvancePseudopulexDamage();

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, firstBlocker));
        Assert.True(game.ProposeBlock(defender, attacker, secondBlocker));
        Assert.False(game.HasPendingEffects());
        Assert.True(game.CommitProposedBlocks(defender));

        if (destinationIndex < 0)
        {
            Assert.False(game.HasPendingEffects());
            Assert.Contains(friendlyAdaptation, attacker.GetAttachedCards());
            Assert.Equal(2, friendlyAdaptation.GetPseudopulexNextDamage());
            return;
        }

        CardInstance destination = destinationIndex == 0 ? firstBlocker : secondBlocker;
        CardInstance otherBlocker = destinationIndex == 0 ? secondBlocker : firstBlocker;
        PendingEffectView transfer = Assert.Single(game.GetPendingEffectViews());
        Assert.Equal(friendlyAdaptation.GetInstanceID(), transfer.SourceInstanceId);
        Assert.Equal(destination.GetInstanceID(), transfer.TargetInstanceId);
        Assert.Contains(friendlyAdaptation, attacker.GetAttachedCards());
        Assert.Equal(2, friendlyAdaptation.GetPseudopulexNextDamage());
        Assert.False(game.ResolveCombat());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Same(friendlyAdaptation, Assert.Single(destination.GetAttachedCards()));
        Assert.Empty(otherBlocker.GetAttachedCards());
        Assert.Same(enemyAdaptation, Assert.Single(attacker.GetAttachedCards()));
        Assert.Same(active, game.Board.GetController(friendlyAdaptation));
        Assert.Equal(1, friendlyAdaptation.GetPseudopulexNextDamage());
    }
    [Fact]
    public void DamageSaturatesAtTheMaximumInteger()
    {
        CardInstance adaptation = AdaptationAbilityTestFixtures.CreateAdaptation(AdaptationAbilityTestFixtures.NextInstanceId(), AbilityKey);
        for (int doubling = 0; doubling < 30; doubling++)
        {
            adaptation.AdvancePseudopulexDamage();
        }
        Assert.Equal(1 << 30, adaptation.GetPseudopulexNextDamage());

        adaptation.AdvancePseudopulexDamage();
        Assert.Equal(int.MaxValue, adaptation.GetPseudopulexNextDamage());
        adaptation.AdvancePseudopulexDamage();
        Assert.Equal(int.MaxValue, adaptation.GetPseudopulexNextDamage());
    }
}
