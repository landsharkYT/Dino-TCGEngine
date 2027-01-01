using Xunit;

public sealed class CatastrophicImpactTests
{
    [Fact]
    public void MappingCreatesCatastrophicImpactAndRequiresOneTarget()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateInstant(213000);
        CardInstance target = CreateDinosaur(212000);

        Assert.True(factory.TryCreate(instant, controller, target, out InstantEffect? effect));
        Assert.IsType<CatastrophicImpactInstantEffect>(effect);

        Assert.False(factory.TryCreate(instant, controller, null, out InstantEffect? missingTargetEffect));
        Assert.Null(missingTargetEffect);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FriendlyAndOpposingDinosaursAreLegalTargets(bool targetOwnedByOpponent)
    {
        Scenario scenario = ReadyScenario(targetOwnedByOpponent: targetOwnedByOpponent);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, scenario.Target));

        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.HasPendingEffects());
    }
    [Fact]
    public void PendingPreviewShowsCatastrophicImpactTargetToBothPlayers()
    {
        Scenario scenario = ReadyScenario(targetOwnedByOpponent: true);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, scenario.Target));

        PendingEffectView view = Assert.Single(scenario.Game.GetPendingEffectViews());
        Assert.Equal(scenario.Target.GetInstanceID(), view.TargetInstanceId);
        Assert.Equal(scenario.Target.GetCardName(), view.TargetName);

        foreach (PlayerState player in new[] { scenario.Active, scenario.Opponent })
        {
            AgentObservation observation = scenario.Game.GetAgentObservationFor(player, AgentDecisionKind.ResponsePriority);
            AgentPendingEffectObservation effect = Assert.Single(observation.PendingEffects);

            Assert.Equal(scenario.Target.GetInstanceID(), effect.TargetInstanceId);
            Assert.Equal(scenario.Target.GetCardName(), effect.TargetName);
        }
    }
    [Fact]
    public void NonDinosaurTargetIsRejectedBeforePayment()
    {
        Scenario scenario = ReadyScenario();
        CardInstance target = CreatePhenomenon(216000);

        AssertRejectedBeforePayment(scenario, target);
    }
    [Fact]
    public void DeadDinosaurTargetIsRejectedBeforePayment()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        Assert.Equal(0, scenario.Target.GetCurrentHealth());

        AssertRejectedBeforePayment(scenario, scenario.Target);
    }
    [Fact]
    public void DinosaurOutsideBoardIsRejectedBeforePayment()
    {
        Scenario scenario = ReadyScenario();
        CardInstance target = CreateDinosaur(216001);

        AssertRejectedBeforePayment(scenario, target);
    }
    [Fact]
    public void OpposingCamoTargetIsRejectedBeforePayment()
    {
        Scenario scenario = ReadyScenario(targetOwnedByOpponent: true);
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        AssertRejectedBeforePayment(scenario, scenario.Target);
    }
    [Fact]
    public void TargetThatLeavesPlayBeforeResolutionDoesNotOpenDeckChoice()
    {
        Scenario scenario = ReadyScenario(targetOwnedByOpponent: true);
        CardInstance[] deckBefore = scenario.TargetController.Deck.GetCards().ToArray();

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, scenario.Target));
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));

        ResolveTopEffect(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        AssertDeckContainsExactly(scenario.TargetController, deckBefore);
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Opponent));
        Assert.False(scenario.Game.HasPendingEffects());
    }
    [Fact]
    public void FormerTargetControllerGetsChoiceAfterTargetMovesToTarpits()
    {
        Scenario scenario = ReadyScenario(targetOwnedByOpponent: true);

        PendingCardChoice choice = PlayUntilChoice(scenario);

        Assert.Same(scenario.TargetController, choice.Controller);
        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.TargetController.Tarpits.Contains(scenario.Target));
        Assert.Null(scenario.Game.Board.GetController(scenario.Target));
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.Same(choice, scenario.Game.GetPendingCardChoice(scenario.TargetController));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
    }
    [Fact]
    public void OnlyFormerTargetControllerCanSubmitTheChoice()
    {
        Scenario scenario = ReadyScenario(targetOwnedByOpponent: true);
        PendingCardChoice choice = PlayUntilChoice(scenario);
        CardInstance selected = choice.SelectableCards[0];

        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Active, selected));
        Assert.Same(choice, scenario.Game.GetPendingCardChoice(scenario.TargetController));
        Assert.True(scenario.TargetController.Deck.Contains(selected));
        Assert.False(scenario.TargetController.Biomass.Contains(selected));
    }
    [Fact]
    public void ChoosingNoneLeavesDeckCardsInDeckAndCompletesEffect()
    {
        Scenario scenario = ReadyScenario();
        CardInstance[] deckBefore = scenario.TargetController.Deck.GetCards().ToArray();
        PendingCardChoice choice = PlayUntilChoice(scenario);

        Assert.True(choice.AllowsNoSelection);
        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.TargetController, null));

        AssertDeckContainsExactly(scenario.TargetController, deckBefore);
        AssertCompleted(scenario);
    }
    [Fact]
    public void ChoosingOneCardThenDecliningAddsOnlyOneFaceDownBiomassCard()
    {
        Scenario scenario = ReadyScenario();
        PendingCardChoice firstChoice = PlayUntilChoice(scenario);
        CardInstance selected = firstChoice.SelectableCards[0];

        Assert.True(scenario.TargetController.CanPlaceBiomass());
        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.TargetController, selected));

        PendingCardChoice secondChoice = Assert.IsType<PendingCardChoice>(scenario.Game.GetPendingCardChoice(scenario.TargetController));
        Assert.DoesNotContain(selected, secondChoice.SelectableCards);
        Assert.Equal(CardZones.Biomass, selected.GetCurrentZoneName());
        Assert.True(scenario.TargetController.Biomass.Contains(selected));
        Assert.False(selected.IsFaceUp());
        Assert.True(scenario.TargetController.CanPlaceBiomass());

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.TargetController, null));

        AssertDeckContainsExactly(scenario.TargetController, scenario.DeckCards.Where(card => card != selected));
        AssertCompleted(scenario);
    }
    [Fact]
    public void ChoosingTwoCardsMovesOnlyThoseCardsAndOffersNoThirdChoice()
    {
        Scenario scenario = ReadyScenario(deckCardCount: 4);
        PendingCardChoice firstChoice = PlayUntilChoice(scenario);
        CardInstance firstSelected = firstChoice.SelectableCards[0];

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.TargetController, firstSelected));

        PendingCardChoice secondChoice = Assert.IsType<PendingCardChoice>(scenario.Game.GetPendingCardChoice(scenario.TargetController));
        Assert.DoesNotContain(firstSelected, secondChoice.SelectableCards);
        CardInstance secondSelected = secondChoice.SelectableCards[0];

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.TargetController, secondSelected));

        Assert.Equal(CardZones.Biomass, firstSelected.GetCurrentZoneName());
        Assert.Equal(CardZones.Biomass, secondSelected.GetCurrentZoneName());
        Assert.True(scenario.TargetController.Biomass.Contains(firstSelected));
        Assert.True(scenario.TargetController.Biomass.Contains(secondSelected));
        Assert.False(firstSelected.IsFaceUp());
        Assert.False(secondSelected.IsFaceUp());
        AssertDeckContainsExactly(scenario.TargetController, scenario.DeckCards.Where(card => card != firstSelected && card != secondSelected));
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.TargetController));
        AssertCompleted(scenario);
    }
    [Fact]
    public void EmptyDeckSkipsChoiceAndCompletesAfterTargetMoves()
    {
        Scenario scenario = ReadyScenario(deckCardCount: 0);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, scenario.Target));
        ResolveTopEffect(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Empty(scenario.TargetController.Deck.GetCards());
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.TargetController));
        Assert.False(scenario.Game.HasPendingEffects());
    }
    [Fact]
    public void HatchlingInDeckIsNotSelectableOrMovedToBiomass()
    {
        Scenario scenario = ReadyScenario(deckCardCount: 2);
        Assert.True(scenario.Target.AddTrait(Traits.Herbivore));
        CardInstance hatchling = Hatchling.Create(scenario.Target, 215000);
        Assert.True(scenario.TargetController.Deck.Push(hatchling));
        PendingCardChoice choice = PlayUntilChoice(scenario);

        Assert.DoesNotContain(hatchling, choice.SelectableCards);
        Assert.DoesNotContain(hatchling, choice.VisibleCards);
        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.TargetController, null));

        Assert.True(scenario.TargetController.Deck.Contains(hatchling));
        Assert.Equal(CardZones.Deck, hatchling.GetCurrentZoneName());
        Assert.False(scenario.TargetController.Biomass.Contains(hatchling));
        AssertCompleted(scenario);
    }
    [Fact]
    public void StaleDeckChoiceIsNotMovedAndChoiceRefreshes()
    {
        Scenario scenario = ReadyScenario(deckCardCount: 3);
        PendingCardChoice firstChoice = PlayUntilChoice(scenario);
        CardInstance staleChoice = firstChoice.SelectableCards[0];
        Assert.True(scenario.TargetController.Deck.Remove(staleChoice));
        Assert.True(staleChoice.SendToTarpits());
        Assert.True(scenario.TargetController.AddCardToTarpits(staleChoice));

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.TargetController, staleChoice));

        PendingCardChoice refreshedChoice = Assert.IsType<PendingCardChoice>(scenario.Game.GetPendingCardChoice(scenario.TargetController));
        Assert.DoesNotContain(staleChoice, refreshedChoice.SelectableCards);
        Assert.Equal(CardZones.Tarpits, staleChoice.GetCurrentZoneName());
        Assert.False(scenario.TargetController.Biomass.Contains(staleChoice));
        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }
    private static void AssertRejectedBeforePayment(Scenario scenario, CardInstance target)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        string targetZoneBefore = target.GetCurrentZoneName();
        bool targetWasInPlay = scenario.Game.Board.IsCardInPlay(target);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.False(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, target));

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(targetZoneBefore, target.GetCurrentZoneName());
        Assert.Equal(targetWasInPlay, scenario.Game.Board.IsCardInPlay(target));
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.HasPendingEffects());
    }
    private static PendingCardChoice PlayUntilChoice(Scenario scenario)
    {
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, scenario.Target));
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());

        ResolveTopEffect(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.TargetController.Tarpits.Contains(scenario.Target));
        return Assert.IsType<PendingCardChoice>(scenario.Game.GetPendingCardChoice(scenario.TargetController));
    }
    private static void ResolveTopEffect(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }
    private static void AssertCompleted(Scenario scenario)
    {
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Instant));
        Assert.False(scenario.Game.HasPendingEffects());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
    }
    private static void AssertDeckContainsExactly(PlayerState player, IEnumerable<CardInstance> expectedCards)
    {
        long[] expectedIds = expectedCards
            .Select(card => card.GetInstanceID())
            .OrderBy(id => id)
            .ToArray();
        long[] actualIds = player.Deck.GetCards()
            .Select(card => card.GetInstanceID())
            .OrderBy(id => id)
            .ToArray();

        Assert.Equal(expectedIds, actualIds);
    }
    private static Scenario ReadyScenario(bool targetOwnedByOpponent = false, int deckCardCount = 4)
    {
        PlayerState first = new PlayerState(CreateGameDeck(210000));
        PlayerState second = new PlayerState(CreateGameDeck(211000));
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        PlayerState targetController = targetOwnedByOpponent ? opponent : active;
        CardInstance[] deckCards = Enumerable.Range(0, deckCardCount)
            .Select(index => CreateDinosaur(214000 + index))
            .ToArray();
        targetController.Deck = DeckWithCards(deckCards);

        CardInstance target = CreateDinosaur(212000);
        Assert.True(game.Board.AddCardToBoard(targetController, target, BiomeType.Tundra, game.GetTurnCount));

        CardInstance instant = CreateInstant(213000);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(5));

        return new Scenario(game, active, opponent, targetController, target, instant, deckCards);
    }
    private static Deck DeckWithCards(IEnumerable<CardInstance> cards)
    {
        Deck deck = new Deck();
        foreach (CardInstance card in cards)
        {
            Assert.True(deck.Push(card));
        }
        return deck;
    }
    private static Deck CreateGameDeck(int firstInstanceId)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstInstanceId + index)));
        }
        return deck;
    }
    private static CardInstance CreateInstant(long instanceId)
    {
        EffectCardData data = new EffectCardData("Catastrophic Impact", TestCardIDs.FromInt((int)instanceId), 2, -1, CardType.Instant)
        {
            AbilityKeys = new List<string> { "catastrophic-impact-effect" }
        };
        return new CardInstance(data, instanceId);
    }
    private static CardInstance CreateDinosaur(long instanceId)
    {
        DinoCardData data = new DinoCardData("Catastrophic Impact Dinosaur", TestCardIDs.FromInt((int)instanceId), 0, 5, 2, 1, 2, -1, "catastrophic-impact-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType>());
        return new CardInstance(data, instanceId);
    }
    private static CardInstance CreatePhenomenon(long instanceId)
    {
        EffectCardData data = new EffectCardData("Catastrophic Impact Test Phenomenon", TestCardIDs.FromInt((int)instanceId), 0, -1, CardType.Phenomenon);
        return new CardInstance(data, instanceId);
    }

    private sealed record Scenario(GameInstance Game, PlayerState Active, PlayerState Opponent, PlayerState TargetController, CardInstance Target, CardInstance Instant, CardInstance[] DeckCards);
}
