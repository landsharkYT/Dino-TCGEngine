using Xunit;

public sealed class ShatterArmorAndThickSkullTests
{
    [Fact]
    public void MappedShatterArmorSetsLegalDinosaurDefenseToZero()
    {
        Scenario scenario = ReadyScenario("shatter-armor-effect");

        PlayAndResolve(scenario);

        Assert.Equal(0, scenario.Target.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Theory]
    [InlineData(2, 4)]
    [InlineData(-1, 1)]
    public void ShatterArmorOverridesExistingTemporaryDefenseModifier(
        int existingModifier,
        int defenseAfterShatterExpires)
    {
        Scenario scenario = ReadyScenario("shatter-armor-effect");
        int turn = scenario.Game.GetTurnCount;
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            existingModifier,
            turn,
            TemporaryStatModifierDuration.EndOfTurn,
            turn + 1));

        PlayAndResolve(scenario);

        Assert.Equal(0, scenario.Target.GetCurrentDefense());
        Assert.True(scenario.Target.ExpireTemporaryStatModifiers(turn));
        Assert.Equal(defenseAfterShatterExpires, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void ShatterArmorPreservesHealthAttackSizeAndArmorDamage()
    {
        Scenario scenario = ReadyScenario("shatter-armor-effect");
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-1, false));
        int healthBefore = scenario.Target.GetCurrentHealth();
        int attackBefore = scenario.Target.GetCurrentAttack();
        int sizeBefore = scenario.Target.GetCurrentSize();

        PlayAndResolve(scenario);

        Assert.Equal(0, scenario.Target.GetCurrentDefense());
        Assert.Equal(healthBefore, scenario.Target.GetCurrentHealth());
        Assert.Equal(attackBefore, scenario.Target.GetCurrentAttack());
        Assert.Equal(sizeBefore, scenario.Target.GetCurrentSize());

        Assert.True(scenario.Target.ExpireTemporaryStatModifiers(
            scenario.Game.GetTurnCount));
        Assert.Equal(1, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void PositiveDefenseModifierAppliedAfterShatterArmorRaisesDefense()
    {
        Scenario scenario = ReadyScenario("shatter-armor-effect");
        PlayAndResolve(scenario);
        Assert.Equal(0, scenario.Target.GetCurrentDefense());

        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            2,
            scenario.Game.GetTurnCount,
            TemporaryStatModifierDuration.EndOfTurn,
            scenario.Game.GetTurnCount));

