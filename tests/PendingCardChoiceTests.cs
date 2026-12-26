using Xunit;

public sealed class PendingCardChoiceTests
{
    [Fact]
    public void PendingChoiceCopiesVisibleAndSelectableInputs()
    {
        PlayerState controller = new PlayerState(new Deck());
        CardInstance visible = CreateDinosaur(125001);
        CardInstance selectable = CreateDinosaur(125002);
        List<CardInstance> visibleCards = new() { visible };
        List<CardInstance> selectableCards = new() { selectable };

        PendingCardChoice choice = new PendingCardChoice(
            "Choose a card.", controller, visibleCards, selectableCards, false);

        visibleCards.Clear();
        selectableCards.Add(CreateDinosaur(125003));

        Assert.Same(visible, Assert.Single(choice.VisibleCards));
        Assert.Same(selectable, Assert.Single(choice.SelectableCards));
    }

    [Fact]
    public void PendingChoiceRejectsInvalidPromptAndNullInputs()
    {
        PlayerState controller = new PlayerState(new Deck());
        List<CardInstance> cards = new() { CreateDinosaur(125010) };

        Assert.Throws<ArgumentException>(() => new PendingCardChoice(
            " ", controller, cards, cards, false));
        Assert.Throws<ArgumentException>(() => new PendingCardChoice(
            null!, controller, cards, cards, false));
        Assert.Throws<ArgumentNullException>(() => new PendingCardChoice(
            "Choose.", null!, cards, cards, false));
        Assert.Throws<ArgumentNullException>(() => new PendingCardChoice(
            "Choose.", controller, null!, cards, false));
        Assert.Throws<ArgumentNullException>(() => new PendingCardChoice(
            "Choose.", controller, cards, null!, false));
    }

