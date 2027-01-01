using Xunit;

public sealed class RulesAuditTests
{
    private static CardInstance Card(long id, params KeywordType[] keywords) => new(new DinoCardData("Audit dinosaur", TestCardIDs.FromInt(1), 2, 5, 3, 2, 4, 7, "audit-species", (int)TribeType.Tyrannosaurs, new List<string>(), keywords.ToList()), id);
    private static GameInstance Started(out PlayerState active, out PlayerState other)
    {
        Deck MakeDeck(long start)
        {
            var deck = new Deck();
            for (int i = 0; i < 60; i++) Assert.True(deck.Push(Card(start + i)));
            return deck;
        }
        var first = new PlayerState(MakeDeck(100));
        var second = new PlayerState(MakeDeck(200));
        var game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        active = game.GetActivePlayer()!;
        other = active == first ? second : first;
        return game;
    }
    private static void AdvanceToMain(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
    }
    private static void EndTurn(GameInstance game)
    {
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(game.GetActivePlayer()!, new()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.End, game.GetCurrentPhase);
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
        Assert.True(game.AdvancePhase());
    }
    [Fact]
    public void FirstTurnDrawsOneAndLaterTurnsDrawTwo()
    {
        var game = Started(out var first, out var second);
        AdvanceToMain(game);
        Assert.Equal(8, first.Hand.Size());
        Assert.Equal(52, first.Deck.Size());
        EndTurn(game);
        Assert.Same(second, game.GetActivePlayer());
        Assert.Equal(2, game.GetTurnCount);
        AdvanceToMain(game);
        Assert.Equal(9, second.Hand.Size());
        Assert.Equal(51, second.Deck.Size());
        EndTurn(game);
        Assert.Same(first, game.GetActivePlayer());
        Assert.Equal(3, game.GetTurnCount);
        AdvanceToMain(game);
        Assert.Equal(10, first.Hand.Size());
        Assert.Equal(50, first.Deck.Size());
    }
    [Fact]
    public void RequiredDrawFromEmptyDeckEndsGameAndRejectsFurtherCommands()
    {
        var game = Started(out var winner, out var loser);
        AdvanceToMain(game);
        EndTurn(game);
        while (loser.Deck.Size() > 0) Assert.True(loser.DrawCard());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.False(game.AdvancePhase());
        Assert.Same(winner, game.GetWinningPlayer());
        Assert.Equal(GameInstance.GameStatus.lost, game.GetResultFor(loser));
        Assert.False(game.OpenResponseWindow(winner));
        Assert.False(game.AdvancePhase());
    }
    [Theory]
    [InlineData(0, 40)]
    [InlineData(-3, 40)]
    [InlineData(40, 0)]
    [InlineData(0, 0)]
    [InlineData(-1, -2)]
    public void HealthLossAndSimultaneousLossProduceCorrectResults(int firstHP, int secondHP)
    {
        var game = Started(out var first, out var second);
        Assert.True(first.SetHealth(firstHP));
        Assert.True(second.SetHealth(secondHP));
        Assert.False(game.AdvancePhase());
        if (firstHP <= 0 && secondHP <= 0)
        {
            Assert.Equal(GameInstance.GameStatus.draw, game.GetResultFor(first));
            Assert.Equal(GameInstance.GameStatus.draw, game.GetResultFor(second));
            Assert.Null(game.GetWinningPlayer());
        }
        else
        {
            var winner = firstHP > 0 ? first : second;
            Assert.Same(winner, game.GetWinningPlayer());
            Assert.Equal(GameInstance.GameStatus.won, game.GetResultFor(winner));
        }
    }
    [Fact]
    public void EachPlayersBiomassExpiresAtTheirOwnTurnEnd()
    {
        var game = Started(out var active, out var opponent);
        AdvanceToMain(game);
        Assert.True(active.AddBiomass(9));
        Assert.True(opponent.AddBiomass(3));
        EndTurn(game);
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(3, opponent.GetCurrentBiomass());

        AdvanceToMain(game);
        EndTurn(game);
        Assert.Equal(0, opponent.GetCurrentBiomass());
    }
    [Fact]
    public void CleanupRequiresDiscardToNineBeforeEndingTurn()
    {
        var game = Started(out var active, out var opponent);
        AdvanceToMain(game);
        Assert.True(active.DrawCards(3));
        Assert.Equal(11, active.Hand.Size());
        Assert.True(opponent.DrawCards(3));
        CardInstance firstDiscard = active.Hand.Peek();
        CardInstance opponentCard = opponent.Hand.Peek();
        Assert.False(game.DiscardCard(active, firstDiscard));
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
        Assert.False(game.AdvancePhase());
        Assert.Same(active, game.GetActivePlayer());

        Assert.False(game.DiscardCard(opponent, opponentCard));
        Assert.False(game.DiscardCard(active, opponentCard));
        Assert.True(game.AddPendingEffect(new CallbackEffect(null, active, _ => true), active));
        Assert.False(game.DiscardCard(active, firstDiscard));
        PassTwice(game);
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.DiscardCard(active, firstDiscard));
        Assert.False(game.DiscardCard(active, firstDiscard));
        Assert.Equal(10, active.Hand.Size());
        Assert.False(game.AdvancePhase());
        CardInstance secondDiscard = active.Hand.Peek();
        Assert.True(game.DiscardCard(active, secondDiscard));
        Assert.Equal(9, active.Hand.Size());
        Assert.DoesNotContain(firstDiscard, active.Hand.GetCards());
        Assert.DoesNotContain(secondDiscard, active.Hand.GetCards());
        Assert.Equal(new[] { firstDiscard, secondDiscard }, active.Tarpits.GetCards());
        Assert.All(active.Tarpits.GetCards(), card => Assert.Equal(CardZones.Tarpits, card.GetCurrentZoneName()));
        Assert.False(game.DiscardCard(active, active.Hand.Peek()));
        Assert.True(game.AdvancePhase());
        Assert.Same(opponent, game.GetActivePlayer());
        Assert.Equal(GameInstance.GamePhases.Untap, game.GetCurrentPhase);
    }
    [Fact]
    public void PendingTriggerSurvivesSourceLeavingPlay()
    {
        var game = Started(out var active, out _);
        var source = Card(900);
        Assert.True(game.Board.AddCardToBoard(active, source, BiomeType.Plains, game.GetTurnCount));
        int calls = 0;
        Assert.True(game.AddPendingEffect(new CallbackEffect(source, active, _ => { calls++; return true; }), active));
        Assert.True(game.Board.SendCardToTarpits(source));
        PassTwice(game);
        Assert.Equal(1, calls);
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void ResolutionAllowsAnotherResponseBeforeOlderEffectResolves()
    {
        var game = Started(out var active, out var opponent);
        var order = new List<int>();
        PendingEffect Effect(int id) => new CallbackEffect(null, active, _ => { order.Add(id); return true; });
        Assert.True(game.AddPendingEffect(Effect(1), active));
        Assert.True(game.AddPendingEffect(Effect(2), active));
        PassTwice(game);
        Assert.Equal(new[] { 2 }, order);
        Assert.Same(active, game.GetPriorityPlayer());
        Assert.True(game.AddPendingEffect(Effect(3), active));
        Assert.Same(opponent, game.GetPriorityPlayer());
        PassTwice(game);
        PassTwice(game);
        Assert.Equal(new[] { 2, 3, 1 }, order);
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Null(game.GetPriorityPlayer());
    }
    private static void PassTwice(GameInstance game)
    {
        Assert.True(game.PassPriority(game.GetPriorityPlayer()!));
        Assert.True(game.PassPriority(game.GetPriorityPlayer()!));
    }

    private sealed class CallbackEffect(CardInstance? source, PlayerState controller, Func<GameInstance, bool> callback) : PendingEffect(source, controller)
    {
        public override bool Resolve(GameInstance game) => callback(game);
    }

    [Fact]
    public async Task ConcurrentNormalMigrationSpendsOnceAndMovesOnce()
    {
        for (int iteration = 0; iteration < 25; iteration++)
        {
            var game = Started(out var active, out _);
            AdvanceToMain(game);
            var card = active.Hand.Peek();
            Assert.True(active.AddBiomass(10));
            Assert.True(game.PlayCard(active, card, BiomeType.Plains));
            GameTestSetup.CloseEmptyResponseWindow(game);
            bool[] results = await Race(() => game.MigrateCard(active, card, BiomeType.Wetlands));
            Assert.Equal(1, results.Count(result => result));
            Assert.Equal(7, active.GetCurrentBiomass());
            Assert.Equal(BiomeType.Wetlands, card.GetCurrentBiome());
            Assert.Single(game.Board.GetCardsInPlay());
        }
    }
    [Fact]
    public async Task ConcurrentUnearthedPlayPaysOnceAndPreservesUniqueMembership()
    {
        for (int iteration = 0; iteration < 25; iteration++)
        {
            var game = Started(out var active, out _);
            AdvanceToMain(game);
            var card = Card(901, Keywords.Unearthed);
            Assert.True(card.SendToTarpits());
            Assert.True(active.AddCardToTarpits(card));
            Assert.True(active.AddBiomass(20));
            bool[] results = await Race(() => game.PlayUnearthed(active, card, BiomeType.Plains));
            Assert.Equal(1, results.Count(result => result));
            Assert.Equal(16, active.GetCurrentBiomass());
            Assert.Equal(1, card.GetUnearthedCounter());
            Assert.False(active.Tarpits.Contains(card));
            Assert.Single(game.Board.GetCardsInPlay(), current => current == card);
        }
    }
    private static async Task<bool[]> Race(Func<bool> command)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, 16).Select(_ => Task.Run(async () =>
        {
            await gate.Task;
            return command();
        })).ToArray();
        gate.SetResult();
        return await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(15));
    }
    [Fact]
    public async Task ConcurrentPhenomenonReplacementPreservesEveryCardExactlyOnce()
    {
        for (int iteration = 0; iteration < 25; iteration++)
        {
            var game = Started(out var active, out _);
            AdvanceToMain(game);
            var cards = Enumerable.Range(0, 16).Select(index => new CardInstance(new EffectCardData("Audit phenomenon", TestCardIDs.FromInt(index + 10), 1, 1, CardType.Phenomenon), 1000 + index)).ToArray();
            foreach (var card in cards)
            {
                Assert.True(card.SendToHand());
                Assert.True(active.Hand.Push(card));
            }
            Assert.True(active.AddBiomass(16));
            for (int remaining = cards.Length; remaining > 0; remaining--)
            {
                var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                var tasks = cards.Where(active.Hand.Contains).Select(card => Task.Run(async () =>
                {
                    await gate.Task;
                    return game.PlayCard(active, card, BiomeType.None);
                })).ToArray();
                gate.SetResult();
                bool[] results = await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(15));
                Assert.Equal(remaining, results.Length);
                Assert.Single(results, succeeded => succeeded);
                Assert.Equal(remaining - 1, active.GetCurrentBiomass());
                GameTestSetup.CloseEmptyResponseWindow(game);
            }
            Assert.Equal(0, active.GetCurrentBiomass());
            Assert.Equal(15, active.Tarpits.Size());
            Assert.Single(cards, card => card.IsInPlay());
            Assert.All(cards.Where(card => card.IsInTarpits()), card =>
            {
                Assert.Null(game.Board.GetController(card));
                Assert.Single(active.Tarpits.GetCards(), current => current == card);
            });
            Assert.Empty(game.Board.GetCardsInPlay());
        }
    }
    [Theory]
    [InlineData("gain")]
    [InlineData("spend")]
    public async Task ConcurrentPlayerBiomassMutationsConserveThePool(string operation)
    {
        for (int iteration = 0; iteration < 25; iteration++)
        {
            var player = new PlayerState(new Deck());
            if (operation == "spend") Assert.True(player.AddBiomass(16));
            var results = await Race(() => operation == "gain" ? player.AddBiomass(1) : player.SpendBiomass(1));
            Assert.All(results, Assert.True);
            Assert.Equal(operation == "gain" ? 16 : 0, player.GetCurrentBiomass());
        }
    }
    [Fact]
    public void DeckReadResultsRemainStableAfterDeckMutation()
    {
        var deck = new Deck();
        var card = Card(902);
        Assert.True(deck.Push(card));
        var snapshot = deck.GetCards();
        Assert.Same(card, deck.Pop());
        Assert.Single(snapshot);
    }
    [Fact]
    public void BoardReadResultsRemainStableAfterRemoval()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var card = Card(920);
        Assert.True(board.AddCardToBoard(owner, card, BiomeType.Plains, 1));
        var snapshot = board.GetCardsInPlay();
        Assert.True(board.SendCardToTarpits(card));
        Assert.Single(snapshot);
        Assert.Same(card, snapshot[0]);
        Assert.Empty(board.GetCardsInPlay());
    }
    [Fact]
    public void EffectCreatedDuringResolutionRemainsPendingAndResolvesOnce()
    {
        var game = Started(out var active, out _);
        int childCalls = 0;
        var child = new CallbackEffect(null, active, _ => { childCalls++; return true; });
        var parent = new CallbackEffect(null, active, current => current.AddPendingEffect(child, active));
        Assert.True(game.AddPendingEffect(parent, active));
        PassTwice(game);
        Assert.True(game.HasPendingEffects());
        PassTwice(game);
        Assert.Equal(1, childCalls);
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public async Task ConcurrentInstantPlayPaysOnceAndResolvesOnce()
    {
        for (int iteration = 0; iteration < 25; iteration++)
        {
            var game = Started(out var active, out _);
            var card = new CardInstance(new EffectCardData("Audit Instant", TestCardIDs.FromInt(2), 2, 1, CardType.Instant), 903);
            Assert.True(card.SendToHand());
            Assert.True(active.Hand.Push(card));
            Assert.True(active.AddBiomass(20));
            Assert.True(game.OpenResponseWindow(active));
            var effect = new RecordingInstantEffect(card, active, 1, new List<int>());
            var results = await Race(() => game.PlayInstant(active, card, effect));
            Assert.Equal(1, results.Count(result => result));
            Assert.Equal(18, active.GetCurrentBiomass());
            Assert.False(active.Hand.Contains(card));
            PassTwice(game);
            Assert.Equal(1, effect.ResolveCount);
            Assert.Single(active.Tarpits.GetCards(), current => current == card);
        }
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BlockerMigrationPreventsFurtherDamageAndPreservesBlockedStatus(bool stampede)
    {
        var game = Started(out var active, out var defender);
        AdvanceToMain(game);
        var attacker = Card(904, stampede ? new[] { Keywords.Haste, Keywords.Stampede } : new[] { Keywords.Haste });
        var blocker = Card(905);
        Assert.True(attacker.SendToHand());
        Assert.True(active.Hand.Push(attacker));
        Assert.True(active.AddBiomass(10));
        Assert.True(game.PlayCard(active, attacker, BiomeType.Plains));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.Board.AddCardToBoard(defender, blocker, BiomeType.Plains, game.GetTurnCount));
        Assert.False(blocker.IsTapped());
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new() { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.Board.MigrateCard(blocker, BiomeType.Wetlands));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.Equal(5, attacker.GetCurrentHealth());
        Assert.Equal(5, blocker.GetCurrentHealth());
        Assert.Equal(stampede ? 37 : 40, defender.GetHealth());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RegenerationPreservesArmorPoisonBleedAndRejectsSecondLethal(bool thickHide)
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var card = Card(906, Keywords.Regeneration);
        Assert.True(board.AddCardToBoard(owner, card, BiomeType.Plains, 1));
        if (thickHide) Assert.True(card.AddKeyword(Keywords.ThickHide.Name, 1));
        Assert.True(card.ApplyArmorDamage(1));
        Assert.True(card.AddCounter("poison", 2));
        Assert.True(card.AddCounter("bleed", 1));
        Assert.True(owner.AddBiomass(2));
        Assert.True(card.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        Assert.True(board.ResolveLethalCard(card));
        Assert.True(card.IsInPlay());
        Assert.Equal(5, card.GetCurrentHealth());
        Assert.Equal(1, card.GetCurrentDefense());
        Assert.True(card.HasCounter("poison"));
        Assert.True(card.HasCounter("bleed"));
        Assert.True(card.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        Assert.True(board.ResolveLethalCard(card));
        Assert.True(card.IsInTarpits());
    }
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void DoubleStrikeStampedeAndPunctureComposeAcrossOrderedBlockers(bool doubleStrike, bool stampede, bool puncture)
    {
        var board = new BoardState();
        var attacking = new PlayerState(new Deck());
        var defending = new PlayerState(new Deck());
        var attacker = Card(910, Keywords.Haste, Keywords.Fearsome);
        Assert.True(attacker.ModifyCurrentAttack(7)); // 10 ATK
        Assert.True(attacker.ModifyCurrentHealth(20, true));
        if (doubleStrike) Assert.True(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1));
        if (stampede) Assert.True(attacker.AddKeyword(Keywords.Stampede.Name, 1));
        if (puncture) Assert.True(attacker.AddKeyword(Keywords.Puncture.Name, 1));
        var first = Card(911);
        var second = Card(912);
        Assert.True(board.AddCardToBoard(attacking, attacker, BiomeType.Plains, 1));
        Assert.True(board.AddCardToBoard(defending, first, BiomeType.Plains, 1));
        Assert.True(board.AddCardToBoard(defending, second, BiomeType.Plains, 1));
        Assert.False(first.IsTapped());
        Assert.False(second.IsTapped());
        var resolver = new CombatResolver(board);
        var state = new CombatState();
        state.BeginCombat();
        Assert.True(resolver.DeclareAttackers(attacking, new() { attacker }, attacking, state, 2));
        Assert.True(resolver.DeclareBlocker(defending, defending, attacking, attacker, first, state, 2));
        Assert.True(resolver.DeclareBlocker(defending, defending, attacking, attacker, second, state, 2));
        Assert.True(resolver.FinishBlockerDeclaration(state, attacking, 2));
        resolver.ApplyPendingCombatDamage(resolver.ResolveFirstCombatHit(defending, state), state);
        resolver.ApplyPendingCombatDamage(resolver.ResolveSecondCombatHit(defending, state), state);
        Assert.Equal(40, defending.GetHealth());
        if (puncture)
        {
            Assert.True(first.IsInTarpits());
            Assert.True(second.IsInTarpits());
        }
        else if (doubleStrike && stampede)
        {
            // Each 5-ATK hit pays DEF independently: 3 HP first, then 2 HP.
            Assert.True(first.IsInTarpits());
            Assert.Equal(5, second.GetCurrentHealth());
        }
        else
        {
            Assert.True(first.IsInTarpits());
            Assert.Equal(4, second.GetCurrentHealth());
        }
    }
}
