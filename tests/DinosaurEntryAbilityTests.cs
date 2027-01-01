using Xunit;

public sealed class DinosaurEntryAbilityTests
{
    [Fact]
    public void IntimidateChoosesTargetAfterEntry()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.Intimidate }));

        Assert.True(source.ModifyCurrentSize(1));
        Assert.True(game.PlayCard(fixture.Active, source, BiomeType.Plains));

        Assert.True(source.IsInPlay());
        Assert.True(target.CanBlockOnTurn(game.GetTurnCount));

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(fixture.Active));
        Assert.Contains(target, choice.SelectableCards);

        Assert.True(game.SubmitPendingCardChoice(fixture.Active, target));
        Assert.True(target.CanBlockOnTurn(game.GetTurnCount));

        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.False(target.CanBlockOnTurn(game.GetTurnCount));
    }
    [Fact]
    public void SwallowWholeAndIntimidateAskSeparately()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.SwallowWhole, Keywords.Intimidate }));

        Assert.True(source.ModifyCurrentSize(1));
        Assert.True(game.PlayCard(fixture.Active, source, BiomeType.Plains));

        PendingCardChoice first = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(fixture.Active));
        Assert.Contains("Swallow Whole", first.Prompt);
        Assert.True(game.SubmitPendingCardChoice(fixture.Active, null));

        PendingCardChoice second = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(fixture.Active));
        Assert.Contains("Intimidate", second.Prompt);
        Assert.Contains(target, second.SelectableCards);
        Assert.True(game.SubmitPendingCardChoice(fixture.Active, target));

        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.True(target.IsInPlay());
        Assert.False(target.CanBlockOnTurn(game.GetTurnCount));
    }
    [Fact]
    public void TarpitsRemovalKeepsCharacteristicsFromBeforeAttachmentCleanup()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance dinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.KeenEyes });
        Assert.True(dinosaur.ModifyCurrentSize(3));
        int sizeWithoutAdaptation = dinosaur.GetCurrentSize();
        AdaptationAbilityTestFixtures.Attach(game, fixture.Active, dinosaur, "insular-dwarfism-effect");
        long playGeneration = dinosaur.GetPlayGeneration();
        Assert.Equal(sizeWithoutAdaptation - 2, dinosaur.GetCurrentSize());

        Assert.True(game.Board.SendCardToTarpits(dinosaur));

        Assert.Empty(dinosaur.GetAttachedCards());
        Assert.True(dinosaur.TryGetLastInPlayCharacteristics(playGeneration, out BiomeType biome, out int size, out bool hadKeenEyes));
        Assert.Equal(BiomeType.Plains, biome);
        Assert.Equal(sizeWithoutAdaptation - 2, size);
        Assert.True(hadKeenEyes);
        Assert.False(dinosaur.TryGetLastInPlayCharacteristics(playGeneration + 1, out _, out _, out _));
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TargetedEntryEffectSkipsTargetThatLeavesAndReturns(bool swallowWhole)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        KeywordType keyword = swallowWhole ? Keywords.SwallowWhole : Keywords.Intimidate;
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { keyword }));
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(source.ModifyCurrentSize(1));
        Assert.True(game.PlayCard(fixture.Active, source, BiomeType.Plains));

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(fixture.Active));
        Assert.Contains(target, choice.SelectableCards);
        Assert.True(game.SubmitPendingCardChoice(fixture.Active, target));
        Assert.True(game.HasPendingEffects());

        Assert.True(game.Board.SendCardToTarpits(target));
        Assert.True(fixture.Opponent.Tarpits.Remove(target));
        Assert.True(game.Board.AddCardToBoard(fixture.Opponent, target, BiomeType.Plains, game.GetTurnCount));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(game.Board.IsCardInPlay(target));
        Assert.True(target.CanBlockOnTurn(game.GetTurnCount));
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TargetedEntryEffectUsesLastInPlayBiomeAndKeenEyesWhenSourceReturns(bool swallowWhole)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        KeywordType keyword = swallowWhole ? Keywords.SwallowWhole : Keywords.Intimidate;
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { keyword }));
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(source.ModifyCurrentSize(1));
        Assert.True(game.PlayCard(fixture.Active, source, BiomeType.Plains));

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(fixture.Active));
        Assert.Contains(target, choice.SelectableCards);
        Assert.True(game.SubmitPendingCardChoice(fixture.Active, target));
        Assert.True(game.HasPendingEffects());

        Assert.True(game.Board.MigrateCardByEffect(source, BiomeType.Wetlands));
        Assert.True(game.Board.MigrateCardByEffect(target, BiomeType.Wetlands));
        Assert.True(target.AddKeyword(Keywords.Camo.Name, 1));
        Assert.True(source.AddTemporaryKeywordModifier(Keywords.KeenEyes, game.GetTurnCount, TemporaryStatModifierDuration.EndOfTurn, game.GetTurnCount));
        Assert.True(game.Board.SendCardToTarpits(source));
        Assert.True(fixture.Active.Tarpits.Remove(source));
        Assert.True(game.Board.AddCardToBoard(fixture.Active, source, BiomeType.Tundra, game.GetTurnCount));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(swallowWhole, target.IsInTarpits());
        Assert.Equal(!swallowWhole, game.Board.IsCardInPlay(target));
        if (!swallowWhole)
        {
            Assert.False(target.CanBlockOnTurn(game.GetTurnCount));
        }
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void IntimidateUsesSourceSizeFromBeforeAttachmentCleanup()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.Intimidate }));
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(source.ModifyCurrentSize(1));
        Assert.True(game.PlayCard(fixture.Active, source, BiomeType.Plains));

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(fixture.Active));
        Assert.Contains(target, choice.SelectableCards);
        Assert.True(game.SubmitPendingCardChoice(fixture.Active, target));
        Assert.True(game.HasPendingEffects());
        AdaptationAbilityTestFixtures.Attach(game, fixture.Active, source, "insular-dwarfism-effect");
        Assert.True(source.GetCurrentSize() <= target.GetCurrentSize());

        Assert.True(game.Board.SendCardToTarpits(source));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(target.CanBlockOnTurn(game.GetTurnCount));
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TargetedEntryEffectSkipsADinosaurWhoseControllerMappingWasRemoved(bool swallowWhole)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        KeywordType keyword = swallowWhole ? Keywords.SwallowWhole : Keywords.Intimidate;
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { keyword }));
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(source.ModifyCurrentSize(1));
        Assert.True(game.PlayCard(fixture.Active, source, BiomeType.Plains));

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(fixture.Active));
        Assert.Contains(target, choice.SelectableCards);
        Assert.True(game.SubmitPendingCardChoice(fixture.Active, target));
        Assert.True(game.HasPendingEffects());

        game.Board.RemoveController(target);
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(game.Board.IsCardInPlay(target));
        Assert.True(target.CanBlockOnTurn(game.GetTurnCount));
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidEntryTurnLeavesDinosaurAndBoardUnchanged(int currentTurn)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance dinosaur = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur());

        Assert.False(dinosaur.DinoEnterPlay(BiomeType.Plains, currentTurn));
        Assert.False(fixture.Game.Board.AddCardToBoard(fixture.Active, dinosaur, BiomeType.Plains, currentTurn));

        Assert.Equal(CardZones.Hand, dinosaur.GetCurrentZoneName());
        Assert.Equal(BiomeType.None, dinosaur.GetCurrentBiome());
        Assert.True(fixture.Active.Hand.Contains(dinosaur));
        Assert.False(fixture.Game.Board.IsCardInPlay(dinosaur));
        Assert.Null(fixture.Game.Board.GetController(dinosaur));
    }
    [Fact]
    public void NewlyPlayedDinosaurExplainsSummoningSicknessToPlayersAndAgents()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance dinosaur = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur());

        Assert.True(game.PlayCard(fixture.Active, dinosaur, BiomeType.Plains));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.False(dinosaur.IsTapped());
        Assert.False(dinosaur.CanAttackOnTurn(game.GetTurnCount));
        Assert.False(dinosaur.CanPayTapCostOnTurn(game.GetTurnCount));
        Assert.True(dinosaur.CanBlockOnTurn(game.GetTurnCount));

        string view = new GameStatePrinter().RenderPlayerView(game, fixture.Active, fixture.First, fixture.Second);

        Assert.Contains("Summoning sickness: can block", view);
        Assert.DoesNotContain("Cannot attack through turn -1", view);

        AgentObservation observation = game.GetAgentObservationFor(fixture.Active, AgentDecisionKind.TurnAction);
        AgentCardObservation observedCard = Assert.Single(observation.CardsInPlay, card => card.InstanceId == dinosaur.GetInstanceID());

        Assert.Equal(false, observedCard.CanAttackThisTurn);
        Assert.Equal(false, observedCard.CanPayTapCostThisTurn);
        Assert.Equal(true, observedCard.CanBlockThisTurn);
        Assert.Contains(observedCard.Statuses, status => status.Code == "summoning-sickness");
    }
    [Fact]
    public void HasteRemovesEntryTurnRestrictionsWithoutChangingTappedState()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance dinosaur = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur());

        Assert.True(game.PlayCard(fixture.Active, dinosaur, BiomeType.Plains));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(dinosaur.IsSummoningSickOnTurn(game.GetTurnCount));

        Assert.True(dinosaur.AddKeyword(Keywords.Haste.Name, 1));

        Assert.False(dinosaur.IsTapped());
        Assert.False(dinosaur.IsSummoningSickOnTurn(game.GetTurnCount));
        Assert.True(dinosaur.CanAttackOnTurn(game.GetTurnCount));
        Assert.True(dinosaur.CanPayTapCostOnTurn(game.GetTurnCount));

        AgentObservation observation = game.GetAgentObservationFor(fixture.Active, AgentDecisionKind.TurnAction);
        AgentCardObservation observedCard = Assert.Single(observation.CardsInPlay, card => card.InstanceId == dinosaur.GetInstanceID());

        Assert.Equal(true, observedCard.CanAttackThisTurn);
        Assert.Equal(true, observedCard.CanPayTapCostThisTurn);
        Assert.DoesNotContain(observedCard.Statuses, status => status.Code == "summoning-sickness");
    }
    [Fact]
    public void ProwlerCanBlockOnItsEntryTurn()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        GameInstance game = fixture.Game;
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance prowler = GameEngineCliHarness.InHand(fixture.Opponent, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.Prowler }));

        Assert.True(game.DeclareAttackers(fixture.Active, new List<CardInstance> { attacker }));
        Assert.True(game.PlayCard(fixture.Opponent, prowler, BiomeType.Plains));
        Assert.False(prowler.IsTapped());
        Assert.False(prowler.CanAttackOnTurn(game.GetTurnCount));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.ProposeBlock(fixture.Opponent, attacker, prowler));
        Assert.True(game.CommitProposedBlocks(fixture.Opponent));
        Assert.True(prowler.IsTapped());
    }
    [Fact]
    public void NestingHatchlingEntersUntappedAndCannotAttackThatTurn()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Upkeep);
        GameInstance game = fixture.Game;
        GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, traits: new[] { Traits.Herbivore }, keywords: new[] { Keywords.Nesting });

        Assert.True(game.AdvancePhase());

        CardInstance hatchling = Assert.Single(game.Board.GetCardsControlledBy(fixture.Active), card => card.IsHatchling());
        Assert.False(hatchling.IsTapped());
        Assert.False(hatchling.CanAttackOnTurn(game.GetTurnCount));
        Assert.True(hatchling.CanAttackOnTurn(game.GetTurnCount + 1));
    }
    [Fact]
    public void EntryTurnBlocksTapCostsButAllowsRepair()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        PlayerState active = fixture.Active;
        CardInstance target = GameEngineCliHarness.InPlay(fixture, active, BiomeType.Plains, traits: new[] { Traits.Herbivore });
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Tap cost test dinosaur", TestCardIDs.FromInt((int)id), 0, 5, 3, 2, 2, -1, "tap-cost-test-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType> { Keywords.Runner, Keywords.Repair })
        {
            AbilityKeys = new[] { "dilophosaurus-effect", "corythosaurus-effect", "maiasaura-effect" }
        };
        CardInstance source = GameEngineCliHarness.InHand(active, new CardInstance(data, id));
        Assert.True(target.ApplyArmorDamage(1));
        int damagedDefense = target.GetCurrentDefense();
        Assert.True(active.AddBiomass(2));
        int biomass = active.GetCurrentBiomass();
        Assert.True(game.PlayCard(active, source, BiomeType.Plains));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.False(source.CanAttackOnTurn(game.GetTurnCount));
        Assert.False(game.UseRunner(active, source, BiomeType.Wetlands));
        Assert.False(game.UseDilophosaurus(active, source, target));
        Assert.False(game.UseCorythosaurus(active, source, target, BiomeType.Wetlands));
        Assert.False(game.UseMaiasaura(active, source, MaiasauraBenefit.Defense));
        Assert.False(source.IsTapped());
        Assert.False(source.HasUsedRunnerThisTurn());
        Assert.Equal(biomass, active.GetCurrentBiomass());
        Assert.False(game.IsResponseWindowOpen());

        Assert.True(source.TapCard());
        Assert.True(source.UntapCard());
        Assert.False(game.UseRunner(active, source, BiomeType.Wetlands));
        Assert.True(game.UseRepair(active, source, target));
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(damagedDefense + 1, target.GetCurrentDefense());
        Assert.False(source.IsTapped());

        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(source.AddKeyword(Keywords.Haste.Name, 1));
        Assert.True(game.UseRunner(active, source, BiomeType.Wetlands));
        Assert.True(source.IsTapped());
    }
    [Fact]
    public void NewlyEnteredTenontosaurusCannotPayForProposedBlock()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        GameInstance game = fixture.Game;
        PlayerState defender = fixture.Opponent;
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance blocker = GameEngineCliHarness.InPlay(fixture, defender, BiomeType.Plains, keywords: new[] { Keywords.Herd });
        CardInstance tenontosaurus = PutDinosaurInHand(defender, "tenontosaurus-effect");
        Assert.True(tenontosaurus.AddKeyword(Keywords.Prowler.Name, 1));
        Assert.True(defender.AddBiomass(1));
        Assert.True(game.DeclareAttackers(fixture.Active, new List<CardInstance> { attacker }));
        Assert.True(game.PlayCard(defender, tenontosaurus, BiomeType.Plains));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.ProposeBlock(defender, attacker, blocker, tenontosaurusSources: new[] { tenontosaurus }));
        Assert.False(game.CommitProposedBlocks(defender));
        Assert.Empty(game.CombatState.Blockers[attacker]);
        Assert.False(tenontosaurus.IsTapped());
        Assert.False(blocker.IsTapped());

        Assert.True(tenontosaurus.AddKeyword(Keywords.Haste.Name, 1));
        Assert.True(game.CommitProposedBlocks(defender));
        Assert.True(tenontosaurus.IsTapped());
        Assert.True(blocker.IsTapped());
    }
    [Theory]
    [InlineData("concavenator-effect", BiomeType.Wetlands, null, true, 4)]
    [InlineData("concavenator-effect", BiomeType.Plains, null, false, 3)]
    [InlineData("concavenator-effect", BiomeType.Plains, BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey, true, 4)]
    [InlineData("concavenator-effect", BiomeType.Wetlands, BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey, true, 4)]
    [InlineData("cryolophosaurus-effect", BiomeType.Tundra, null, true, 3)]
    [InlineData("cryolophosaurus-effect", BiomeType.Plains, null, false, 3)]
    public void ConditionalEntryHasteLastsThroughTheTurn(string abilityKey, BiomeType biome, string? phenomenonKey, bool expectedHaste, int expectedAttack)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        if (phenomenonKey != null)
        {
            AddPhenomenon(game, active, phenomenonKey);
        }
        CardInstance dinosaur = PutDinosaurInHand(active, abilityKey);
        Assert.True(active.AddBiomass(1));

        Assert.True(game.PlayCard(active, dinosaur, biome));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(expectedHaste, dinosaur.HasKeyword(Keywords.Haste.Name));
        Assert.False(dinosaur.IsTapped());
        Assert.Equal(expectedHaste, dinosaur.CanAttackOnTurn(game.GetTurnCount));
        Assert.Equal(expectedAttack, game.Board.GetEffectiveAttack(dinosaur));
        if (phenomenonKey == BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey && biome == BiomeType.Plains)
        {
            Assert.True(game.Board.DestroyCurrentPhenomenon());
            Assert.Equal(3, game.Board.GetEffectiveAttack(dinosaur));
            Assert.True(dinosaur.HasKeyword(Keywords.Haste.Name));
        }

        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(expectedHaste, dinosaur.HasKeyword(Keywords.Haste.Name));
        Assert.True(game.AdvancePhase());
        Assert.False(dinosaur.HasKeyword(Keywords.Haste.Name));
    }
    [Theory]
    [InlineData(false, BiomeType.Tundra, false, true)]
    [InlineData(true, BiomeType.Tundra, false, true)]
    [InlineData(false, BiomeType.Plains, true, true)]
    [InlineData(true, BiomeType.Plains, true, true)]
    [InlineData(false, BiomeType.Plains, false, false)]
    [InlineData(true, BiomeType.Plains, false, false)]
    public void CryolophosaurusCanEnterDuringResponsePriorityInTundraOrDuringIceAge(bool fromBiomass, BiomeType destination, bool iceAgeActive, bool canPlay)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        if (iceAgeActive)
        {
            AddPhenomenon(game, active, BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey);
        }
        CardInstance cryolophosaurus = PutDinosaurInHand(defender, "cryolophosaurus-effect");
        Deck zone = defender.Hand;
        Func<bool> play = () => game.PlayCard(defender, cryolophosaurus, destination);
        if (fromBiomass)
        {
            Assert.True(cryolophosaurus.AddKeyword(Keywords.DoubleBiomass.Name, 1));
            Assert.True(defender.AddCardToBiomass(cryolophosaurus));
            Assert.True(defender.ResetTurnState());
            zone = defender.Biomass;
            play = () => game.PlayBiomassCard(defender, cryolophosaurus, destination);
        }
        Assert.True(defender.AddBiomass(1));

        Assert.False(play());
        Assert.True(game.OpenResponseWindow(active));
        Assert.False(play());
        Assert.True(zone.Contains(cryolophosaurus));
        Assert.Equal(1, defender.GetCurrentBiomass());
        Assert.True(game.PassPriority(active));
        Assert.Same(defender, game.GetPriorityPlayer());

        Assert.Equal(canPlay, play());
        Assert.Equal(canPlay, game.Board.IsCardInPlay(cryolophosaurus));
        Assert.Equal(!canPlay, zone.Contains(cryolophosaurus));
        if (canPlay)
        {
            Assert.Equal(0, defender.GetCurrentBiomass());
            Assert.True(cryolophosaurus.HasKeyword(Keywords.Haste.Name));
            Assert.False(cryolophosaurus.IsTapped());
            Assert.Same(active, game.GetPriorityPlayer());
            Assert.True(game.PassPriority(active));
            Assert.True(game.IsResponseWindowOpen());
        }
        else
        {
            Assert.Equal(1, defender.GetCurrentBiomass());
        }
        Assert.Same(defender, game.GetPriorityPlayer());
        Assert.True(game.PassPriority(defender));
        Assert.False(game.IsResponseWindowOpen());
    }
    [Fact]
    public void ConcavenatorDestroyedOnEntryByHeatwaveReceivesNoHasteInTarpits()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        AddPhenomenon(game, active, BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey);
        CardInstance concavenator = PutDinosaurInHand(active, "concavenator-effect", maxHealth: 1);
        Assert.True(active.AddBiomass(1));

        Assert.True(game.PlayCard(active, concavenator, BiomeType.Plains));
        Assert.True(active.Tarpits.Contains(concavenator));
        Assert.False(concavenator.HasKeyword(Keywords.Haste.Name));
    }
    private static void AddPhenomenon(GameInstance game, PlayerState player, string abilityKey)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(abilityKey, TestCardIDs.FromInt((int)id), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { abilityKey }
        };
        Assert.True(game.Board.AddPhenomenonToBoard(player, new CardInstance(data, id)));
    }
    private static CardInstance PutDinosaurInHand(PlayerState player, string abilityKey, int maxHealth = 5)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData(abilityKey, TestCardIDs.FromInt((int)id), 1, maxHealth, 3, 2, 2, -1, abilityKey, (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType>())
        {
            AbilityKeys = new[] { abilityKey }
        };
        CardInstance dinosaur = new CardInstance(data, id);
        Assert.True(dinosaur.SendToHand());
        Assert.True(player.Hand.Push(dinosaur));
        return dinosaur;
    }
}
