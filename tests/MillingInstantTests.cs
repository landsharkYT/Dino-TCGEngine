using Xunit;

public sealed class MillingInstantTests
{
    [Theory]
    [InlineData(11, 12, 5)]
    [InlineData(12, 12, 9)]
    [InlineData(12, 2, 2)]
    [InlineData(12, 0, 0)]
    public void BuriedStratumUsesStartingTarpitsCountAndMillsAvailableCards(int startingTarpits, int startingDeck, int expectedMilled)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        Assert.True(fixture.Opponent.TryMillTopCardsToTarpits(startingTarpits, out _));
        while (fixture.Opponent.Deck.Size() > startingDeck)
        {
            fixture.Opponent.Deck.Pop();
        }
        CardInstance[] expectedCards = fixture.Opponent.Deck.GetCards().Reverse().Take(expectedMilled).ToArray();
        CardInstance instant = AddInstant(fixture.Active, "buried-stratum-effect");

        Assert.True(game.OpenResponseWindow(fixture.Active));
        Assert.True(game.PlayMappedInstant(fixture.Active, instant));
        Assert.Equal(startingDeck, fixture.Opponent.Deck.Size());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(expectedCards, fixture.Opponent.Tarpits.GetCards().Skip(startingTarpits));
        Assert.Equal(startingDeck - expectedMilled, fixture.Opponent.Deck.Size());
        Assert.Equal(GameInstance.GameStatus.active, game.GetCurrentGameStatus);
        Assert.Contains(instant, fixture.Active.Tarpits.GetCards());
    }
    [Fact]
    public void MillReturnsTopFirstAndChecksEverySelectedCardBeforeMovingAny()
    {
        PlayerState player = new PlayerState(new Deck());
        CardInstance bottom = GameEngineCliHarness.Dinosaur();
        CardInstance top = GameEngineCliHarness.Dinosaur();
        Assert.True(bottom.SendToHand());
        Assert.True(player.Deck.Push(bottom));
        Assert.True(player.Deck.Push(top));

        Assert.False(player.TryMillTopCardsToTarpits(2, out IReadOnlyList<CardInstance> rejected));
        Assert.Empty(rejected);
        Assert.Equal(new[] { bottom, top }, player.Deck.GetCards());
        Assert.Empty(player.Tarpits.GetCards());

        Assert.True(bottom.SendToDeckFromHand());
        Assert.True(player.TryMillTopCardsToTarpits(3, out IReadOnlyList<CardInstance> moved));
        Assert.Equal(new[] { top, bottom }, moved);
        Assert.Empty(player.Deck.GetCards());
    }
    [Fact]
    public void LostTrailRejectsUnblockedAttackerBeforePayment()
    {
        (CliGame fixture, CardInstance attacker) = StartCombatWithAttacker(blocked: false);
        CardInstance instant = AddInstant(fixture.Opponent, "lost-trail-effect", cost: 2);
        Assert.True(fixture.Opponent.AddBiomass(2));
        Assert.True(fixture.Game.PassPriority(fixture.Active));

        Assert.False(fixture.Game.PlayMappedInstant(fixture.Opponent, instant, target: attacker));
        Assert.Equal(2, fixture.Opponent.GetCurrentBiomass());
        Assert.Contains(instant, fixture.Opponent.Hand.GetCards());
        Assert.False(fixture.Game.HasPendingEffects());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LostTrailMillsAndReducesAttackOnlyIfTargetRemainsInCombat(bool removeAttacker)
    {
        (CliGame fixture, CardInstance attacker) = StartCombatWithAttacker(blocked: true);
        GameInstance game = fixture.Game;
        int initialAttack = attacker.GetCurrentAttack();
        CardInstance[] expectedCards = fixture.Active.Deck.GetCards().Reverse().Take(3).ToArray();
        CardInstance instant = AddInstant(fixture.Opponent, "lost-trail-effect");
        Assert.True(game.PassPriority(fixture.Active));
        Assert.True(game.PlayMappedInstant(fixture.Opponent, instant, target: attacker));
        Assert.Equal(initialAttack, attacker.GetCurrentAttack());
        Assert.Empty(fixture.Active.Tarpits.GetCards());
        if (removeAttacker)
        {
            Assert.True(game.CombatState.MarkRemovedFromCombat(attacker));
        }

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Contains(instant, fixture.Opponent.Tarpits.GetCards());
        if (removeAttacker)
        {
            Assert.Equal(initialAttack, attacker.GetCurrentAttack());
            Assert.Empty(fixture.Active.Tarpits.GetCards());
            return;
        }

        Assert.Equal(initialAttack - 2, attacker.GetCurrentAttack());
        Assert.Equal(expectedCards, fixture.Active.Tarpits.GetCards());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.Equal(initialAttack, attacker.GetCurrentAttack());
    }
    private static (CliGame Fixture, CardInstance Attacker) StartCombatWithAttacker(bool blocked)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Haste });
        Assert.True(fixture.Game.DeclareAttackers(fixture.Active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(fixture.Game);
        if (blocked)
        {
            CardInstance blocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
            Assert.True(fixture.Game.ProposeBlock(fixture.Opponent, attacker, blocker));
        }
        Assert.True(fixture.Game.CommitProposedBlocks(fixture.Opponent));
        return (fixture, attacker);
    }
    private static CardInstance AddInstant(PlayerState controller, string abilityKey, int cost = 0)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(abilityKey, TestCardIDs.FromInt((int)id), cost, -1, CardType.Instant)
        {
            AbilityKeys = new[] { abilityKey }
        };
        return GameEngineCliHarness.InHand(controller, new CardInstance(data, id));
    }
}
