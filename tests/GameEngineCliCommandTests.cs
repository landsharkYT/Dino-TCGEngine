using Xunit;

[Collection("Console output tests")]
public sealed class GameEngineCliCommandTests
{
    [Fact]
    public void ViewShowsTurnPlayerPhaseHealthBiomassAndOwnedZonesWithoutOpponentSecrets()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance ownDinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance opposingDinosaur = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Wetlands);
        CardInstance rowCard = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.DoubleBiomass }));
        Assert.True(fixture.Active.AddCardToBiomass(rowCard));
        Assert.True(fixture.Game.TapBiomassCard(fixture.Active, rowCard));
        CardInstance tarpit = GameEngineCliHarness.Effect(CardType.Instant);
        Assert.True(tarpit.SendToTarpits());
        Assert.True(fixture.Active.Tarpits.Push(tarpit));
        CardInstance opponentSecret = GameEngineCliHarness.InHand(fixture.Opponent, GameEngineCliHarness.Effect(CardType.Instant));
        CardInstance opponentDeckCard = fixture.Opponent.Deck.GetCards()[0];
        CardInstance ownHand = fixture.Active.Hand.GetCards()[0];

        string output = GameEngineCliHarness.RunMatch(fixture, "quit");

        Assert.Contains($"Turn {fixture.Game.GetTurnCount}", output);
        Assert.Contains($"| {fixture.Game.GetCurrentPhase}", output);
        Assert.Contains("Player status and zone counts:", output);
        foreach ((PlayerState player, int seat) in new[] { (fixture.First, 1), (fixture.Second, 2) })
        {
            string perspective = "Opponent";
            if (player == fixture.Active)
            {
                perspective = "You";
            }
            Assert.Contains(string.Join(Environment.NewLine, $"  {perspective} (Player {seat}):", $"    Health: {player.GetHealth()}", $"    Current Biomass: {player.GetCurrentBiomass()}", $"    Hand cards: {player.Hand.Size()}", $"    Deck cards: {player.Deck.Size()}", $"    Biomass row cards: {player.Biomass.Size()}", $"    Tarpits cards: {player.Tarpits.Size()}", $"    Exile cards: {player.Exile.Size()}"), output);
        }
        Assert.Contains($"ID {rowCard.GetInstanceID()} | production 2 | tapped | face-up", output);
        Assert.Contains($"ID {ownDinosaur.GetInstanceID()} | {ownDinosaur.GetCardName()} | Plains", output);
        Assert.Contains($"ID {opposingDinosaur.GetInstanceID()} | {opposingDinosaur.GetCardName()} | Wetlands", output);
        Assert.Contains($"HP {ownDinosaur.GetCurrentHealth()}/{ownDinosaur.GetMaxHealth()}", output);
        Assert.Contains($"ATK {ownDinosaur.GetCurrentAttack()} | DEF {ownDinosaur.GetCurrentDefense()}", output);
        Assert.Contains($"ID {ownHand.GetInstanceID()} | {ownHand.GetCardName()}", output);
        Assert.Contains($"ID {tarpit.GetInstanceID()} | {tarpit.GetCardName()}", output);
        Assert.DoesNotContain($"ID {opponentSecret.GetInstanceID()} | {opponentSecret.GetCardName()}", output);
        Assert.DoesNotContain($"ID {opponentDeckCard.GetInstanceID()} | {opponentDeckCard.GetCardName()}", output);
    }
    [Fact]
    public void EmptyViewLabelsBoardBiomassAndTarpits()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();

        string output = GameEngineCliHarness.RunMatch(fixture, "quit");

        Assert.Contains("Biomass row cards: 0", output);
        Assert.Contains("Your Biomass row:", output);
        Assert.Contains("Cards in play:\n  (none)", output);
        Assert.Contains("Your Tarpits:\n  (empty)", output);
    }
    [Fact]
    public void ViewShowsOnlyTheOpponentsFaceUpBiomassCards()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance hidden = GameEngineCliHarness.Effect(CardType.Instant);
        Assert.True(fixture.Opponent.Deck.Push(hidden));
        Assert.True(fixture.Opponent.AddCardToBiomassFromDeck(hidden));
        Assert.False(hidden.IsFaceUp());

        string hiddenOnlyOutput = GameEngineCliHarness.RunMatch(fixture, "quit");

        Assert.Contains("Biomass row cards: 1", hiddenOnlyOutput);
        Assert.Contains($"Opponent's face-up Biomass cards:{Environment.NewLine}  none", hiddenOnlyOutput);
        Assert.DoesNotContain($"ID {hidden.GetInstanceID()} |", hiddenOnlyOutput);
        Assert.DoesNotContain(hidden.GetCardName(), hiddenOnlyOutput);

        CardInstance visible = GameEngineCliHarness.InHand(fixture.Opponent, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.DoubleBiomass }));
        Assert.True(fixture.Opponent.AddCardToBiomass(visible));
        Assert.True(visible.IsFaceUp());
        string visibleLine = $"ID {visible.GetInstanceID()} | {visible.GetCardName()} | production 2";
        Assert.Contains($"{visibleLine} | untapped", GameEngineCliHarness.RunMatch(fixture, "quit"));
        Assert.True(fixture.Opponent.TapBiomassCard(visible));

        string mixedOutput = GameEngineCliHarness.RunMatch(fixture, "quit");

        Assert.Contains("Biomass row cards: 2", mixedOutput);
        Assert.Contains($"Opponent's face-up Biomass cards:{Environment.NewLine}  {visibleLine} | tapped", mixedOutput);
        Assert.DoesNotContain($"ID {hidden.GetInstanceID()} |", mixedOutput);
        Assert.DoesNotContain(hidden.GetCardName(), mixedOutput);
    }
    [Fact]
    public void ViewShowsCatalogRulesTextForVisibleCards()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance hand = GameEngineCliHarness.InHand(fixture.Active, CreateCard("Hand Instant", "instant", "Draw a card."));
        CardInstance host = CreateCard("Board Dinosaur", "dinosaur", "At upkeep, gain 1 Biomass.");
        Assert.True(fixture.Game.Board.AddCardToBoard(fixture.Active, host, BiomeType.Plains, fixture.Game.GetTurnCount));
        CardInstance adaptation = GameEngineCliHarness.InHand(fixture.Active, CreateCard("Armor", "adaptation", "This host gets +2 Defense."));
        Assert.True(fixture.Game.Board.AttachAdaptation(fixture.Active, host, adaptation));
        CardInstance phenomenon = CreateCard("Cold Snap", "phenomenon", "Apply this effect until the end of the turn.");
        Assert.True(fixture.Game.Board.AddPhenomenonToBoard(fixture.Opponent, phenomenon));
        CardInstance ownBiomass = GameEngineCliHarness.InHand(fixture.Active, CreateCard("Own Biomass", "dinosaur", "Generate 2 Biomass.", doubleBiomass: true));
        Assert.True(fixture.Active.AddCardToBiomass(ownBiomass));
        CardInstance opposingBiomass = GameEngineCliHarness.InHand(fixture.Opponent, CreateCard("Opposing Biomass", "dinosaur", "Migrate this Dinosaur.", doubleBiomass: true));
        Assert.True(fixture.Opponent.AddCardToBiomass(opposingBiomass));
        CardInstance hidden = CreateCard("Hidden Card", "instant", "Private rules text.");
        Assert.True(fixture.Opponent.Deck.Push(hidden) && fixture.Opponent.AddCardToBiomassFromDeck(hidden));
        CardInstance blank = GameEngineCliHarness.InHand(fixture.Active, CreateCard("Blank Instant", "instant", "  "));

        string output = GameEngineCliHarness.RunMatch(fixture, "quit");
        string newline = Environment.NewLine;

        Assert.Contains($"ID {hand.GetInstanceID()} | Hand Instant{newline}    Rules: Draw a card.", output);
        Assert.Contains($"ID {host.GetInstanceID()} | Board Dinosaur | Plains{newline}    Rules: At upkeep, gain 1 Biomass.", output);
        Assert.Contains($"ID {adaptation.GetInstanceID()} | Armor{newline}        Rules: This host gets +2 Defense.", output);
        Assert.Contains($"ID {phenomenon.GetInstanceID()} | Cold Snap{newline}    Rules: Apply this effect until the end of the turn.", output);
        Assert.Contains($"ID {ownBiomass.GetInstanceID()} | production 2 | untapped | face-up{newline}    Rules: Generate 2 Biomass.", output);
        Assert.Contains($"ID {opposingBiomass.GetInstanceID()} | Opposing Biomass | production 2 | untapped{newline}    Rules: Migrate this Dinosaur.", output);
        Assert.DoesNotContain("Private rules text.", output);
        Assert.DoesNotContain($"ID {blank.GetInstanceID()} | Blank Instant{newline}    Rules:", output);
        Assert.Empty(CreateCard("No Text", "instant", null).GetRulesText());

        static CardInstance CreateCard(string name, string type, string? rulesText, bool doubleBiomass = false)
        {
            long id = BeachedTestFixtures.NextInstanceId();
            Guid cardID = TestCardIDs.FromInt((int)id);
            DatabaseCardDefinition definition = new DatabaseCardDefinition
            {
                CardID = cardID,
                Name = name,
                CardType = type,
                RulesText = rulesText,
                MaxHealth = 5,
                Attack = 3,
                Defense = 2,
                Size = 2,
                SpeciesName = "CLI Species",
                TribeName = "Tyrannosaurs"
            };
            if (doubleBiomass)
            {
                definition.Features.Add(new DatabaseFeatureDefinition { Slug = "double-biomass" });
            }
            return CardFactory.Create(definition, id, cardID);
        }
    }
    [Fact]
    public void UppercaseCommandsWorkAndUnknownCommandKeepsGameRunning()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();

        string output = GameEngineCliHarness.RunMatch(fixture, "nonsense", "ADVANCE", "pass", "pass", "QUIT");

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

        string output = GameEngineCliHarness.RunMatch(fixture, "advance", "resolve", "quit");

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

        string output = GameEngineCliHarness.RunMatch(fixture, $"biomass {first.GetInstanceID()}", "pass", "pass", $"biomass {second.GetInstanceID()}", "biomass 999999999", "quit");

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

        string output = GameEngineCliHarness.RunMatch(fixture, $"biomass {rowCard.GetInstanceID()}", "pass", "pass", $"tap {rowCard.GetInstanceID()}", $"tap {rowCard.GetInstanceID()}", "tap 999999999", "quit");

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

        string output = GameEngineCliHarness.RunMatch(fixture, $"play {dinosaur.GetInstanceID()} Tundra", "quit");

        Assert.True(fixture.Game.Board.IsCardInPlay(dinosaur));
        Assert.False(fixture.Active.Hand.Contains(dinosaur));
        Assert.Equal(BiomeType.Tundra, dinosaur.GetCurrentBiome());
        Assert.False(dinosaur.IsTapped());
        Assert.False(dinosaur.CanAttackOnTurn(fixture.Game.GetTurnCount));
        Assert.Contains($"ID {dinosaur.GetInstanceID()} | {dinosaur.GetCardName()} | Tundra", output);
    }
    [Fact]
    public void PlayCommandRejectsMissingNonDinosaurAndInvalidBiomeWithoutMovingCards()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance instant = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Effect(CardType.Instant));
        CardInstance dinosaur = fixture.Active.Hand.GetCards()[0];

        string output = GameEngineCliHarness.RunMatch(fixture, "play 999999999 Tundra", $"play {instant.GetInstanceID()} Tundra", $"play {dinosaur.GetInstanceID()} None", "quit");

        Assert.Contains("That instance ID is not in your hand.", output);
        Assert.Contains("This command currently plays dinosaurs only.", output);
        Assert.Contains("Biome must be Tundra, Wetlands, Plains, or Scorched_Earth.", output);
        Assert.True(fixture.Active.Hand.Contains(instant));
        Assert.True(fixture.Active.Hand.Contains(dinosaur));
        Assert.Empty(fixture.Game.Board.GetCardsInPlay());
    }
    [Fact]
    public void SwallowWholeRejectsPlayCommandTargetsAndAllowsChoosingNoneAfterEntry()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.SwallowWhole }));
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        int cost = source.GetCurrentBiomassCost();
        Assert.True(fixture.Active.AddBiomass(3));

        string output = GameEngineCliHarness.RunMatch(fixture, $"play {source.GetInstanceID()} Plains bad-id", $"play {source.GetInstanceID()} Plains 999999999", $"play {source.GetInstanceID()} Plains", "choose none", "quit");

        Assert.Contains("Swallow Whole and Intimidate targets are chosen after play. Omit targetID.", output);
        Assert.Contains("Choose a target for Swallow Whole, or choose none.", output);
        Assert.DoesNotContain("Card play was rejected.", output);
        Assert.False(fixture.Active.Hand.Contains(source));
        Assert.True(source.IsInPlay());
        Assert.True(target.IsInPlay());
        Assert.Equal(3 - cost, fixture.Active.GetCurrentBiomass());
    }
    [Fact]
    public void SwallowWholeCanSelectOpposingDinosaurAfterEntry()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance victim = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.SwallowWhole }));

        GameEngineCliHarness.RunMatch(fixture, $"play {source.GetInstanceID()} Plains", $"choose {victim.GetInstanceID()}", "pass", "pass", "quit");

        Assert.True(fixture.Game.Board.IsCardInPlay(source));
        Assert.Equal(CardZones.Tarpits, victim.GetCurrentZoneName());
        Assert.Contains(victim, fixture.Opponent.Tarpits.GetCards());
    }
    [Fact]
    public void TargetedPlayCanSelectFriendlySymbiosisHost()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance host = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        Assert.True(host.ModifyCurrentSize(1));
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.Symbiosis }));

        GameEngineCliHarness.RunMatch(fixture, $"play {source.GetInstanceID()} Plains {host.GetInstanceID()}", "quit");

        Assert.True(fixture.Game.Board.IsCardInPlay(source));
        Assert.Same(host, fixture.Game.Board.GetSymbiosisHost(source));
    }
    [Fact]
    public void SwallowWholeTargetInPlayCommandIsRejectedWithoutSpendingOrMovingCard()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance friendly = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance source = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.SwallowWhole }));
        Assert.True(fixture.Active.AddBiomass(2));

        string output = GameEngineCliHarness.RunMatch(fixture, $"play {source.GetInstanceID()} Plains {friendly.GetInstanceID()}", "quit");

        Assert.Contains("Swallow Whole and Intimidate targets are chosen after play. Omit targetID.", output);
        Assert.True(fixture.Active.Hand.Contains(source));
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());
        Assert.True(fixture.Game.Board.IsCardInPlay(friendly));
    }
    [Fact]
    public void PhenomenonCommandPlaysOnlyPhenomenonFromHand()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance phenomenon = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Effect(CardType.Phenomenon));
        CardInstance nonPhenomenon = fixture.Active.Hand.GetCards()[0];

        string output = GameEngineCliHarness.RunMatch(fixture, "phenomenon 999999999", $"phenomenon {nonPhenomenon.GetInstanceID()}", $"phenomenon {phenomenon.GetInstanceID()}", "quit");

        Assert.Contains("That ID is not a Phenomenon in your hand.", output);
        Assert.Same(phenomenon, fixture.Game.Board.CurrentPhenomenon);
        Assert.Equal(CardZones.InPlay, phenomenon.GetCurrentZoneName());
        Assert.True(fixture.Game.IsResponseWindowOpen());
        Assert.False(fixture.Game.HasPendingEffects());
        Assert.Same(fixture.Opponent, fixture.Game.GetPriorityPlayer());
    }
    [Fact]
    public void AdaptCommandCanAttachEnemyOnlySwarmToOpposingDinosaur()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance host = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance adaptation = AdaptationAbilityTestFixtures.CreateAdaptation(BeachedTestFixtures.NextInstanceId(), "mazothairos-effect");
        GameEngineCliHarness.InHand(fixture.Active, adaptation);

        GameEngineCliHarness.RunMatch(fixture, $"adapt {adaptation.GetInstanceID()} {host.GetInstanceID()}", "pass", "pass", "quit");

        Assert.Same(adaptation, Assert.Single(host.GetAttachedCards()));
        Assert.Same(fixture.Active, fixture.Game.Board.GetController(adaptation));
    }
    [Fact]
    public void AdaptCommandRequiresFriendlyHostAndResolvesThroughPriority()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance ownHost = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance enemyHost = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance adaptation = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Effect(CardType.Adaptation));

        string output = GameEngineCliHarness.RunMatch(fixture, $"adapt {adaptation.GetInstanceID()} 999999999", $"adapt {adaptation.GetInstanceID()} {enemyHost.GetInstanceID()}", $"adapt {adaptation.GetInstanceID()} {ownHost.GetInstanceID()}", "pass", "pass", "quit");

        Assert.Contains("The host ID must be a dinosaur in play.", output);
        Assert.Contains("Adaptation play was rejected.", output);
        Assert.Contains("response priority:", output);
        Assert.Equal(CardZones.Attached, adaptation.GetCurrentZoneName());
        Assert.Same(adaptation, ownHost.FindAttachedCard(adaptation.GetInstanceID()));
        Assert.False(fixture.Game.HasPendingEffects());
    }
    [Fact]
    public void MigrationCommandChangesOnlyControlledDinosaursAndSpendsOneBiomass()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance own = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Tundra);
        CardInstance enemy = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Tundra);
        Assert.True(fixture.Active.AddBiomass(2));

        string output = GameEngineCliHarness.RunMatch(fixture, $"migrate {enemy.GetInstanceID()} Wetlands", $"migrate {own.GetInstanceID()} Scorched_Earth", $"migrate {own.GetInstanceID()} Wetlands", "quit");

        Assert.Contains("That ID is not one of your dinosaurs in play.", output);
        Assert.Contains("Migration was rejected.", output);
        Assert.Equal(BiomeType.Wetlands, own.GetCurrentBiome());
        Assert.Equal(BiomeType.Tundra, enemy.GetCurrentBiome());
        Assert.Equal(1, fixture.Active.GetCurrentBiomass());
    }
    [Fact]
    public void UseCommandsWithoutHasteOrProwlerRequireNormalMainPhaseTiming()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(startingTurn: 2);
        CardInstance repairer = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Tundra);
        Assert.True(repairer.AddKeyword(Keywords.Repair.Name, 1));
        CardInstance runner = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Tundra, keywords: new[] { Keywords.Runner });
        CardInstance scavenger = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Tundra, keywords: new[] { Keywords.Scavenge });
        CardInstance remains = GameEngineCliHarness.Dinosaur();
        Assert.True(remains.SendToTarpits() && fixture.Active.Tarpits.Push(remains));
        Assert.True(runner.ApplyArmorDamage(1));
        Assert.True(scavenger.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));
        string repair = $"use repair {repairer.GetInstanceID()} {runner.GetInstanceID()}";
        string move = $"use runner {runner.GetInstanceID()} Wetlands";
        string scavenge = $"use scavenge {scavenger.GetInstanceID()} {remains.GetInstanceID()}";

        string responseOutput = GameEngineCliHarness.RunMatch(fixture, repair, move, scavenge, "quit");

        Assert.Contains("Repair was rejected.", responseOutput);
        Assert.Contains("Runner migration was rejected.", responseOutput);
        Assert.Contains("Scavenge was rejected.", responseOutput);
        Assert.DoesNotContain("use scavenge <sourceID> <tarpitsCardID>", responseOutput);
        Assert.Same(fixture.Active, fixture.Game.GetPriorityPlayer());
        Assert.Equal(1, runner.GetCurrentDefense());
        Assert.Equal(BiomeType.Tundra, runner.GetCurrentBiome());
        Assert.Equal(3, scavenger.GetCurrentHealth());
        Assert.True(fixture.Active.Tarpits.Contains(remains));

        GameEngineCliHarness.RunMatch(fixture, "pass", "pass", repair, "quit");
        Assert.True(fixture.Game.HasPendingEffects());
        Assert.Same(fixture.Opponent, fixture.Game.GetPriorityPlayer());
        Assert.Equal(1, runner.GetCurrentDefense());

        GameEngineCliHarness.RunMatch(fixture, "pass", "pass", "pass", "pass", move, "pass", "pass", "pass", "pass", scavenge, "quit");

        Assert.Equal(2, runner.GetCurrentDefense());
        Assert.Equal(BiomeType.Wetlands, runner.GetCurrentBiome());
        Assert.True(runner.IsTapped());
        Assert.Equal(3, scavenger.GetCurrentHealth());
        Assert.True(fixture.Active.Exile.Contains(remains));
        Assert.Same(fixture.Opponent, fixture.Game.GetPriorityPlayer());

        GameEngineCliHarness.RunMatch(fixture, "pass", "pass", "pass", "pass", "quit");
        Assert.Equal(scavenger.GetMaxHealth(), scavenger.GetCurrentHealth());
        Assert.False(fixture.Game.IsResponseWindowOpen());
    }
    [Fact]
    public void ProwlerRunnerUsesResponsePriorityWithoutClosingTheWindow()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(startingTurn: 2);
        CardInstance runner = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Tundra, keywords: new[] { Keywords.Prowler, Keywords.Runner });
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Opponent));

        string output = GameEngineCliHarness.RunMatch(fixture, $"use runner {runner.GetInstanceID()} Wetlands", "quit");

        Assert.Contains("use runner <sourceID> <biome>", output);
        Assert.Equal(BiomeType.Tundra, runner.GetCurrentBiome());
        Assert.True(runner.IsTapped());
        Assert.True(fixture.Game.IsResponseWindowOpen());
        Assert.Same(fixture.Active, fixture.Game.GetPriorityPlayer());
        Assert.True(fixture.Game.HasPendingEffects());

        GameEngineCliHarness.RunMatch(fixture, "pass", "pass", "quit");

        Assert.Equal(BiomeType.Wetlands, runner.GetCurrentBiome());
        Assert.True(fixture.Game.IsResponseWindowOpen());
        Assert.Same(fixture.Active, fixture.Game.GetPriorityPlayer());
        Assert.False(fixture.Game.HasPendingEffects());
    }
    [Theory]
    [InlineData("play")]
    [InlineData("play-biomass")]
    public void PriorityPlayerCanTapBiomassToPayForTargetedProwler(string playCommand)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance fuel = fixture.Opponent.Deck.Peek();
        CardInstance foreignFuel = fixture.Active.Deck.Peek();
        Assert.True(fixture.Opponent.AddCardToBiomassFromDeck(fuel));
        Assert.True(fixture.Active.AddCardToBiomassFromDeck(foreignFuel));
        CardInstance ordinaryDinosaur = fixture.Opponent.Hand.GetCards()[0];
        CardInstance victim = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Priority Prowler", TestCardIDs.FromInt((int)id), 1, 5, 3, 2, 2, -1, "priority-prowler", (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType> { Keywords.Prowler, Keywords.DoubleBiomass, Keywords.SwallowWhole });
        CardInstance prowler = new CardInstance(data, id);
        if (playCommand == "play-biomass")
        {
            Assert.True(fixture.Opponent.Deck.Push(prowler));
            Assert.True(fixture.Opponent.AddCardToBiomassFromDeck(prowler));
            Assert.True(prowler.SetFaceUp());
        }
        else
        {
            GameEngineCliHarness.InHand(fixture.Opponent, prowler);
        }

        string output = GameEngineCliHarness.RunMatch(fixture, "respond", "pass", $"tap {foreignFuel.GetInstanceID()}", $"tap {fuel.GetInstanceID()}", $"play {ordinaryDinosaur.GetInstanceID()} Plains", $"{playCommand} {id} Plains", $"choose {victim.GetInstanceID()}", "quit");

        Assert.Contains("Type pass, tap <instanceID>, play <instanceID> <biome> [targetID], play-biomass <instanceID> <biome> [targetID]", output);
        Assert.Contains("That ID is not in your Biomass row.", output);
        Assert.Contains("Card play was rejected.", output);
        Assert.False(foreignFuel.IsTapped());
        Assert.True(fuel.IsTapped());
        Assert.True(fixture.Opponent.Hand.Contains(ordinaryDinosaur));
        Assert.True(fixture.Game.ControlsCard(fixture.Opponent, prowler));
        Assert.True(victim.IsInPlay());
        Assert.Equal(0, fixture.Opponent.GetCurrentBiomass());
        Assert.True(fixture.Game.IsResponseWindowOpen());
        Assert.Same(fixture.Active, fixture.Game.GetPriorityPlayer());

        Assert.True(fixture.Game.PassPriority(fixture.Active));
        Assert.True(fixture.Game.IsResponseWindowOpen());
        Assert.Same(fixture.Opponent, fixture.Game.GetPriorityPlayer());
        Assert.True(fixture.Game.PassPriority(fixture.Opponent));
        Assert.True(fixture.Active.Tarpits.Contains(victim));
        GameTestSetup.CloseEmptyResponseWindow(fixture.Game);
        Assert.False(fixture.Game.IsResponseWindowOpen());
    }
    [Fact]
    public void AttackNoneBlockDoneAndResolveCompleteEmptyCombat()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);

        string output = GameEngineCliHarness.RunMatch(fixture, "attack none", "pass", "pass", "block-done", "pass", "pass", "resolve", "quit");

        Assert.Contains("type block <attackerID> <blockerID> [grappler <targetID>] [tenontosaurus <sourceID> ...] [trilobite <blockerID>], block-clear, block-done, or quit.", output);
        Assert.Equal(GameInstance.CombatStep.None, fixture.Game.CombatState.Step);
        Assert.Equal(40, fixture.Opponent.GetHealth());
    }
    [Fact]
    public void AttackRejectsInvalidListWithoutPartiallyDeclaringOrTapping()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);

        string output = GameEngineCliHarness.RunMatch(fixture, $"attack {attacker.GetInstanceID()} 999999999", "quit");

        Assert.Contains("Every attacker ID must be one of your dinosaurs in play.", output);
        Assert.Empty(fixture.Game.CombatState.Attackers);
        Assert.False(attacker.IsTapped());
        Assert.Equal(GameInstance.CombatStep.DeclareAttackers, fixture.Game.CombatState.Step);
    }
    [Fact]
    public void DefenderCanPlayProwlerThenBlockAndResolveCombatDamage()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance blocker = GameEngineCliHarness.InHand(fixture.Opponent, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.Prowler, Keywords.Haste }));

        string output = GameEngineCliHarness.RunMatch(fixture, $"attack {attacker.GetInstanceID()}", $"play {blocker.GetInstanceID()} Plains", "pass", "pass", $"block {attacker.GetInstanceID()} {blocker.GetInstanceID()}", "block-done", "pass", "pass", "resolve", "quit");

        Assert.Contains("response priority:", output);
        Assert.Contains("block <attackerID> <blockerID>", output);
        Assert.True(fixture.Game.ControlsCard(fixture.Opponent, blocker));
        Assert.Contains(blocker, fixture.Game.CombatState.Blockers[attacker]);
        Assert.Equal(4, blocker.GetCurrentHealth());
        Assert.Equal(4, attacker.GetCurrentHealth());
    }
    [Fact]
    public void CombatChoicesReachAttackAndBlockAbilities()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Devastate, Keywords.Grappler, Keywords.Hunter });
        Assert.True(attacker.ModifyCurrentSize(2));
        CardInstance grappledDefender = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance blocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains, keywords: new[] { Keywords.Grappler });
        Assert.True(blocker.ModifyCurrentSize(2));
        CardInstance grappledAttacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance phenomenon = GameEngineCliHarness.Effect(CardType.Phenomenon);
        Assert.True(fixture.Game.Board.AddPhenomenonToBoard(fixture.Opponent, phenomenon));
        long attackerID = attacker.GetInstanceID();
        long phenomenonID = phenomenon.GetInstanceID();
        long blockerID = blocker.GetInstanceID();

        string rejectedAttack = GameEngineCliHarness.RunMatch(fixture, $"attack {attackerID} devastate {attackerID} {phenomenonID} hunter {attackerID}", "quit");

        Assert.Contains("Use your Dinosaur IDs first", rejectedAttack);
        Assert.False(attacker.IsTapped());
        Assert.True(fixture.Game.Board.IsCurrentPhenomenon(phenomenon));

        string output = GameEngineCliHarness.RunMatch(fixture, $"attack {attackerID} devastate {attackerID} {phenomenonID} grappler {attackerID} {grappledDefender.GetInstanceID()} hunter {attackerID} {blockerID}", "pass", "pass", "block-done", $"block {attackerID} {blockerID} grappler {grappledDefender.GetInstanceID()}", $"block {attackerID} {blockerID} grappler {grappledAttacker.GetInstanceID()}", "block-done", "quit");

        Assert.Contains($"Phenomenon | ID {phenomenonID}", output);
        Assert.Contains("Block choices were not committed.", output);
        Assert.Contains("Grappler requires an opposing Dinosaur", output);
        Assert.True(fixture.Opponent.Tarpits.Contains(phenomenon));
        Assert.False(grappledDefender.CanActOnTurn(fixture.Game.GetTurnCount));
        Assert.False(grappledAttacker.CanActOnTurn(fixture.Game.GetTurnCount));
        Assert.Same(blocker, fixture.Game.CombatState.HunterTargets[attacker]);
        Assert.Contains(blocker, fixture.Game.CombatState.Blockers[attacker]);
        Assert.Equal(GameInstance.CombatStep.Damage, fixture.Game.CombatState.Step);
    }
    [Fact]
    public void IllegalBlockDoesNotCloseBlockerDeclaration()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance wrongBlocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Tundra);

        string output = GameEngineCliHarness.RunMatch(fixture, $"attack {attacker.GetInstanceID()}", "pass", "pass", $"block {attacker.GetInstanceID()} {wrongBlocker.GetInstanceID()}", "quit");

        Assert.Contains("That block or optional ability choice was rejected.", output);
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

        string output = GameEngineCliHarness.RunMatch(fixture, "nonsense", "pass", "pass", "quit");

        Assert.Contains("response priority:", output);
        Assert.Contains("Unknown response command.", output);
        Assert.NotSame(firstPriority, fixture.Game.GetPriorityPlayer());
        Assert.Equal(1, effect.Count);
        Assert.False(fixture.Game.HasPendingEffects());
        Assert.True(fixture.Game.IsResponseWindowOpen());

        GameEngineCliHarness.RunMatch(fixture, "pass", "pass", "quit");

        Assert.False(fixture.Game.IsResponseWindowOpen());
        Assert.Equal(1, effect.Count);
    }
    [Fact]
    public void QuitWorksFromPriorityAndBlockerPrompts()
    {
        CliGame priority = GameEngineCliHarness.CreateGame();
        Assert.True(priority.Game.OpenResponseWindow(priority.Active));
        GameEngineCliHarness.RunMatch(priority, "quit");
        Assert.True(priority.Game.IsResponseWindowOpen());

        CliGame blockers = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        Assert.True(blockers.Game.DeclareAttackers(blockers.Active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(blockers.Game);
        GameEngineCliHarness.RunMatch(blockers, "quit");
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, blockers.Game.CombatState.Step);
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
