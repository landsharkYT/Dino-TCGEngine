using Xunit;

public sealed class RulesGapTests
{
    private static GameInstance Started(out PlayerState active, out PlayerState opponent)
    {
        var first = new PlayerState(new Deck());
        var second = new PlayerState(new Deck());
        for (var i = 0; i < 60; i++)
        {
            Assert.True(first.Deck.Push(Card(61300 + i)));
            Assert.True(second.Deck.Push(Card(61400 + i)));
        }

        var game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        active = game.GetActivePlayer()!;
        opponent = game.GetNonActivePlayer()!;
        return game;
    }
    private static CardInstance Card(long id, int attack = 3, int health = 5, int defense = 2, params KeywordType[] keywords)
    {
        return new CardInstance(new DinoCardData("Rules gap dinosaur", TestCardIDs.FromInt((int)id), 0, health, attack, defense, 2, 7, "rules-gap-species", (int)TribeType.Tyrannosaurs, new List<string>(), keywords.ToList()), id);
    }

    private sealed class PlayerDamageEffect : PendingEffect
    {
        private readonly PlayerState _target;
        private readonly int _damage;

        public PlayerDamageEffect(PlayerState controller, PlayerState target, int damage)
            : base(null, controller)
        {
            _target = target;
            _damage = damage;
        }
        public override bool Resolve(GameInstance game)
        {
            _target.TakeDamage(_damage);
            return true;
        }
    }