    [Fact]
    public void OnlyChoiceControllerCanRetrieveOrSubmitChoice()
    {
        ChoiceScenario scenario = ChoicePendingScenario();
        PlayerState unrelated = new PlayerState(new Deck());
        CardInstance selectable = Assert.Single(scenario.Choice.SelectableCards);

        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Opponent));
        Assert.Null(scenario.Game.GetPendingCardChoice(unrelated));
        Assert.Null(scenario.Game.GetPendingCardChoice(null!));
        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Opponent, selectable));
        Assert.False(scenario.Game.SubmitPendingCardChoice(unrelated, selectable));
        Assert.False(scenario.Game.SubmitPendingCardChoice(null!, selectable));
        Assert.Same(scenario.Choice, scenario.Game.GetPendingCardChoice(scenario.Controller));
        Assert.Equal(0, scenario.Effect.CompletedResolutionCount);
    }

    [Fact]
    public void ValidChoiceIsAcceptedOnce()
    {
        ChoiceScenario scenario = ChoicePendingScenario();
        CardInstance selected = Assert.Single(scenario.Choice.SelectableCards);

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Controller, selected));

        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Controller, selected));
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Controller));
        Assert.Same(selected, scenario.Effect.SelectedCard);
        Assert.Equal(1, scenario.Effect.CompletedResolutionCount);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void InvalidChoiceIsRejectedWithoutClearingPendingChoice()
    {
        ChoiceScenario scenario = ChoicePendingScenario();
        CardInstance invalid = CreateDinosaur(125021);

        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Controller, invalid));

        Assert.Same(scenario.Choice, scenario.Game.GetPendingCardChoice(scenario.Controller));
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.Equal(CardZones.Deck, invalid.GetCurrentZoneName());
        Assert.Equal(0, scenario.Effect.CompletedResolutionCount);
    }

    [Fact]
    public void DecliningChoiceFollowsAllowsNoSelection()
    {
        ChoiceScenario allowed = ChoicePendingScenario(allowsNoSelection: true);
        Assert.True(allowed.Game.SubmitPendingCardChoice(allowed.Controller, null));
        Assert.Null(allowed.Effect.SelectedCard);
        Assert.Equal(1, allowed.Effect.CompletedResolutionCount);

        ChoiceScenario disallowed = ChoicePendingScenario(allowsNoSelection: false);
        Assert.False(disallowed.Game.SubmitPendingCardChoice(disallowed.Controller, null));
        Assert.Same(disallowed.Choice, disallowed.Game.GetPendingCardChoice(disallowed.Controller));
        Assert.Equal(0, disallowed.Effect.CompletedResolutionCount);
    }

    [Fact]
    public void PendingChoicePausesResolutionAndBlocksPhaseAdvancement()
    {
        ChoiceScenario scenario = ChoicePendingScenario();

        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.NotNull(scenario.Game.GetPendingCardChoice(scenario.Controller));
        Assert.False(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, scenario.Game.GetCurrentPhase);
    }

    [Fact]
    public void SubmittingChoiceResumesStackAndClosesWindowWhenEmpty()
    {
        ChoiceScenario scenario = ChoicePendingScenario(withLowerEffect: true);
        CardInstance selected = Assert.Single(scenario.Choice.SelectableCards);

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Controller, selected));

        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.Same(scenario.Controller, scenario.Game.GetPriorityPlayer());
        Assert.Equal(0, scenario.LowerEffect!.ResolutionCount);

        PlayerState other = scenario.Controller == scenario.First
            ? scenario.Second
            : scenario.First;
        Assert.True(scenario.Game.PassPriority(scenario.Controller));
        Assert.True(scenario.Game.PassPriority(other));

        Assert.Equal(1, scenario.LowerEffect.ResolutionCount);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.Null(scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void PendingChoiceBlocksPriorityInstantAndNewEffectsWithoutPayment()
    {
        ChoiceScenario scenario = ChoicePendingScenario();
        CardInstance instant = CreateInstant(125030);
        Assert.True(instant.SendToHand());
        Assert.True(scenario.Controller.Hand.Push(instant));
        Assert.True(scenario.Controller.AddBiomass(4));
        int biomassBefore = scenario.Controller.GetCurrentBiomass();
        PlayerState? priorityBefore = scenario.Game.GetPriorityPlayer();
        CountingEffect child = new CountingEffect(scenario.Controller);

        Assert.False(scenario.Game.PassPriority(priorityBefore!));
        Assert.False(scenario.Game.PlayInstant(
            scenario.Controller,
            instant,
            new NoOpInstantEffect(instant, scenario.Controller)));
        Assert.False(scenario.Game.AddPendingEffect(child, scenario.Controller));
        Assert.False(scenario.Game.AddTriggeredEffects(new[] { child }));

        Assert.True(scenario.Controller.Hand.Contains(instant));
        Assert.Equal(CardZones.Hand, instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Controller.GetCurrentBiomass());
        Assert.Same(priorityBefore, scenario.Game.GetPriorityPlayer());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.Equal(0, child.ResolutionCount);
    }

    [Fact]
    public async Task ConcurrentChoiceSubmissionsResolveAtMostOnce()
    {
        ChoiceScenario scenario = ChoicePendingScenario();
        CardInstance selected = Assert.Single(scenario.Choice.SelectableCards);

        bool[] accepted = await Task.WhenAll(
            Task.Run(() => scenario.Game.SubmitPendingCardChoice(scenario.Controller, selected)),
            Task.Run(() => scenario.Game.SubmitPendingCardChoice(scenario.Controller, selected)));

        Assert.True(accepted.Count(result => result) <= 1);
        Assert.Equal(1, scenario.Effect.CompletedResolutionCount);
        Assert.Same(selected, scenario.Effect.SelectedCard);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    private static ChoiceScenario ChoicePendingScenario(
        bool allowsNoSelection = true,
        bool withLowerEffect = false)
    {
        (GameInstance game, PlayerState first, PlayerState second, PlayerState active) = CreateStartedGame();
        CardInstance selectable = CreateDinosaur(125020);
        CardInstance visible = CreateDinosaur(125022);
        CountingEffect? lower = null;
        if (withLowerEffect)
        {
            lower = new CountingEffect(active);
            Assert.True(game.AddPendingEffect(lower, active));
        }

        ChoiceEffect effect = new ChoiceEffect(
            active,
            new[] { visible, selectable },
            new[] { selectable },
            allowsNoSelection);
        Assert.True(game.AddPendingEffect(effect, active));
        PlayerState opponent = active == first ? second : first;
        Assert.True(game.PassPriority(opponent));
        Assert.True(game.PassPriority(active));

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(
            game.GetPendingCardChoice(active));
        return new ChoiceScenario(game, first, second, active, opponent, effect, choice, lower);
    }

    private static (GameInstance Game, PlayerState First, PlayerState Second, PlayerState Active)
        CreateStartedGame()
    {
        PlayerState first = new PlayerState(CreateDeck(125100));
        PlayerState second = new PlayerState(CreateDeck(125200));
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        return (game, first, second, game.GetActivePlayer()!);
    }

    private static Deck CreateDeck(int firstId)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstId + index)));
        }
        return deck;
    }

    private static CardInstance CreateDinosaur(long instanceId)
    {
        DinoCardData data = new DinoCardData(
            "Pending Choice Dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            1,
            5,
            2,
            1,
            2,
            -1,
            "pending-choice-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());
        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateInstant(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Pending Choice Test Instant",
            TestCardIDs.FromInt((int)instanceId),
            2,
            -1,
            CardType.Instant);
        return new CardInstance(data, instanceId);
    }

    private sealed record ChoiceScenario(
        GameInstance Game,
        PlayerState First,
        PlayerState Second,
        PlayerState Controller,
        PlayerState Opponent,
        ChoiceEffect Effect,
        PendingCardChoice Choice,
        CountingEffect? LowerEffect);

    private sealed class ChoiceEffect : PendingEffect, ICardChoicePendingEffect
    {
        private readonly IReadOnlyList<CardInstance> _visibleCards;
        private readonly IReadOnlyList<CardInstance> _selectableCards;
        private readonly bool _allowsNoSelection;
        private bool _submitted;

        public PendingCardChoice? PendingChoice { get; private set; }
        public CardInstance? SelectedCard { get; private set; }
        public int CompletedResolutionCount { get; private set; }
        public ChoiceEffect(
            PlayerState controller,
            IEnumerable<CardInstance> visibleCards,
            IEnumerable<CardInstance> selectableCards,
            bool allowsNoSelection) : base(null, controller)
        {
            _visibleCards = visibleCards.ToList();
            _selectableCards = selectableCards.ToList();
            _allowsNoSelection = allowsNoSelection;
        }

        public override bool Resolve(GameInstance game)
        {
            if (PendingChoice == null && !_submitted)
            {
                PendingChoice = new PendingCardChoice(
                    "Choose a card.", Controller, _visibleCards, _selectableCards, _allowsNoSelection);
                return false;
            }
            if (!_submitted)
            {
                return false;
            }
            CompletedResolutionCount++;
            return true;
        }

        public bool SubmitCardChoice(CardInstance? selectedCard)
        {
            if (PendingChoice == null ||
                (selectedCard == null && !PendingChoice.AllowsNoSelection) ||
                (selectedCard != null && !PendingChoice.SelectableCards.Contains(selectedCard)))
            {
                return false;
            }
            SelectedCard = selectedCard;
            _submitted = true;
            PendingChoice = null;
            return true;
        }
    }

    private sealed class CountingEffect : PendingEffect
    {
        public int ResolutionCount { get; private set; }

        public CountingEffect(PlayerState controller) : base(null, controller) { }

        public override bool Resolve(GameInstance game)
        {
            ResolutionCount++;
            return true;
        }
    }

    private sealed class NoOpInstantEffect : InstantEffect
    {
        public NoOpInstantEffect(CardInstance instantCard, PlayerState controller)
            : base(instantCard, controller) { }

        protected override bool ResolveInstant(GameInstance game) => true;
    }
}
