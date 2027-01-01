using Xunit;

public sealed class ArchimylacrisTests
{
    private const string AbilityKey = "archimylacris-effect";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PendingReturnMovesTheDetachedAdaptationToItsOwnersChosenZone(bool returnToHand)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState hostController, out PlayerState owner);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, owner, host, AbilityKey);
        Assert.False(game.Board.CompleteArchimylacrisReturn(adaptation, owner, returnToHand));
        Assert.Same(adaptation, host.DetachSpecificCard(adaptation.GetInstanceID()));
        Assert.True(adaptation.HoldAttachedCardForReturnChoice());

        Assert.True(CardZones.IsValidZone(CardZones.PendingReturn));
        Assert.Equal(CardZones.PendingReturn, adaptation.GetCurrentZoneName());
        Assert.Same(owner, game.Board.GetController(adaptation));
        Assert.False(adaptation.HoldAttachedCardForReturnChoice());
        Assert.False(owner.Hand.Contains(adaptation));
        Assert.False(owner.Tarpits.Contains(adaptation));
        Assert.False(game.Board.CompleteArchimylacrisReturn(adaptation, hostController, returnToHand));

        Assert.True(game.Board.CompleteArchimylacrisReturn(adaptation, owner, returnToHand));

        Assert.Equal(returnToHand ? CardZones.Hand : CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Equal(returnToHand, owner.Hand.Contains(adaptation));
        Assert.Equal(!returnToHand, owner.Tarpits.Contains(adaptation));
        Assert.False(hostController.Hand.Contains(adaptation));
        Assert.False(hostController.Tarpits.Contains(adaptation));
        Assert.Null(game.Board.GetController(adaptation));
        Assert.False(game.Board.CompleteArchimylacrisReturn(adaptation, owner, returnToHand));
    }
    [Fact]
    public void DirectRemovalBuffersEffectsFromOtherHostsInTheDeathBiome()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance dyingDinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance sameBiomeHost = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance otherBiomeHost = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Wetlands);
        CardInstance dyingHostAttachment = AdaptationAbilityTestFixtures.Attach(game, active, dyingDinosaur, AbilityKey);
        CardInstance eligible = AdaptationAbilityTestFixtures.Attach(game, opponent, sameBiomeHost, AbilityKey);
        AdaptationAbilityTestFixtures.Attach(game, opponent, otherBiomeHost, AbilityKey);

        Assert.True(game.Board.SendCardToTarpits(dyingDinosaur));

        Assert.True(active.Tarpits.Contains(dyingDinosaur));
        Assert.False(game.HasPendingEffects());
        Assert.Equal(0, opponent.GetCurrentBiomass());
        IReadOnlyList<PendingEffect> effects = game.Board.TakeArchimylacrisEffects();
        Assert.Equal(2, effects.Count);
        Assert.Same(dyingHostAttachment, Assert.Single(effects.OfType<ArchimylacrisHostDeathChoiceEffect>()).Source);
        ArchimylacrisBiomassEffect effect = Assert.Single(effects.OfType<ArchimylacrisBiomassEffect>());
        Assert.Same(eligible, effect.Source);
        Assert.Same(opponent, effect.Controller);
        Assert.Empty(game.Board.TakeArchimylacrisEffects());
    }
    [Fact]
    public void TarpitsBatchCapturesBothAttachmentsBeforeRemovingEitherHost()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance firstHost = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance secondHost = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        CardInstance firstAttachment = AdaptationAbilityTestFixtures.Attach(game, active, firstHost, AbilityKey);
        CardInstance secondAttachment = AdaptationAbilityTestFixtures.Attach(game, opponent, secondHost, AbilityKey);
        Assert.True(firstHost.SendToTarpits());
        Assert.True(secondHost.SendToTarpits());

        Assert.True(game.Board.CollectCardsSentToTarpits());

        Assert.True(active.Tarpits.Contains(firstHost));
        Assert.True(opponent.Tarpits.Contains(secondHost));
        Assert.False(game.HasPendingEffects());
        IReadOnlyList<PendingEffect> effects = game.Board.TakeArchimylacrisEffects();
        Assert.Equal(4, effects.Count);
        Assert.Contains(effects.OfType<ArchimylacrisBiomassEffect>(), effect => effect.Source == firstAttachment && effect.Controller == active);
        Assert.Contains(effects.OfType<ArchimylacrisBiomassEffect>(), effect => effect.Source == secondAttachment && effect.Controller == opponent);
        Assert.Contains(effects.OfType<ArchimylacrisHostDeathChoiceEffect>(), effect => effect.Source == firstAttachment && effect.Controller == active);
        Assert.Contains(effects.OfType<ArchimylacrisHostDeathChoiceEffect>(), effect => effect.Source == secondAttachment && effect.Controller == opponent);
        Assert.True(game.Board.CollectCardsSentToTarpits());
        Assert.Empty(game.Board.TakeArchimylacrisEffects());
    }
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void HostControllerChoosesTheDestinationInTheAdaptationOwnersZones(bool returnToHand, bool collected)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState hostController, out PlayerState owner);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, owner, host, AbilityKey);
        if (collected)
        {
            Assert.True(host.SendToTarpits());
            Assert.True(game.Board.CollectCardsSentToTarpits());
        }
        else
        {
            Assert.True(game.Board.SendCardToTarpits(host));
        }

        Assert.True(hostController.Tarpits.Contains(host));
        Assert.Empty(host.GetAttachedCards());
        Assert.Equal(CardZones.PendingReturn, adaptation.GetCurrentZoneName());
        Assert.Same(owner, game.Board.GetController(adaptation));
        Assert.False(owner.Hand.Contains(adaptation));
        Assert.False(owner.Tarpits.Contains(adaptation));
        Assert.True(game.FlushArchimylacrisEffects());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(hostController));
        Assert.Same(hostController, choice.Controller);
        Assert.Same(adaptation, Assert.Single(choice.SelectableCards));
        Assert.True(choice.AllowsNoSelection);
        Assert.Null(game.GetPendingCardChoice(owner));
        Assert.False(game.SubmitPendingCardChoice(owner, adaptation));
        Assert.True(game.SubmitPendingCardChoice(hostController, returnToHand ? adaptation : null));

        Assert.Equal(returnToHand ? CardZones.Hand : CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Equal(returnToHand, owner.Hand.Contains(adaptation));
        Assert.Equal(!returnToHand, owner.Tarpits.Contains(adaptation));
        Assert.False(hostController.Hand.Contains(adaptation));
        Assert.False(hostController.Tarpits.Contains(adaptation));
        Assert.Null(game.Board.GetController(adaptation));
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void ExilingTheHostSendsArchimylacrisToTarpitsWithoutAChoice()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState hostController, out PlayerState owner);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, hostController);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, owner, host, AbilityKey);

        Assert.True(host.SendToExile());
        Assert.True(game.Board.RemoveCardFromBoard(host));

        Assert.Equal("exile", host.GetCurrentZoneName());
        Assert.True(owner.Tarpits.Contains(adaptation));
        Assert.Null(game.Board.GetController(adaptation));
        Assert.Empty(game.Board.TakeArchimylacrisEffects());
    }
    [Fact]
    public void LethalInstantLeavesArchimylacrisPendingForItsOwnPriorityPasses()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance victim = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains, maxHealth: 2, traits: new[] { Traits.Flying });
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);
        long id = AdaptationAbilityTestFixtures.NextInstanceId();
        EffectCardData data = new("Meganeura", TestCardIDs.FromInt((int)id), 0, -1, CardType.Instant)
        {
            AbilityKeys = new[] { "meganeura-effect" },
            Traits = new[] { Traits.Swarm }
        };
        CardInstance instant = GameEngineCliHarness.InHand(active, new CardInstance(data, id));
        Assert.True(game.OpenResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant, victim));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(opponent.Tarpits.Contains(victim));
        Assert.True(active.Tarpits.Contains(instant));
        Assert.Equal(adaptation.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
        Assert.Equal(0, opponent.GetCurrentBiomass());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(1, opponent.GetCurrentBiomass());
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void CombatWaitsForSecondHitChoiceBeforeQueuingFirstHitDeathTrigger()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance firstAttacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, attack: 3, keywords: new[] { Keywords.Haste });
        CardInstance doubleStriker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, attack: 4, keywords: new[] { Keywords.Haste, Keywords.DoubleStrike, Keywords.Stampede });
        CardInstance firstBlocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, BiomeType.Plains, maxHealth: 1, attack: 0, defense: 0);
        CardInstance secondBlocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, BiomeType.Plains, maxHealth: 3, attack: 0, defense: 0);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, defender, firstAttacker, AbilityKey);
        CardInstance tail = AdaptationAbilityTestFixtures.Attach(game, defender, secondBlocker, "tail-autotomy-effect");
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { firstAttacker, doubleStriker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, firstAttacker, firstBlocker));
        Assert.True(game.ProposeBlock(defender, doubleStriker, secondBlocker));
        Assert.True(game.CommitProposedBlocks(defender));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.ResolveCombat());

        Assert.True(defender.Tarpits.Contains(firstBlocker));
        Assert.Equal(1, secondBlocker.GetCurrentHealth());
        Assert.Contains(tail, Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(defender)).SelectableCards);
        Assert.False(game.IsResponseWindowOpen());
        Assert.False(game.HasPendingEffects());
        Assert.Equal(0, defender.GetCurrentBiomass());

        Assert.True(game.SubmitPendingCardChoice(defender, tail));

        Assert.Equal(GameInstance.CombatStep.None, game.CombatState.Step);
        Assert.True(defender.Tarpits.Contains(tail));
        Assert.Equal(adaptation.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(1, defender.GetCurrentBiomass());
    }
    [Fact]
    public void LethalBleedKeepsTheGameInUpkeepAndUpkeepDamageRunsOnce()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState active, out PlayerState opponent);
        CardInstance victim = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, maxHealth: 1);
        CardInstance otherBleedingDinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);
        Assert.True(victim.AddCounter(Counters.Bleed.Name, 1));
        Assert.True(otherBleedingDinosaur.AddCounter(Counters.Bleed.Name, 1));
        Assert.True(game.AdvancePhase());

        Assert.True(game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.True(active.Tarpits.Contains(victim));
        Assert.Equal(4, otherBleedingDinosaur.GetCurrentHealth());
        Assert.Equal(adaptation.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
        Assert.False(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(1, opponent.GetCurrentBiomass());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Draw, game.GetCurrentPhase);
        Assert.Equal(4, otherBleedingDinosaur.GetCurrentHealth());
    }
    [Fact]
    public void CleanupWaitsForBufferedEffectsBeforeSwitchingPlayers()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState opponent);
        CardInstance victim = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.CommitProposedBlocks(opponent));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
        int turn = game.GetTurnCount;
        Assert.True(game.Board.SendCardToTarpits(victim));

        Assert.True(game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
        Assert.Equal(turn, game.GetTurnCount);
        Assert.Same(active, game.GetActivePlayer());
        Assert.False(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(1, opponent.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Untap, game.GetCurrentPhase);
        Assert.Equal(turn + 1, game.GetTurnCount);
        Assert.Same(opponent, game.GetActivePlayer());
    }
    [Fact]
    public void PlayingLavaEruptionQueuesTheDeathTriggerDuringMain()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, maxHealth: 5);
        CardInstance victim = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains, maxHealth: 4);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, opponent, host, AbilityKey);
        long id = AdaptationAbilityTestFixtures.NextInstanceId();
        EffectCardData data = new("Lava Eruption", TestCardIDs.FromInt((int)id), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { BuiltInPhenomenonEffectRegistry.LavaEruptionAbilityKey }
        };
        CardInstance phenomenon = GameEngineCliHarness.InHand(active, new CardInstance(data, id));

        Assert.True(game.PlayCard(active, phenomenon, BiomeType.None));

        Assert.True(opponent.Tarpits.Contains(victim));
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.Equal(adaptation.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
        Assert.Equal(0, opponent.GetCurrentBiomass());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(1, opponent.GetCurrentBiomass());
    }
    [Fact]
    public void AttackDeclarationIncludesBufferedDeathTriggers()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, keywords: new[] { Keywords.Haste });
        CardInstance victim = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, BiomeType.Plains);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, defender, attacker, AbilityKey);
        Assert.True(game.Board.SendCardToTarpits(victim));

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));

        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, game.CombatState.Step);
        Assert.Equal(adaptation.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
        Assert.Equal(0, defender.GetCurrentBiomass());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(1, defender.GetCurrentBiomass());
    }
}