        Assert.Equal(2, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void ShatterArmorRejectsDeadTargetBeforePayment()
    {
        Scenario scenario = ReadyScenario("shatter-armor-effect");
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(
            -scenario.Target.GetCurrentHealth(),
            false));
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));

        Assert.Equal(0, scenario.Target.GetCurrentHealth());
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void ShatterArmorDoesNothingIfTargetBecomesDeadBeforeResolution()
    {
        Scenario scenario = ReadyScenario("shatter-armor-effect");
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(
            -scenario.Target.GetCurrentHealth(),
            false));

        ResolvePlayed(scenario);

        Assert.Equal(0, scenario.Target.GetCurrentHealth());
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void ThickSkullRemovesNegativeAttackDefenseAndSizeModifiersThisTurn()
    {
        Scenario scenario = ReadyScenario("thick-skull-effect");
        int turn = scenario.Game.GetTurnCount;
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Attack, -1, turn,
            TemporaryStatModifierDuration.EndOfTurn, turn + 1));
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense, -1, turn,
            TemporaryStatModifierDuration.EndOfTurn, turn + 1));
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Size, -1, turn,
            TemporaryStatModifierDuration.EndOfTurn, turn + 1));
        Assert.Equal(2, scenario.Target.GetCurrentAttack());
        Assert.Equal(1, scenario.Target.GetCurrentDefense());
        Assert.Equal(1, scenario.Target.GetCurrentSize());

        PlayAndResolve(scenario);

        Assert.Equal(3, scenario.Target.GetCurrentAttack());
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
        Assert.Equal(2, scenario.Target.GetCurrentSize());
    }

    [Fact]
    public void ThickSkullRemovesMultipleNegativeAddsAndNegativeSetButKeepsPositiveModifiers()
    {
        Scenario scenario = ReadyScenario("thick-skull-effect");
        int turn = scenario.Game.GetTurnCount;
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense, 2, turn,
            TemporaryStatModifierDuration.EndOfTurn, turn + 1));
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense, -1, turn,
            TemporaryStatModifierDuration.EndOfTurn, turn + 1));
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense, -1, turn,
            TemporaryStatModifierDuration.EndOfTurn, turn + 1));
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense, 0, turn,
            TemporaryStatModifierDuration.EndOfTurn, turn + 1,
            TemporaryStatModifierOperation.Set));
        Assert.Equal(0, scenario.Target.GetCurrentDefense());

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void ThickSkullPreservesPositiveSetModifier()
    {
        Scenario scenario = ReadyScenario("thick-skull-effect");
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            3,
            scenario.Game.GetTurnCount,
            TemporaryStatModifierDuration.EndOfTurn,
            scenario.Game.GetTurnCount + 1,
            TemporaryStatModifierOperation.Set));

        PlayAndResolve(scenario);

        Assert.Equal(3, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void ThickSkullPreservesSetModifierThatDoesNotChangeStat()
    {
        Scenario scenario = ReadyScenario("thick-skull-effect");
        int turn = scenario.Game.GetTurnCount;
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            2,
            turn,
            TemporaryStatModifierDuration.EndOfTurn,
            turn + 1,
            TemporaryStatModifierOperation.Set));

        PlayAndResolve(scenario);

        Assert.True(scenario.Target.ModifyCurrentDefense(-1, true));
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void ThickSkullLeavesOtherDinosaurModifiersUnchanged()
    {
        Scenario scenario = ReadyScenario("thick-skull-effect");
        CardInstance other = CreateDinosaur(172001);
        Assert.True(scenario.Game.Board.AddCardToBoard(
            scenario.Active,
            other,
            BiomeType.Tundra));
        Assert.True(other.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            -1,
            scenario.Game.GetTurnCount,
            TemporaryStatModifierDuration.EndOfTurn,
            scenario.Game.GetTurnCount + 1));

        PlayAndResolve(scenario);

        Assert.Equal(1, other.GetCurrentDefense());
    }

    [Fact]
    public void ThickSkullPreservesArmorDamageHealthChangesAndKeywordModifiers()
    {
        Scenario scenario = ReadyScenario("thick-skull-effect");
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-1, false));
        Assert.True(scenario.Target.AddTemporaryKeywordModifier(
            Keywords.Haste.Name,
            1,
            scenario.Game.GetTurnCount,
            TemporaryStatModifierDuration.EndOfTurn,
            scenario.Game.GetTurnCount + 1));
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            -1,
            scenario.Game.GetTurnCount,
            TemporaryStatModifierDuration.EndOfTurn,
            scenario.Game.GetTurnCount + 1));

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentHealth());
        Assert.Equal(1, scenario.Target.GetCurrentDefense());
        Assert.True(scenario.Target.HasKeyword(Keywords.Haste.Name));
    }

    [Fact]
    public void NegativeModifierAppliedAfterThickSkullRemainsActive()
    {
        Scenario scenario = ReadyScenario("thick-skull-effect");
        PlayAndResolve(scenario);

        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            -1,
            scenario.Game.GetTurnCount,
            TemporaryStatModifierDuration.EndOfTurn,
            scenario.Game.GetTurnCount));

        Assert.Equal(1, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void ThickSkullRejectsDeadTargetBeforePayment()
    {
        Scenario scenario = ReadyScenario("thick-skull-effect");
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            -1,
            scenario.Game.GetTurnCount,
            TemporaryStatModifierDuration.EndOfTurn,
            scenario.Game.GetTurnCount + 1));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(
            -scenario.Target.GetCurrentHealth(),
            false));
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));

        Assert.Equal(1, scenario.Target.GetCurrentDefense());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void ThickSkullDoesNothingIfTargetBecomesDeadBeforeResolution()
    {
        Scenario scenario = ReadyScenario("thick-skull-effect");
        Assert.True(scenario.Target.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            -1,
            scenario.Game.GetTurnCount,
            TemporaryStatModifierDuration.EndOfTurn,
            scenario.Game.GetTurnCount + 1));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(
            -scenario.Target.GetCurrentHealth(),
            false));

        ResolvePlayed(scenario);

        Assert.Equal(0, scenario.Target.GetCurrentHealth());
        Assert.Equal(1, scenario.Target.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void ArmorDamageReducesDefenseWithoutReducingHealthAndClampsAtZero()
    {
        CardInstance card = CreateDinosaur(172002);
        int healthBefore = card.GetCurrentHealth();

        Assert.True(card.ApplyArmorDamage(1));
        Assert.Equal(1, card.GetCurrentDefense());
        Assert.Equal(healthBefore, card.GetCurrentHealth());

        Assert.True(card.ApplyArmorDamage(100));
        Assert.Equal(0, card.GetCurrentDefense());
        Assert.Equal(healthBefore, card.GetCurrentHealth());
    }

    [Fact]
    public void RepairRemovesArmorDamageWithoutRemovingTemporaryDefenseModifiers()
    {
        CardInstance positive = CreateDinosaur(172003);
        CardInstance negative = CreateDinosaur(172004);
        Assert.True(positive.AddTemporaryStatModifier(
            TemporaryStat.Defense, 1, 0,
            TemporaryStatModifierDuration.EndOfTurn, 1));
        Assert.True(negative.AddTemporaryStatModifier(
            TemporaryStat.Defense, -1, 0,
            TemporaryStatModifierDuration.EndOfTurn, 1));
        Assert.True(positive.ApplyArmorDamage(2));
        Assert.True(negative.ApplyArmorDamage(1));
        Assert.Equal(1, positive.GetCurrentDefense());
        Assert.Equal(0, negative.GetCurrentDefense());

        Assert.True(positive.RepairArmor(1));
        Assert.True(negative.RepairArmor(1));

        Assert.Equal(2, positive.GetCurrentDefense());
        Assert.Equal(1, negative.GetCurrentDefense());
    }

    [Fact]
    public void LeavingAndReturningToPlayClearsArmorDamage()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        CardInstance card = CreateDinosaur(172005);
        Assert.True(board.AddCardToBoard(player, card, BiomeType.Tundra));
        Assert.True(card.ApplyArmorDamage(2));
        Assert.Equal(0, card.GetCurrentDefense());

        Assert.True(board.SendCardToTarpits(card));
        Assert.True(board.AddCardToBoard(player, card, BiomeType.Tundra));

        Assert.Equal(2, card.GetCurrentDefense());
    }

    private static Scenario ReadyScenario(string abilityKey)
    {
        PlayerState first = new PlayerState(CreateDeck(173000));
        PlayerState second = new PlayerState(CreateDeck(174000));
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        CardInstance target = CreateDinosaur(172100);
        Assert.True(game.Board.AddCardToBoard(
            active,
            target,
            BiomeType.Tundra));

        CardInstance instant = CreateInstant(172101, abilityKey);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(10));
        Assert.True(game.OpenResponseWindow(active));

        return new Scenario(game, active, opponent, target, instant);
    }

    private static void PlayAndResolve(Scenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        ResolvePlayed(scenario);
    }

    private static void ResolvePlayed(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static CardInstance CreateInstant(long instanceID, string abilityKey)
    {
        EffectCardData data = new EffectCardData(
            abilityKey,
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { abilityKey }
        };
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateDinosaur(long instanceID)
    {
        DinoCardData data = new DinoCardData(
            "Temporary Stat Test Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            2,
            -1,
            "temporary-stat-test-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());
        return new CardInstance(data, instanceID);
    }

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstInstanceID + index)));
        }
        return deck;
    }

    private sealed record Scenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Target,
        CardInstance Instant);
}