    private static (BoardState board, CombatResolver resolver, PlayerState attackerPlayer, PlayerState defenderPlayer, CardInstance attacker, CardInstance blocker, CombatState combat) DirectCombat(CardInstance attacker, CardInstance blocker)
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        Assert.True(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra, 1));
        Assert.True(board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra, 1));
        Assert.False(blocker.IsTapped());
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();
        return (board, resolver, attackerPlayer, defenderPlayer, attacker, blocker, combat);
    }
    [Fact]
    public void FearsomeUnassignedBlockerStillDealsCombatDamage()
    {
        var attacker = Card(61001, keywords: new[] { Keywords.Fearsome });
        var first = Card(61002);
        var second = Card(61003);
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackers = new PlayerState(new Deck());
        var defenders = new PlayerState(new Deck());

        Assert.True(board.AddCardToBoard(attackers, attacker, BiomeType.Tundra, 1));
        Assert.True(board.AddCardToBoard(defenders, first, BiomeType.Tundra, 1));
        Assert.True(board.AddCardToBoard(defenders, second, BiomeType.Tundra, 1));
        Assert.False(first.IsTapped());
        Assert.False(second.IsTapped());

        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { first, second };
        combat.BeginDamageStep();
        var pending = resolver.ResolveFirstCombatHit(defenders, combat);
        resolver.ApplyPendingCombatDamage(pending, combat);

        Assert.Equal(3, attacker.GetCurrentHealth());
        Assert.Equal(4, first.GetCurrentHealth());
        Assert.Equal(5, second.GetCurrentHealth());
    }
    [Fact]
    public void StampedeDoesNotRepeatAfterADeadDoubleStrikeBlocker()
    {
        var attacker = Card(61004, attack: 10, keywords: new[] { Keywords.Stampede });
        var blocker = Card(61005, keywords: new[] { Keywords.DoubleStrike });
        var fixture = DirectCombat(attacker, blocker);

        var first = fixture.resolver.ResolveFirstCombatHit(fixture.defenderPlayer, fixture.combat);
        fixture.resolver.ApplyPendingCombatDamage(first, fixture.combat);
        var second = fixture.resolver.ResolveSecondCombatHit(fixture.defenderPlayer, fixture.combat);
        fixture.resolver.ApplyPendingCombatDamage(second, fixture.combat);

        Assert.True(blocker.IsInTarpits());
        Assert.Equal(37, fixture.defenderPlayer.GetHealth());
    }
    [Fact]
    public void MigratedAttackerDealsNoFurtherCombatDamage()
    {
        var attacker = Card(61006, keywords: new[] { Keywords.Haste });
        var blocker = Card(61007);
        var fixture = DirectCombat(attacker, blocker);
        fixture.combat.Blockers[attacker].Clear();

        Assert.True(fixture.board.MigrateCard(attacker, BiomeType.Wetlands));
        var pending = fixture.resolver.ResolveFirstCombatHit(fixture.defenderPlayer, fixture.combat);
        fixture.resolver.ApplyPendingCombatDamage(pending, fixture.combat);

        Assert.Equal(40, fixture.defenderPlayer.GetHealth());
    }
    [Fact]
    public void LethalResolvedInstantImmediatelyEndsTheGame()
    {
        var game = Started(out var active, out var opponent);
        Assert.True(opponent.SetHealth(1));
        var effect = new PlayerDamageEffect(active, opponent, 1);

        Assert.True(game.AddPendingEffect(effect, active));
        Assert.True(game.PassPriority(opponent));
        Assert.True(game.PassPriority(active));

        Assert.Equal(GameInstance.GameStatus.won, game.GetCurrentGameStatus);
        Assert.Same(active, game.GetWinningPlayer());
        Assert.False(game.OpenResponseWindow(active));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TriggerBatchGivesActivePlayerPriorityAndResolvesInReverseOrder(bool withPendingEffect)
    {
        GameInstance game = Started(out PlayerState active, out PlayerState defender);
        List<int> order = new List<int>();
        if (withPendingEffect)
        {
            Assert.True(game.AddPendingEffect(new RecordingPendingEffect(defender, 0, order), defender));
            Assert.True(game.PassPriority(active));
            Assert.Same(defender, game.GetPriorityPlayer());
        }
        PendingEffect[] batch = new PendingEffect[]
        {
            new RecordingPendingEffect(active, 1, order),
            new RecordingPendingEffect(active, 2, order),
            new RecordingPendingEffect(defender, 3, order),
            new RecordingPendingEffect(defender, 4, order)
        };

        Assert.True(game.AddTriggeredEffects(batch));
        Assert.True(game.IsResponseWindowOpen());
        for (int id = batch.Length; id > 0; id--)
        {
            Assert.Same(active, game.GetPriorityPlayer());
            Assert.True(game.PassPriority(active));
            Assert.Equal(batch.Length - id, order.Count);
            Assert.True(game.PassPriority(defender));
            Assert.Equal(id, order[^1]);
        }
        if (withPendingEffect)
        {
            Assert.True(game.PassPriority(active));
            Assert.True(game.PassPriority(defender));
            Assert.Equal(0, order[^1]);
        }
        Assert.False(game.HasPendingEffects());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Fact]
    public void TriggerBatchWithAnInvalidEntryLeavesTheResponseWindowUntouched()
    {
        GameInstance game = Started(out PlayerState active, out PlayerState defender);
        List<int> order = new List<int>();
        PendingEffect valid = new RecordingPendingEffect(active, 1, order);
        PendingEffect foreign = new RecordingPendingEffect(new PlayerState(new Deck()), 2, order);
        Assert.True(game.AddTriggeredEffects(Array.Empty<PendingEffect>()));
        Assert.False(game.IsResponseWindowOpen());
        Assert.True(game.AddPendingEffect(valid, active));
        Assert.True(game.PassPriority(defender));

        Assert.False(game.AddTriggeredEffects(new[] { valid, foreign }));
        Assert.False(game.AddTriggeredEffects(new[] { valid, null! }));
        Assert.Same(active, game.GetPriorityPlayer());
        Assert.True(game.PassPriority(active));
        Assert.Equal(1, Assert.Single(order));
        Assert.False(game.HasPendingEffects());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Fact]
    public void PendingEffectsPreventPhaseAdvancement()
    {
        var game = Started(out var active, out var opponent);
        var order = new List<int>();
        var effect = new RecordingPendingEffect(active, 61010, order);

        Assert.True(game.AddPendingEffect(effect, active));
        Assert.False(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Untap, game.GetCurrentPhase);
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(opponent, game.GetPriorityPlayer());
    }
    [Fact]
    public void PendingEffectsPreventMigrationWithoutSpendingBiomass()
    {
        var game = Started(out var active, out _);
        Assert.True(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase());
        var card = active.Hand.Peek();
        Assert.True(active.AddBiomass(2));
        Assert.True(game.PlayCard(active, card, BiomeType.Tundra));
        Assert.True(active.AddBiomass(1));
        var before = active.GetCurrentBiomass();
        var biome = card.GetCurrentBiome();
        Assert.True(game.AddPendingEffect(new RecordingPendingEffect(active, 61011, new List<int>()), active));

        Assert.False(game.MigrateCard(active, card, BiomeType.Wetlands));
        Assert.Equal(before, active.GetCurrentBiomass());
        Assert.Equal(biome, card.GetCurrentBiome());
    }
    [Fact]
    public void PendingEffectsPreventBiomassPlacement()
    {
        var game = Started(out var active, out _);
        Assert.True(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase());
        var card = active.Hand.Peek();
        Assert.True(game.AddPendingEffect(new RecordingPendingEffect(active, 61012, new List<int>()), active));

        Assert.False(game.BiomassCard(active, card));
        Assert.True(active.Hand.Contains(card));
        Assert.Equal(CardZones.Hand, card.GetCurrentZoneName());
    }
    [Fact]
    public void PendingEffectsPreventUnearthedPlay()
    {
        var game = Started(out var active, out _);
        Assert.True(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase());
        var card = active.Hand.Peek();
        Assert.True(card.AddKeyword(Keywords.Unearthed.Name, 1));
        Assert.True(card.SendToTarpits() && active.AddCardToTarpits(card));
        Assert.True(active.AddBiomass(2));
        var before = active.GetCurrentBiomass();
        Assert.True(game.AddPendingEffect(new RecordingPendingEffect(active, 61016, new List<int>()), active));

        Assert.False(game.PlayUnearthed(active, card, BiomeType.Tundra));
        Assert.Equal(before, active.GetCurrentBiomass());
        Assert.True(active.Tarpits.Contains(card));
    }
    [Fact]
    public void PendingEffectsPreventCombatDamageResolution()
    {
        var game = Started(out var active, out _);
        Assert.True(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase());
        var attacker = active.Hand.Peek();
        Assert.True(attacker.AddKeyword(Keywords.Haste.Name, 1));
        Assert.True(active.AddBiomass(2) && game.PlayCard(active, attacker, BiomeType.Tundra));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.AddPendingEffect(new RecordingPendingEffect(active, 61017, new List<int>()), active));

        Assert.False(game.ResolveCombat());
        Assert.Equal(GameInstance.CombatStep.Damage, GetCombatStep(game));
    }
    [Fact]
    public void PendingEffectsPauseCombatDeclarationsUntilTheStackClears()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = Card(61018, keywords: new[] { Keywords.Haste });
        CardInstance blocker = Card(61019, keywords: new[] { Keywords.Haste });
        Assert.True(game.Board.AddCardToBoard(active, attacker, BiomeType.Tundra, game.GetTurnCount));
        Assert.True(game.Board.AddCardToBoard(defender, blocker, BiomeType.Tundra, game.GetTurnCount));
        List<CardInstance> attackers = new List<CardInstance> { attacker };
        List<int> resolutionOrder = new List<int>();

        Assert.True(game.AddPendingEffect(new RecordingPendingEffect(active, 1, resolutionOrder), active));
        Assert.False(game.DeclareAttackers(active, attackers));
        Assert.Equal(GameInstance.CombatStep.DeclareAttackers, GetCombatStep(game));
        Assert.Empty(game.CombatState.Attackers);
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.False(game.DeclareAttackers(active, attackers));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareAttackers(active, attackers));

        Assert.True(game.AddPendingEffect(new RecordingPendingEffect(defender, 2, resolutionOrder), defender));
        Assert.False(game.DeclareBlocker(defender, attacker, blocker));
        Assert.False(game.FinishBlockerDeclaration());
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, GetCombatStep(game));
        Assert.Empty(game.CombatState.Blockers[attacker]);
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.False(game.DeclareBlocker(defender, attacker, blocker));
        Assert.False(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.Equal(GameInstance.CombatStep.Damage, GetCombatStep(game));
    }
    [Fact]
    public void BeginningAndEndingCombatClearHeldBlockTriggers()
    {
        CombatState state = new CombatState();
        PlayerState defender = new PlayerState(new Deck());
        PendingEffect trigger = new RecordingPendingEffect(defender, 1, new List<int>());

        state.PendingBlockDeclarationEffects.Add(trigger);
        state.BeginCombat();
        Assert.Empty(state.PendingBlockDeclarationEffects);

        state.PendingBlockDeclarationEffects.Add(trigger);
        state.EndCombat();
        Assert.Empty(state.PendingBlockDeclarationEffects);
    }
    [Fact]
    public void PoisonDeathCleansUpEveryAdaptationOnce()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Card(61013);
        var first = new CardInstance(new EffectCardData("First adaptation", TestCardIDs.FromInt(61014), 0, 1, CardType.Adaptation), 61014);
        var second = new CardInstance(new EffectCardData("Second adaptation", TestCardIDs.FromInt(61015), 0, 1, CardType.Adaptation), 61015);
        Assert.True(board.AddCardToBoard(owner, host, BiomeType.Tundra, 1));
        Assert.True(first.SendToHand() && owner.Hand.Push(first));
        Assert.True(second.SendToHand() && owner.Hand.Push(second));
        Assert.True(board.AttachAdaptation(owner, host, first));
        Assert.True(board.AttachAdaptation(owner, host, second));
        Assert.True(host.AddCounter(Counters.Poison.Name, 3));
        Assert.True(board.CollectCardsSentToTarpits());

        Assert.True(host.IsInTarpits());
        Assert.True(first.IsInTarpits() && second.IsInTarpits());
        Assert.Equal(3, owner.Tarpits.Size());
        Assert.Null(board.GetController(host));
        Assert.Null(board.GetController(first));
        Assert.Null(board.GetController(second));
        Assert.True(board.CollectCardsSentToTarpits());
        Assert.Equal(3, owner.Tarpits.Size());
    }
    [Fact]
    public async Task ConcurrentCombatResolutionDealsDamageOnce()
    {
        var game = Started(out var active, out var defender);
        Assert.True(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase());
        var attacker = active.Hand.Peek();
        Assert.True(attacker.AddKeyword(Keywords.Haste.Name, 1));
        Assert.True(active.AddBiomass(2) && game.PlayCard(active, attacker, BiomeType.Tundra));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);

        var results = await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(game.ResolveCombat)));

        Assert.Equal(1, results.Count(result => result));
        Assert.Equal(37, defender.GetHealth());
    }
    private static GameInstance.CombatStep GetCombatStep(GameInstance game)
    {
        return game.CombatState.Step;
    }
}
