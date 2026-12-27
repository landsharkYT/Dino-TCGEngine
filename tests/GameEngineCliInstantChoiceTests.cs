using Xunit;

[Collection("Console output tests")]
public sealed class GameEngineCliInstantChoiceTests
{
    [Fact]
    public void ChooseSelectableCardResumesScentAndOnlyItsControllerIsPrompted()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance selected = TopCard(fixture.Opponent, carnivore: true);
        CardInstance visibleOnly = TopCard(fixture.Opponent);
        CardInstance instant = ReadyInstant(fixture.Opponent, "scent-on-the-wind-effect", 1);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Opponent));
        Assert.True(fixture.Game.PlayMappedInstant(fixture.Opponent, instant));
        Assert.True(fixture.Game.PassPriority(fixture.Active));
        Assert.True(fixture.Game.PassPriority(fixture.Opponent));
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(fixture.Game.GetPendingCardChoice(fixture.Opponent));
        Assert.Null(fixture.Game.GetPendingCardChoice(fixture.Active));
        string otherObservation = new GameStatePrinter().RenderPlayerView(fixture.Game, fixture.Active, fixture.First, fixture.Second);
        Assert.Contains("Pending effects (top resolves next):", otherObservation);
        Assert.Contains($"Summary: {nameof(ScentOnTheWindInstantEffect)}", otherObservation);
        Assert.DoesNotContain(choice.Prompt, otherObservation);
        Assert.DoesNotContain($"ID {selected.GetInstanceID()} |", otherObservation);
        Assert.DoesNotContain($"ID {visibleOnly.GetInstanceID()} |", otherObservation);
        AgentObservation otherSnapshot = fixture.Game.GetAgentObservationFor(fixture.Active, AgentDecisionKind.ResponsePriority);
        AgentObservation chooserSnapshot = fixture.Game.GetAgentObservationFor(fixture.Opponent, AgentDecisionKind.PendingCardChoice);
        Assert.Null(otherSnapshot.PendingCardChoice);
        Assert.Equal(Assert.Single(otherSnapshot.PendingEffects), Assert.Single(chooserSnapshot.PendingEffects));
        AgentPendingChoiceObservation visibleChoice = Assert.IsType<AgentPendingChoiceObservation>(chooserSnapshot.PendingCardChoice);
        Assert.Equal(choice.Prompt, visibleChoice.Prompt);
        Assert.Contains(visibleChoice.Cards, card => card.InstanceId == selected.GetInstanceID() && card.IsSelectable);
        Assert.Contains(visibleChoice.Cards, card => card.InstanceId == visibleOnly.GetInstanceID() && !card.IsSelectable);

        string choicePrompt = GameEngineCliHarness.RunMatch(fixture, "quit");
        string chooserName = fixture.Opponent == fixture.First ? "Player 1" : "Player 2";
        string otherName = fixture.Active == fixture.First ? "Player 1" : "Player 2";
        Assert.Contains($"| {chooserName} |", choicePrompt);
        Assert.DoesNotContain($"| {otherName} |", choicePrompt);
        Assert.Contains(choice.Prompt, choicePrompt);

        string output = GameEngineCliHarness.RunMatch(fixture, $"choose {selected.GetInstanceID()}", "quit");

        Assert.Contains($"ID {selected.GetInstanceID()} |", output);
        Assert.Contains("selectable", output);
        Assert.True(fixture.Opponent.Hand.Contains(selected));
        Assert.True(fixture.Opponent.Tarpits.Contains(visibleOnly));
        Assert.Null(fixture.Game.GetPendingCardChoice(fixture.Opponent));
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
    }
    [Fact]
    public void ChooseNoneResolvesOptionalChoice()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance carnivore = TopCard(fixture.Active, carnivore: true);
        CardInstance instant = QueueScentChoice(fixture);

        GameEngineCliHarness.RunMatch(fixture, "choose none", "quit");

        Assert.Null(fixture.Game.GetPendingCardChoice(fixture.Active));
        Assert.True(fixture.Active.Tarpits.Contains(carnivore));
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
        Assert.False(fixture.Game.HasPendingEffects());
    }
    [Theory]
    [InlineData("choose none")]
    [InlineData("choose 999999999")]
    [InlineData("choose not-an-id")]
    [InlineData("choose")]
    [InlineData("choose 1 extra")]
    [InlineData("pass")]
    public void InvalidRequiredChoiceLeavesPrimalInstinctPending(string command)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance first = TopCard(fixture.Active);
        CardInstance second = TopCard(fixture.Active);
        CardInstance instant = ReadyInstant(fixture.Active, "primal-instinct-effect", 1);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));
        Assert.True(fixture.Game.PlayMappedInstant(fixture.Active, instant));
        Assert.True(fixture.Game.PassPriority(fixture.Opponent));
        Assert.True(fixture.Game.PassPriority(fixture.Active));
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(fixture.Game.GetPendingCardChoice(fixture.Active));
        int biomass = fixture.Active.GetCurrentBiomass();

        GameEngineCliHarness.RunMatch(fixture, command, "quit");

        Assert.Same(choice, fixture.Game.GetPendingCardChoice(fixture.Active));
        Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
        Assert.True(fixture.Active.Deck.Contains(first));
        Assert.True(fixture.Active.Deck.Contains(second));
        Assert.Equal(biomass, fixture.Active.GetCurrentBiomass());
    }
    [Fact]
    public void VisibleButNonselectableChoiceDoesNotMoveCards()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance selectable = TopCard(fixture.Active, carnivore: true);
        CardInstance visibleOnly = TopCard(fixture.Active);
        CardInstance instant = QueueScentChoice(fixture);
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(fixture.Game.GetPendingCardChoice(fixture.Active));

        string output = GameEngineCliHarness.RunMatch(fixture, $"choose {visibleOnly.GetInstanceID()}", "quit");

        Assert.Contains("not selectable", output);
        Assert.Same(choice, fixture.Game.GetPendingCardChoice(fixture.Active));
        Assert.True(fixture.Active.Deck.Contains(selectable));
        Assert.True(fixture.Active.Deck.Contains(visibleOnly));
        Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
    }
    [Fact]
    public void NoTargetInstantPaysOncePassesPriorityAndResolvesOnce()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance instant = ReadyInstant(fixture.Active, "overpopulation-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));
        int before = fixture.Active.GetCurrentBiomass();
        ScriptedCliInput input = new ScriptedCliInput(() => $"instant {instant.GetInstanceID()}", () =>
        {
            Assert.False(fixture.Active.Hand.Contains(instant));
            Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
            Assert.Equal(before - 2, fixture.Active.GetCurrentBiomass());
            Assert.Same(fixture.Opponent, fixture.Game.GetPriorityPlayer());
            return "pass";
        }, () =>
        {
            Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
            return "pass";
        }, () => "quit");

        GameEngineCliHarness.Capture(input, () => GameEngineCliHarness.RunMatchWithInput(fixture));

        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
        Assert.Single(fixture.Active.Tarpits.GetCards(), card => card == instant);
        Assert.Equal(before - 2, fixture.Active.GetCurrentBiomass());
        Assert.False(fixture.Game.HasPendingEffects());
    }
    [Fact]
    public void TargetOptionPlaysAndResolvesReinforce()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        Assert.True(target.ApplyArmorDamage(1));
        CardInstance instant = ReadyInstant(fixture.Active, "reinforce-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} target {target.GetInstanceID()}", "pass", "pass", "quit");

        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
        Assert.Equal(2, target.GetCurrentDefense());
        Assert.Equal(8, fixture.Active.GetCurrentBiomass());
    }
    [Theory]
    [InlineData("instant 999999999")]
    [InlineData("instant nope")]
    [InlineData("instant {id} target 999999999")]
    [InlineData("instant {id} target nope")]
    [InlineData("instant {id} target")]
    [InlineData("instant {id} bogus 1")]
    [InlineData("instant {id} selected 999999999")]
    public void InvalidInstantCommandPreservesCardBiomassAndPriority(string template)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance instant = ReadyInstant(fixture.Active, "reinforce-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));
        string command = template.Replace("{id}", instant.GetInstanceID().ToString());
        int before = fixture.Active.GetCurrentBiomass();

        GameEngineCliHarness.RunMatch(fixture, command, "quit");

        Assert.True(fixture.Active.Hand.Contains(instant));
        Assert.Equal(CardZones.Hand, instant.GetCurrentZoneName());
        Assert.Equal(before, fixture.Active.GetCurrentBiomass());
        Assert.False(fixture.Game.HasPendingEffects());
        Assert.True(fixture.Game.IsResponseWindowOpen());
        Assert.Same(fixture.Active, fixture.Game.GetPriorityPlayer());
    }
    [Fact]
    public void PriorityPlayerCannotPlayAnInstantFromTheOtherPlayersHand()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance instant = ReadyInstant(fixture.Active, "overpopulation-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Opponent));

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()}", "quit");

        Assert.True(fixture.Active.Hand.Contains(instant));
        Assert.Equal(10, fixture.Active.GetCurrentBiomass());
        Assert.False(fixture.Game.HasPendingEffects());
        Assert.Same(fixture.Opponent, fixture.Game.GetPriorityPlayer());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SelectedOptionCanUseOwnHandOrTarpitsCard(bool tarpits)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance selected = GameEngineCliHarness.Dinosaur();
        if (tarpits)
        {
            Assert.True(selected.SendToTarpits());
            Assert.True(fixture.Active.Tarpits.Push(selected));
        }
        else
        {
            GameEngineCliHarness.InHand(fixture.Active, selected);
        }
        CardInstance instant = ReadyInstant(fixture.Active, "emergency-composting-effect", 1);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} selected {selected.GetInstanceID()}", "pass", "pass", "quit");

        Assert.True(fixture.Active.Exile.Contains(selected));
        Assert.Equal("exile", selected.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
        Assert.Equal(11, fixture.Active.GetCurrentBiomass());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TargetAndSelectedOptionsWorkInEitherOrder(bool selectedFirst)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        Assert.True(target.ModifyCurrentHealth(-2, false));
        CardInstance selected = GameEngineCliHarness.Dinosaur();
        Assert.True(selected.SendToTarpits());
        Assert.True(fixture.Active.Tarpits.Push(selected));
        CardInstance instant = ReadyInstant(fixture.Active, "marrow-extraction-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));
        string options = selectedFirst
            ? $"selected {selected.GetInstanceID()} target {target.GetInstanceID()}"
            : $"target {target.GetInstanceID()} selected {selected.GetInstanceID()}";

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} {options}", "pass", "pass", "quit");

        Assert.Equal(target.GetMaxHealth(), target.GetCurrentHealth());
        Assert.True(fixture.Active.Exile.Contains(selected));
        Assert.Equal(8, fixture.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
    }
    [Fact]
    public void SelectedInPlayDinosaurCanResolveTerritorialDispute()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance first = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance second = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        CardInstance instant = ReadyInstant(fixture.Active, "territorial-dispute-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} target {first.GetInstanceID()} selected {second.GetInstanceID()}", "pass", "pass", "quit");

        Assert.Equal(4, first.GetCurrentHealth());
        Assert.Equal(4, second.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
    }
    [Fact]
    public void LegalSelectedIdWithIllegalMarrowSelectionDoesNotSpendBiomass()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance selected = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur());
        CardInstance instant = ReadyInstant(fixture.Active, "marrow-extraction-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} target {target.GetInstanceID()} selected {selected.GetInstanceID()}", "quit");

        Assert.True(fixture.Active.Hand.Contains(instant));
        Assert.True(fixture.Active.Hand.Contains(selected));
        Assert.Equal(CardZones.Hand, instant.GetCurrentZoneName());
        Assert.Equal(10, fixture.Active.GetCurrentBiomass());
        Assert.False(fixture.Game.HasPendingEffects());
        Assert.True(fixture.Game.IsResponseWindowOpen());
    }
    [Fact]
    public void LegalTargetAndSelectedIdsInDifferentBiomesRejectDispute()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance first = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance second = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Tundra);
        CardInstance instant = ReadyInstant(fixture.Active, "territorial-dispute-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} target {first.GetInstanceID()} selected {second.GetInstanceID()}", "quit");

        Assert.True(fixture.Active.Hand.Contains(instant));
        Assert.Equal(10, fixture.Active.GetCurrentBiomass());
        Assert.Equal(first.GetMaxHealth(), first.GetCurrentHealth());
        Assert.Equal(second.GetMaxHealth(), second.GetCurrentHealth());
        Assert.False(fixture.Game.HasPendingEffects());
    }
    [Theory]
    [InlineData("Wetlands")]
    [InlineData("Tundra")]
    [InlineData("Plains")]
    public void FlashFloodBiomeOptionAcceptsEachLegalDestination(string biome)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        BiomeType destination = Enum.Parse<BiomeType>(biome);
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, destination);
        CardInstance instant = ReadyInstant(fixture.Active, "flash-flood-effect", 1);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} biome {biome}", "pass", "pass", "quit");

        Assert.True(target.IsTapped());
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
        Assert.Equal(9, fixture.Active.GetCurrentBiomass());
    }
    [Theory]
    [InlineData("Unknown")]
    [InlineData("None")]
    [InlineData("99")]
    [InlineData("Scorched_Earth")]
    public void FlashFloodInvalidBiomePreservesPaymentAndStack(string biome)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance instant = ReadyInstant(fixture.Active, "flash-flood-effect", 1);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} biome {biome}", "quit");

        Assert.True(fixture.Active.Hand.Contains(instant));
        Assert.Equal(10, fixture.Active.GetCurrentBiomass());
        Assert.False(fixture.Game.HasPendingEffects());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EvasiveTargetAndBiomeOptionsWorkInEitherOrder(bool biomeFirst)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands);
        Assert.True(target.ApplyArmorDamage(1));
        CardInstance lower = ReadyInstant(fixture.Opponent, "reinforce-effect", 2);
        CardInstance evasive = ReadyInstant(fixture.Active, "evasive-maneuver-effect", 1);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Opponent));
        Assert.True(fixture.Game.PlayMappedInstant(fixture.Opponent, lower, target));
        string options = biomeFirst
            ? $"biome Tundra target {target.GetInstanceID()}"
            : $"target {target.GetInstanceID()} biome Tundra";

        GameEngineCliHarness.RunMatch(fixture, $"instant {evasive.GetInstanceID()} {options}", "pass", "pass", "pass", "pass", "quit");

        Assert.Equal(BiomeType.Tundra, target.GetCurrentBiome());
        Assert.Equal(CardZones.Tarpits, evasive.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, lower.GetCurrentZoneName());
    }
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void DesperateMigrationAcceptsZeroOneOrTwoChoices(int count)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance first = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands);
        CardInstance second = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance instant = ReadyInstant(fixture.Active, "desperate-migration-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));
        string options = count == 0 ? "moves none" :
            $"move {first.GetInstanceID()}:Tundra" +
            (count == 2 ? $" move {second.GetInstanceID()}:Scorched_Earth" : "");

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} {options}", "pass", "pass", "quit");

        Assert.Equal(count > 0 ? BiomeType.Tundra : BiomeType.Wetlands, first.GetCurrentBiome());
        Assert.Equal(count > 1 ? BiomeType.Scorched_Earth : BiomeType.Plains, second.GetCurrentBiome());
        Assert.Equal(8, fixture.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
    }
    [Theory]
    [InlineData("move bogus")]
    [InlineData("move 999999999:Tundra")]
    [InlineData("move {first}:None")]
    [InlineData("move {first}:Scorched_Earth")]
    [InlineData("move {enemy}:Tundra")]
    [InlineData("move {first}:Tundra move {first}:Plains")]
    [InlineData("move {first}:Tundra move {second}:Scorched_Earth move {third}:Tundra")]
    [InlineData("moves none move {first}:Tundra")]
    [InlineData("move {first}:Tundra moves none")]
    public void InvalidMigrationChoicesKeepInstantInHandAndPreserveBiomass(string template)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance first = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands);
        CardInstance second = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance third = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Wetlands);
        CardInstance enemy = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Wetlands);
        CardInstance instant = ReadyInstant(fixture.Active, "desperate-migration-effect", 2);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));
        string options = template.Replace("{first}", first.GetInstanceID().ToString())
            .Replace("{second}", second.GetInstanceID().ToString())
            .Replace("{third}", third.GetInstanceID().ToString())
            .Replace("{enemy}", enemy.GetInstanceID().ToString());

        GameEngineCliHarness.RunMatch(fixture, $"instant {instant.GetInstanceID()} {options}", "quit");

        Assert.True(fixture.Active.Hand.Contains(instant));
        Assert.Equal(CardZones.Hand, instant.GetCurrentZoneName());
        Assert.Equal(10, fixture.Active.GetCurrentBiomass());
        Assert.False(fixture.Game.HasPendingEffects());
        Assert.Same(fixture.Active, fixture.Game.GetPriorityPlayer());
        Assert.Equal(BiomeType.Wetlands, first.GetCurrentBiome());
        Assert.Equal(BiomeType.Plains, second.GetCurrentBiome());
    }
    private static CardInstance ReadyInstant(PlayerState controller, string key, int cost)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        CardInstance instant = new CardInstance(new EffectCardData(key, TestCardIDs.FromInt((int)id), cost, -1, CardType.Instant)
        {
            AbilityKeys = new[] { key }
        }, id);
        GameEngineCliHarness.InHand(controller, instant);
        Assert.True(controller.AddBiomass(10));
        return instant;
    }
    private static CardInstance TopCard(PlayerState player, bool carnivore = false)
    {
        CardInstance card = GameEngineCliHarness.Dinosaur(carnivore ? new[] { Traits.Carnivore } : null);
        Assert.True(player.Deck.Push(card));
        return card;
    }
    private static CardInstance QueueScentChoice(CliGame fixture)
    {
        CardInstance instant = ReadyInstant(fixture.Active, "scent-on-the-wind-effect", 1);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Active));
        Assert.True(fixture.Game.PlayMappedInstant(fixture.Active, instant));
        Assert.True(fixture.Game.PassPriority(fixture.Opponent));
        Assert.True(fixture.Game.PassPriority(fixture.Active));
        Assert.NotNull(fixture.Game.GetPendingCardChoice(fixture.Active));
        return instant;
    }
}
