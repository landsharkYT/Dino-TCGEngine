using Xunit;

[Collection("Console output tests")]
public sealed class GameEngineCliCommandTests
{
    [Fact]
    public void ViewShowsTurnPlayerPhaseHealthBiomassAndOwnedZonesWithoutOpponentSecrets()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance ownDinosaur = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        CardInstance opposingDinosaur = GameEngineCliHarness.InPlay(
            fixture, fixture.Opponent, BiomeType.Wetlands);
        CardInstance rowCard = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Dinosaur(
                keywords: new[] { Keywords.DoubleBiomass }));
        Assert.True(fixture.Active.AddCardToBiomass(rowCard));
        Assert.True(fixture.Game.TapBiomassCard(fixture.Active, rowCard));
        CardInstance tarpit = GameEngineCliHarness.Effect(CardType.Instant);
        Assert.True(tarpit.SendToTarpits());
        Assert.True(fixture.Active.Tarpits.Push(tarpit));
        CardInstance opponentSecret = GameEngineCliHarness.InHand(
            fixture.Opponent, GameEngineCliHarness.Effect(CardType.Instant));
        CardInstance ownHand = fixture.Active.Hand.GetCards()[0];

        string output = GameEngineCliHarness.RunMatch(fixture, "quit");

        Assert.Contains($"Turn {fixture.Game.GetTurnCount}", output);
        Assert.Contains($"| {fixture.Game.GetCurrentPhase}", output);
        Assert.Contains($"Your health: {fixture.Active.GetHealth()}", output);
        Assert.Contains($"Your Biomass: {fixture.Active.GetCurrentBiomass()}", output);
        Assert.Contains($"ID {rowCard.GetInstanceID()} | production 2 | tapped | face-up", output);
        Assert.Contains($"ID {ownDinosaur.GetInstanceID()} | {ownDinosaur.GetCardName()} | Plains", output);
        Assert.Contains($"ID {opposingDinosaur.GetInstanceID()} | {opposingDinosaur.GetCardName()} | Wetlands", output);
        Assert.Contains($"HP {ownDinosaur.GetCurrentHealth()}/{ownDinosaur.GetMaxHealth()}", output);
        Assert.Contains($"ATK {ownDinosaur.GetCurrentAttack()} | DEF {ownDinosaur.GetCurrentDefense()}", output);
        Assert.Contains($"ID {ownHand.GetInstanceID()} | {ownHand.GetCardName()}", output);
        Assert.Contains($"ID {tarpit.GetInstanceID()} | {tarpit.GetCardName()}", output);
        Assert.DoesNotContain($"ID {opponentSecret.GetInstanceID()} | {opponentSecret.GetCardName()}", output);
    }

    [Fact]
    public void EmptyViewLabelsBoardBiomassAndTarpits()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();

        string output = GameEngineCliHarness.RunMatch(fixture, "quit");

        Assert.Contains("Your Biomass cards: 0", output);
        Assert.Contains("Your Biomass row:", output);
        Assert.Contains("Cards in play:\n  (none)", output);
        Assert.Contains("Your Tarpits:\n  (empty)", output);
    }

    [Fact]
    public void UppercaseCommandsWorkAndUnknownCommandKeepsGameRunning()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();

        string output = GameEngineCliHarness.RunMatch(
            fixture, "nonsense", "ADVANCE", "QUIT");

        Assert.Contains("Unknown command.", output);
        Assert.Equal(GameInstance.GamePhases.Combat, fixture.Game.GetCurrentPhase);
    }

    [Fact]
    public void EndOfInputAndQuitExitWithoutMutatingPhase()
    {
        foreach (bool explicitQuit in new[] { false, true })
        {
            CliGame fixture = GameEngineCliHarness.CreateGame();
            GameEngineCliHarness.RunMatch(fixture, explicitQuit ? "quit" : string.Empty);
            Assert.Equal(GameInstance.GameStatus.active, fixture.Game.GetCurrentGameStatus);
            Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
        }
    }

    [Fact]
    public void IllegalAdvanceAndPrematureResolveReportRejectionWithoutChangingCombat()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);

        string output = GameEngineCliHarness.RunMatch(
            fixture, "advance", "resolve", "quit");

        Assert.Contains("Phase advance was rejected", output);
        Assert.Contains("Combat is not ready to resolve.", output);
        Assert.Equal(GameInstance.GamePhases.Combat, fixture.Game.GetCurrentPhase);
        Assert.Equal(GameInstance.CombatStep.DeclareAttackers, fixture.Game.CombatState.Step);
    }

    [Theory]
    [InlineData("biomass nope", "Usage: biomass <instanceID>")]
    [InlineData("tap nope", "Usage: tap <instanceID>")]
    [InlineData("play nope Tundra", "Usage: play <instanceID> <biome> [targetID]")]
    [InlineData("migrate nope Plains", "Usage: migrate <instanceID> <biome>")]
    public void NonnumericCardIdsAreRejected(string command, string message)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();

        string output = GameEngineCliHarness.RunMatch(fixture, command, "quit");

        Assert.Contains(message, output);
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
    }

    [Theory]
    [InlineData("play 1 Unknown")]
    [InlineData("play 1 None")]
    [InlineData("migrate 1 Unknown")]
    [InlineData("unearthed 1 -1")]
    public void InvalidBiomeNamesAreRejected(string command)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();

        string output = GameEngineCliHarness.RunMatch(fixture, command, "quit");

        Assert.Contains("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.", output);
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
    }

    [Fact]
    public void BiomassCommandMovesOnlyHandCardAndHonorsOncePerTurnRule()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance first = fixture.Active.Hand.GetCards()[0];
        CardInstance second = fixture.Active.Hand.GetCards()[1];

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"biomass {first.GetInstanceID()}",
            $"biomass {second.GetInstanceID()}",
            "biomass 999999999", "quit");

        Assert.Contains("Biomass placement was rejected.", output);
        Assert.Contains("That instance ID is not in your hand.", output);
        Assert.True(fixture.Active.Biomass.Contains(first));
        Assert.False(fixture.Active.Hand.Contains(first));
        Assert.Equal(CardZones.Biomass, first.GetCurrentZoneName());
        Assert.True(fixture.Active.Hand.Contains(second));
        Assert.Equal(0, fixture.Active.GetCurrentBiomass());
    }

    [Fact]
    public void TapCommandProducesBiomassOnlyOnceAndRejectsForeignRowId()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance rowCard = fixture.Active.Hand.GetCards()[0];

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"biomass {rowCard.GetInstanceID()}",
            $"tap {rowCard.GetInstanceID()}",
            $"tap {rowCard.GetInstanceID()}",
            "tap 999999999", "quit");

        Assert.True(rowCard.IsTapped());
        Assert.Equal(1, fixture.Active.GetCurrentBiomass());
        Assert.Contains("Tapping that Biomass card was rejected.", output);
        Assert.Contains("That ID is not in your Biomass row.", output);
    }

    [Fact]
    public void PlayCommandMovesDinosaurFromHandToBoardAndNextViewShowsIt()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance dinosaur = fixture.Active.Hand.GetCards()[0];

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"play {dinosaur.GetInstanceID()} Tundra", "quit");

        Assert.True(fixture.Game.Board.IsCardInPlay(dinosaur));
        Assert.False(fixture.Active.Hand.Contains(dinosaur));
        Assert.Equal(BiomeType.Tundra, dinosaur.GetCurrentBiome());
        Assert.True(dinosaur.IsTapped());
        Assert.Contains($"ID {dinosaur.GetInstanceID()} | {dinosaur.GetCardName()} | Tundra", output);
    }

    [Fact]
    public void PlayCommandRejectsMissingNonDinosaurAndInvalidBiomeWithoutMovingCards()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance instant = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Effect(CardType.Instant));
        CardInstance dinosaur = fixture.Active.Hand.GetCards()[0];

        string output = GameEngineCliHarness.RunMatch(fixture,
            "play 999999999 Tundra",
            $"play {instant.GetInstanceID()} Tundra",
            $"play {dinosaur.GetInstanceID()} None",
            "quit");

        Assert.Contains("That instance ID is not in your hand.", output);
        Assert.Contains("This command currently plays dinosaurs only.", output);
        Assert.Contains("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.", output);
        Assert.True(fixture.Active.Hand.Contains(instant));
        Assert.True(fixture.Active.Hand.Contains(dinosaur));
        Assert.Empty(fixture.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void MalformedOrMissingTargetRejectsPlayBeforePayment()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance source = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Dinosaur(
                keywords: new[] { Keywords.SwallowWhole }));
        Assert.True(fixture.Active.AddBiomass(3));

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"play {source.GetInstanceID()} Plains bad-id",
            $"play {source.GetInstanceID()} Plains 999999999",
            $"play {source.GetInstanceID()} Plains",
            "quit");

        Assert.Contains("The target ID must be a valid instance ID.", output);
        Assert.Contains("That target ID is not a card in play.", output);
        Assert.Contains("Dinosaur play was rejected.", output);
        Assert.True(fixture.Active.Hand.Contains(source));
        Assert.Equal(CardZones.Hand, source.GetCurrentZoneName());
        Assert.Equal(3, fixture.Active.GetCurrentBiomass());
    }

    [Fact]
    public void TargetedPlayCanSelectOpposingDinosaur()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance victim = GameEngineCliHarness.InPlay(
            fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance source = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Dinosaur(
                keywords: new[] { Keywords.SwallowWhole }));

        GameEngineCliHarness.RunMatch(fixture,
            $"play {source.GetInstanceID()} Plains {victim.GetInstanceID()}", "quit");

        Assert.True(fixture.Game.Board.IsCardInPlay(source));
        Assert.Equal(CardZones.Tarpits, victim.GetCurrentZoneName());
        Assert.Contains(victim, fixture.Opponent.Tarpits.GetCards());
    }

    [Fact]
    public void TargetedPlayCanSelectFriendlySymbiosisHost()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance host = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        Assert.True(host.ModifyCurrentSize(1));
        CardInstance source = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Dinosaur(
                keywords: new[] { Keywords.Symbiosis }));

        GameEngineCliHarness.RunMatch(fixture,
            $"play {source.GetInstanceID()} Plains {host.GetInstanceID()}", "quit");

        Assert.True(fixture.Game.Board.IsCardInPlay(source));
        Assert.Same(host, fixture.Game.Board.GetSymbiosisHost(source));
    }

    [Fact]
    public void IllegalInPlayTargetRejectsPlayWithoutSpendingOrMovingCard()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance friendly = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        CardInstance source = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Dinosaur(
                keywords: new[] { Keywords.SwallowWhole }));
        Assert.True(fixture.Active.AddBiomass(2));

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"play {source.GetInstanceID()} Plains {friendly.GetInstanceID()}", "quit");

        Assert.Contains("Dinosaur play was rejected.", output);
        Assert.True(fixture.Active.Hand.Contains(source));
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());
        Assert.True(fixture.Game.Board.IsCardInPlay(friendly));
    }

    [Fact]
    public void PhenomenonCommandPlaysOnlyPhenomenonFromHand()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance phenomenon = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Effect(CardType.Phenomenon));
        CardInstance nonPhenomenon = fixture.Active.Hand.GetCards()[0];

        string output = GameEngineCliHarness.RunMatch(fixture,
            "phenomenon 999999999",
            $"phenomenon {nonPhenomenon.GetInstanceID()}",
            $"phenomenon {phenomenon.GetInstanceID()}", "quit");

        Assert.Contains("That ID is not a Phenomenon in your hand.", output);
        Assert.Same(phenomenon, fixture.Game.Board.CurrentPhenomenon);
        Assert.Equal(CardZones.InPlay, phenomenon.GetCurrentZoneName());
    }

    [Fact]
    public void AdaptCommandRequiresFriendlyHostAndResolvesThroughPriority()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance ownHost = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        CardInstance enemyHost = GameEngineCliHarness.InPlay(
            fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance adaptation = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Effect(CardType.Adaptation));

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"adapt {adaptation.GetInstanceID()} 999999999",
            $"adapt {adaptation.GetInstanceID()} {enemyHost.GetInstanceID()}",
            $"adapt {adaptation.GetInstanceID()} {ownHost.GetInstanceID()}",
            "pass", "pass", "quit");

        Assert.Contains("The host ID must be one of your dinosaurs in play.", output);
        Assert.Contains("response priority:", output);
        Assert.Equal(CardZones.Attached, adaptation.GetCurrentZoneName());
        Assert.Same(adaptation, ownHost.FindAttachedCard(adaptation.GetInstanceID()));
        Assert.False(fixture.Game.HasPendingEffects());
    }

    [Fact]
    public void MigrationCommandChangesOnlyControlledDinosaursAndSpendsOneBiomass()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance own = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Tundra);
        CardInstance enemy = GameEngineCliHarness.InPlay(
            fixture, fixture.Opponent, BiomeType.Tundra);
        Assert.True(fixture.Active.AddBiomass(2));

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"migrate {enemy.GetInstanceID()} Wetlands",
            $"migrate {own.GetInstanceID()} Scorched_Earth",
            $"migrate {own.GetInstanceID()} Wetlands", "quit");

        Assert.Contains("That ID is not one of your dinosaurs in play.", output);
        Assert.Contains("Migration was rejected.", output);
        Assert.Equal(BiomeType.Wetlands, own.GetCurrentBiome());
        Assert.Equal(BiomeType.Tundra, enemy.GetCurrentBiome());
        Assert.Equal(1, fixture.Active.GetCurrentBiomass());
    }

    [Fact]
    public void AttackNoneBlockDoneAndResolveCompleteEmptyCombat()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);

        string output = GameEngineCliHarness.RunMatch(
            fixture, "attack none", "block-done", "resolve", "quit");

        Assert.Contains("type block <attackerID> <blockerID>, block-done, or quit.", output);
        Assert.Equal(GameInstance.CombatStep.None, fixture.Game.CombatState.Step);
        Assert.Equal(40, fixture.Opponent.GetHealth());
    }

    [Fact]
    public void AttackRejectsInvalidListWithoutPartiallyDeclaringOrTapping()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"attack {attacker.GetInstanceID()} 999999999", "quit");

        Assert.Contains("Every attacker ID must be one of your dinosaurs in play.", output);
        Assert.Empty(fixture.Game.CombatState.Attackers);
        Assert.False(attacker.IsTapped());
        Assert.Equal(GameInstance.CombatStep.DeclareAttackers, fixture.Game.CombatState.Step);
    }

    [Fact]
    public void AttackAndBlockRouteChosenPairThenResolveCombatDamage()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        CardInstance blocker = GameEngineCliHarness.InPlay(
            fixture, fixture.Opponent, BiomeType.Plains);

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"attack {attacker.GetInstanceID()}",
            $"block {attacker.GetInstanceID()} {blocker.GetInstanceID()}",
            "block-done", "resolve", "quit");

        Assert.Contains($"block <attackerID> <blockerID>", output);
        Assert.Contains(blocker, fixture.Game.CombatState.Blockers[attacker]);
        Assert.Equal(4, blocker.GetCurrentHealth());
        Assert.Equal(4, attacker.GetCurrentHealth());
    }

    [Fact]
    public void IllegalBlockDoesNotCloseBlockerDeclaration()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        CardInstance wrongBlocker = GameEngineCliHarness.InPlay(
            fixture, fixture.Opponent, BiomeType.Tundra);

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"attack {attacker.GetInstanceID()}",
            $"block {attacker.GetInstanceID()} {wrongBlocker.GetInstanceID()}",
            "quit");

        Assert.Contains("That block was rejected.", output);
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, fixture.Game.CombatState.Step);
        Assert.Empty(fixture.Game.CombatState.Blockers[attacker]);
    }

    [Fact]
    public void ResponsePromptShowsPriorityAndTwoPassesResolveOnlyOnce()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CountingEffect effect = new CountingEffect(fixture.Active);
        Assert.True(fixture.Game.AddPendingEffect(effect, fixture.Active));
        PlayerState firstPriority = fixture.Game.GetPriorityPlayer()!;

        string output = GameEngineCliHarness.RunMatch(fixture,
            "nonsense", "pass", "pass", "quit");

        Assert.Contains("response priority:", output);
        Assert.Contains("Unknown response command.", output);
        Assert.NotSame(firstPriority, fixture.Game.GetPriorityPlayer());
        Assert.Equal(1, effect.Count);
        Assert.False(fixture.Game.HasPendingEffects());
        Assert.False(fixture.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void QuitWorksFromPriorityAndBlockerPrompts()
    {
        CliGame priority = GameEngineCliHarness.CreateGame();
        Assert.True(priority.Game.OpenResponseWindow(priority.Active));
        GameEngineCliHarness.RunMatch(priority, "quit");
        Assert.True(priority.Game.IsResponseWindowOpen());

        CliGame blockers = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        Assert.True(blockers.Game.DeclareAttackers(
            blockers.Active, new List<CardInstance>()));
        GameEngineCliHarness.RunMatch(blockers, "quit");
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers,
            blockers.Game.CombatState.Step);
    }

    private sealed class CountingEffect : PendingEffect
    {
        public CountingEffect(PlayerState controller) : base(null, controller)
        {
        }

        public int Count { get; private set; }

        public override bool Resolve(GameInstance game)
        {
            Count++;
            return true;
        }
    }
}
