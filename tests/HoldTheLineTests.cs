using Xunit;

public sealed class HoldTheLineTests
{
    [Fact]
    public void HoldTheLineOnlyTargetsFriendlyCommittedBlockersDuringDamage()
    {
        GameInstance game = StartCombat(out PlayerState active, out PlayerState defender, out CardInstance attacker, out CardInstance blocker);
        CardInstance activeInstant = AddInstant(active);
        CardInstance defenderInstant = AddInstant(defender);

        Assert.False(game.PlayMappedInstant(defender, defenderInstant, target: blocker));
        CommitBlock(game, defender, attacker, blocker);

        Assert.False(game.PlayMappedInstant(active, activeInstant, target: attacker));
        Assert.False(game.PlayMappedInstant(active, activeInstant, target: blocker));
        Assert.True(game.PassPriority(active));
        Assert.True(game.PlayMappedInstant(defender, defenderInstant, target: blocker));
        Assert.Equal(0, game.CombatState.GetCombatDamagePrevention(blocker));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(2, game.CombatState.GetCombatDamagePrevention(blocker));
        Assert.Equal(1, game.Board.GetEffectiveAttack(blocker));

        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.OpenResponseWindow(defender));
        Assert.True(game.CombatState.MarkRemovedFromCombat(blocker));
        Assert.False(game.PlayMappedInstant(defender, AddInstant(defender), target: blocker));
    }
    [Fact]
    public void HoldTheLineRechecksIfBlockerLeavesCombatBeforeResolution()
    {
        GameInstance game = StartCombat(out PlayerState active, out PlayerState defender, out CardInstance attacker, out CardInstance blocker);
        CommitBlock(game, defender, attacker, blocker);
        Assert.True(game.PassPriority(active));
        CardInstance instant = AddInstant(defender);
        Assert.True(game.PlayMappedInstant(defender, instant, target: blocker));
        Assert.True(game.CombatState.MarkRemovedFromCombat(blocker));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Contains(instant, defender.Tarpits.GetCards());
        Assert.Equal(0, game.CombatState.GetCombatDamagePrevention(blocker));
        Assert.Equal(0, game.Board.GetEffectiveAttack(blocker));
    }
    [Theory]
    [InlineData(3, 1, false, 1, 0)]
    [InlineData(5, 2, false, 1, 0)]
    [InlineData(2, 1, true, 0, 0)]
    [InlineData(1, 1, false, 0, 1)]
    public void HoldTheLinePreventsDamageThroughCombatAndExpires(int attack, int copies, bool doubleStrike, int expectedDamage, int remainingPrevention)
    {
        GameInstance game = StartCombat(out PlayerState active, out PlayerState defender, out CardInstance attacker, out CardInstance blocker, attack, doubleStrike);
        CommitBlock(game, defender, attacker, blocker);
        for (int copy = 0; copy < copies; copy++)
        {
            Assert.True(game.PassPriority(active));
            Assert.True(game.PlayMappedInstant(defender, AddInstant(defender), target: blocker));
            AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        }

        Assert.Equal(copies * 2, game.CombatState.GetCombatDamagePrevention(blocker));
        Assert.Equal(copies, game.Board.GetEffectiveAttack(blocker));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());

        Assert.Equal(blocker.GetMaxHealth() - expectedDamage, blocker.GetCurrentHealth());
        Assert.Equal(expectedDamage > 0, blocker.HasCounter(Counters.Poison.Name));
        Assert.Equal(remainingPrevention, game.CombatState.GetCombatDamagePrevention(blocker));
        Assert.Equal(attacker.GetMaxHealth() - copies, attacker.GetCurrentHealth());
        Assert.True(game.AdvancePhase());
        Assert.Equal(0, game.CombatState.GetCombatDamagePrevention(blocker));
        Assert.Equal(0, game.Board.GetEffectiveAttack(blocker));
    }
    private static GameInstance StartCombat(out PlayerState active, out PlayerState defender, out CardInstance attacker, out CardInstance blocker, int attack = 3, bool doubleStrike = false)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out active, out defender);
        List<KeywordType> keywords = new List<KeywordType> { Keywords.Haste, Keywords.Venomous };
        if (doubleStrike)
        {
            keywords.Add(Keywords.DoubleStrike);
        }

        attacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, attack: attack, defense: 0, keywords: keywords);
        blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, BiomeType.Plains, attack: 0, defense: 0);
        Assert.False(blocker.IsTapped());
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        return game;
    }
    private static void CommitBlock(GameInstance game, PlayerState defender, CardInstance attacker, CardInstance blocker)
    {
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, blocker));
        Assert.True(game.CommitProposedBlocks(defender));
    }
    private static CardInstance AddInstant(PlayerState player)
    {
        long id = AdaptationAbilityTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Hold the Line", TestCardIDs.FromInt((int)id), 0, -1, CardType.Instant)
        {
            AbilityKeys = new[] { "hold-the-line-effect" }
        };
        return GameEngineCliHarness.InHand(player, new CardInstance(data, id));
    }
}
