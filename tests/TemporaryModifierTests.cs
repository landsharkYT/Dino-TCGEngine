using Xunit;

public sealed class TemporaryModifierTests
{
    [Fact]
    public void TemporaryModifierAppliesToCorrectStat()
    {
        CardInstance card = CreateDinosaur(95000);

        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, 0, TemporaryStatModifierDuration.EndOfTurn, 0));
        Assert.Equal(3, card.GetCurrentSize());
        Assert.Equal(3, card.GetCurrentAttack());
        Assert.Equal(2, card.GetCurrentDefense());
    }

    [Fact]
    public void TemporaryModifierDoesNotChangeBaseStat()
    {
        CardInstance card = CreateDinosaur(95001);

        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 2, 0, TemporaryStatModifierDuration.EndOfTurn, 0));
        Assert.True(card.ModifyCurrentSize(1));
        Assert.Equal(5, card.GetCurrentSize());

        Assert.True(card.ExpireTemporaryStatModifiers(0));
        Assert.Equal(3, card.GetCurrentSize());
    }

    [Fact]
    public void TemporaryModifiersStack()
    {
        CardInstance card = CreateDinosaur(95002);

        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, 0, TemporaryStatModifierDuration.EndOfTurn, 2));
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 2, 0, TemporaryStatModifierDuration.EndOfTurn, 2));

        Assert.Equal(5, card.GetCurrentSize());
    }

    [Fact]
    public void TemporaryPositiveAndNegativeModifiersCombine()
    {
        CardInstance card = CreateDinosaur(95003);

        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 3, 0, TemporaryStatModifierDuration.EndOfTurn, 2));
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, -1, 0, TemporaryStatModifierDuration.EndOfTurn, 2));

        Assert.Equal(4, card.GetCurrentSize());
    }

    [Fact]
    public void TemporarySizeCannotFallBelowOne()
    {
        CardInstance card = CreateDinosaur(95004);

        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, -10, 0, TemporaryStatModifierDuration.EndOfTurn, 2));

        Assert.Equal(1, card.GetCurrentSize());
    }

    [Fact]
    public void TemporaryAttackCannotFallBelowZero()
    {
        CardInstance card = CreateDinosaur(95005);

        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Attack, -10, 0, TemporaryStatModifierDuration.EndOfTurn, 2));

        Assert.Equal(0, card.GetCurrentAttack());
    }

    [Fact]
    public void TemporaryDefenseCannotFallBelowZero()
    {
        CardInstance card = CreateDinosaur(95006);

        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Defense, -10, 0, TemporaryStatModifierDuration.EndOfTurn, 2));

        Assert.Equal(0, card.GetCurrentDefense());
    }

    [Fact]
    public void TemporarySetCanSetDefenseToZeroWhileAddZeroIsRejected()
    {
        CardInstance card = CreateDinosaur(95030);

        Assert.True(card.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            0,
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0,
            TemporaryStatModifierOperation.Set));
        Assert.Equal(0, card.GetCurrentDefense());

        Assert.False(card.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            0,
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0,
            TemporaryStatModifierOperation.Add));
        Assert.Equal(0, card.GetCurrentDefense());
    }

    [Fact]
    public void TemporaryModifiersApplyInInsertionOrderAroundSet()
    {
        CardInstance addThenSet = CreateDinosaur(95031);
        CardInstance setThenAdd = CreateDinosaur(95032);

        Assert.True(addThenSet.AddTemporaryStatModifier(
            TemporaryStat.Defense, 2, 0, TemporaryStatModifierDuration.EndOfTurn, 0));
        Assert.True(addThenSet.AddTemporaryStatModifier(
            TemporaryStat.Defense, 0, 0, TemporaryStatModifierDuration.EndOfTurn, 0,
            TemporaryStatModifierOperation.Set));
        Assert.Equal(0, addThenSet.GetCurrentDefense());

        Assert.True(setThenAdd.AddTemporaryStatModifier(
            TemporaryStat.Defense, 0, 0, TemporaryStatModifierDuration.EndOfTurn, 0,
            TemporaryStatModifierOperation.Set));
        Assert.True(setThenAdd.AddTemporaryStatModifier(
            TemporaryStat.Defense, 2, 0, TemporaryStatModifierDuration.EndOfTurn, 0));
        Assert.Equal(2, setThenAdd.GetCurrentDefense());
    }

    [Fact]
    public void SetModifiersRespectStatMinimums()
    {
        CardInstance card = CreateDinosaur(95033);

        Assert.True(card.AddTemporaryStatModifier(
            TemporaryStat.Attack, -5, 0, TemporaryStatModifierDuration.EndOfTurn, 0,
            TemporaryStatModifierOperation.Set));
        Assert.True(card.AddTemporaryStatModifier(
            TemporaryStat.Defense, -5, 0, TemporaryStatModifierDuration.EndOfTurn, 0,
            TemporaryStatModifierOperation.Set));
        Assert.True(card.AddTemporaryStatModifier(
            TemporaryStat.Size, 0, 0, TemporaryStatModifierDuration.EndOfTurn, 0,
            TemporaryStatModifierOperation.Set));

        Assert.Equal(0, card.GetCurrentAttack());
        Assert.Equal(0, card.GetCurrentDefense());
        Assert.Equal(1, card.GetCurrentSize());
    }

    [Fact]
    public void ExpiringSetRestoresLastingStatValueUnderneathIt()
    {
        CardInstance card = CreateDinosaur(95034);
        Assert.True(card.ModifyCurrentDefense(1, true));
        Assert.Equal(3, card.GetCurrentDefense());

        Assert.True(card.AddTemporaryStatModifier(
            TemporaryStat.Defense,
            0,
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0,
            TemporaryStatModifierOperation.Set));
        Assert.Equal(0, card.GetCurrentDefense());

        Assert.True(card.ExpireTemporaryStatModifiers(0));
        Assert.Equal(3, card.GetCurrentDefense());
    }

    [Fact]
    public void TemporaryDefenseModifierAppliesBeforeArmorDamage()
    {
        CardInstance card = CreateDinosaur(95007);

        Assert.True(card.ApplyArmorDamage(1));
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Defense, 2, 0, TemporaryStatModifierDuration.EndOfTurn, 2));

        Assert.Equal(3, card.GetCurrentDefense());
    }

    [Fact]
    public void NonDinosaurRejectsTemporaryStatModifier()
    {
        CardInstance card = new CardInstance(
            new EffectCardData(
                "Temporary Effect",
                TestCardIDs.FromInt(95008),
                1,
                -1,
                CardType.Instant),
            95008);

        Assert.False(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, 0, TemporaryStatModifierDuration.EndOfTurn, 1));
    }

    [Fact]
    public void ZeroAmountTemporaryModifierIsRejected()
    {
        CardInstance card = CreateDinosaur(95009);

        Assert.False(card.AddTemporaryStatModifier(TemporaryStat.Size, 0, 0, TemporaryStatModifierDuration.EndOfTurn, 1));
        Assert.Equal(2, card.GetCurrentSize());
    }

    [Fact]
    public void InvalidTemporaryModifierTurnRangeIsRejected()
    {
        CardInstance card = CreateDinosaur(95010);

        Assert.False(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, -1, TemporaryStatModifierDuration.EndOfTurn, 1));
        Assert.False(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, 2, TemporaryStatModifierDuration.EndOfTurn, 1));
        Assert.Equal(2, card.GetCurrentSize());
    }

    [Fact]
    public void ModifierExpiresOnItsExpirationTurn()
    {
        CardInstance card = CreateDinosaur(95011);
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, 1, TemporaryStatModifierDuration.EndOfTurn, 3));

        Assert.Equal(3, card.GetCurrentSize());
        Assert.True(card.ExpireTemporaryStatModifiers(2));
        Assert.Equal(3, card.GetCurrentSize());
        Assert.True(card.ExpireTemporaryStatModifiers(3));
        Assert.Equal(2, card.GetCurrentSize());
    }

    [Fact]
    public void ModifierWithFutureExpirationRemainsActive()
    {
        CardInstance card = CreateDinosaur(95012);
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, 1, TemporaryStatModifierDuration.EndOfTurn, 5));

        Assert.True(card.ExpireTemporaryStatModifiers(4));
        Assert.Equal(3, card.GetCurrentSize());
    }

    [Fact]
    public void ModifierPastItsExpirationIsRemoved()
    {
        CardInstance card = CreateDinosaur(95013);
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, 1, TemporaryStatModifierDuration.EndOfTurn, 2));

        Assert.True(card.ExpireTemporaryStatModifiers(3));
        Assert.Equal(2, card.GetCurrentSize());
    }

    [Fact]
    public void ExpirationCanBeAppliedMoreThanOnce()
    {
        CardInstance card = CreateDinosaur(95014);
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, 1, TemporaryStatModifierDuration.EndOfTurn, 2));

        Assert.True(card.ExpireTemporaryStatModifiers(2));
        Assert.True(card.ExpireTemporaryStatModifiers(2));
        Assert.Equal(2, card.GetCurrentSize());
    }

    [Fact]
    public void ExpirationWithInvalidTurnIsRejected()
    {
        CardInstance card = CreateDinosaur(95015);
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 1, 0, TemporaryStatModifierDuration.EndOfTurn, 2));

        Assert.False(card.ExpireTemporaryStatModifiers(-1));
        Assert.Equal(3, card.GetCurrentSize());
    }

    [Fact]
    public void LeavingPlayClearsTemporaryModifiers()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        CardInstance tarpitsCard = CreateDinosaur(95016);
        CardInstance exileCard = CreateDinosaur(95017);

        Assert.True(board.AddCardToBoard(player, tarpitsCard, BiomeType.Tundra));
        Assert.True(board.AddCardToBoard(player, exileCard, BiomeType.Tundra));
        Assert.True(tarpitsCard.AddTemporaryStatModifier(TemporaryStat.Size, 2, 0, TemporaryStatModifierDuration.EndOfTurn, 5));
        Assert.True(exileCard.AddTemporaryStatModifier(TemporaryStat.Size, 2, 0, TemporaryStatModifierDuration.EndOfTurn, 5));

        Assert.True(board.SendCardToTarpits(tarpitsCard));
        Assert.True(board.RemoveCardFromBoard(exileCard));
        Assert.True(exileCard.SendToExile());

        Assert.Equal(2, tarpitsCard.GetCurrentSize());
        Assert.Equal(2, exileCard.GetCurrentSize());
    }

    [Fact]
    public void ReturningToPlayDoesNotRestoreClearedModifiers()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        CardInstance card = CreateDinosaur(95018);

        Assert.True(board.AddCardToBoard(player, card, BiomeType.Tundra));
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 2, 0, TemporaryStatModifierDuration.EndOfTurn, 5));
        Assert.Equal(4, card.GetCurrentSize());
        Assert.True(board.SendCardToTarpits(card));
        Assert.True(board.AddCardToBoard(player, card, BiomeType.Tundra));

        Assert.Equal(2, card.GetCurrentSize());
    }

    [Fact]
    public void BoardExpirationCoversBothPlayers()
    {
        BoardState board = new BoardState();
        PlayerState first = new PlayerState(new Deck());
        PlayerState second = new PlayerState(new Deck());
        CardInstance firstCard = CreateDinosaur(95019);
        CardInstance secondCard = CreateDinosaur(95020);

        Assert.True(board.AddCardToBoard(first, firstCard, BiomeType.Tundra));
        Assert.True(board.AddCardToBoard(second, secondCard, BiomeType.Tundra));
        Assert.True(firstCard.AddTemporaryStatModifier(TemporaryStat.Size, 1, 0, TemporaryStatModifierDuration.EndOfTurn, 1));
        Assert.True(secondCard.AddTemporaryStatModifier(TemporaryStat.Size, 1, 0, TemporaryStatModifierDuration.EndOfTurn, 1));

        Assert.True(board.ExpireTemporaryStatModifiers(1));
        Assert.Equal(2, firstCard.GetCurrentSize());
        Assert.Equal(2, secondCard.GetCurrentSize());
    }

    [Fact]
    public void BoardExpirationDoesNotChangeLastingStatValues()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        CardInstance card = CreateDinosaur(95021);

        Assert.True(board.AddCardToBoard(player, card, BiomeType.Tundra));
        Assert.True(card.ModifyCurrentSize(1));
        Assert.True(card.AddTemporaryStatModifier(TemporaryStat.Size, 2, 0, TemporaryStatModifierDuration.EndOfTurn, 1));
        Assert.Equal(5, card.GetCurrentSize());

        Assert.True(board.ExpireTemporaryStatModifiers(1));
        Assert.Equal(3, card.GetCurrentSize());
    }

    [Fact]
    public void GameCleanupExpiresModifiers()
    {
        GameCleanupFixture fixture = CreateCleanupFixture();
        Assert.True(fixture.Card.AddTemporaryStatModifier(
            TemporaryStat.Size,
            2,
            fixture.Game.GetTurnCount, TemporaryStatModifierDuration.EndOfTurn,
            fixture.Game.GetTurnCount));

        AdvanceToCleanup(fixture.Game);
        Assert.Equal(4, fixture.Card.GetCurrentSize());
        Assert.True(fixture.Game.AdvancePhase());

        Assert.Equal(2, fixture.Card.GetCurrentSize());
    }

    [Fact]
    public void CleanupDoesNotExpireModifiersBeforeTheEndOfTurn()
    {
        GameCleanupFixture fixture = CreateCleanupFixture();
        Assert.True(fixture.Card.AddTemporaryStatModifier(
            TemporaryStat.Size,
            2,
            fixture.Game.GetTurnCount, TemporaryStatModifierDuration.EndOfTurn,
            fixture.Game.GetTurnCount));

        AdvanceToCleanup(fixture.Game);

        Assert.Equal(GameInstance.GamePhases.Cleanup, fixture.Game.GetCurrentPhase);
        Assert.Equal(4, fixture.Card.GetCurrentSize());
    }

    [Fact]
    public void CleanupBlockedByHandLimitDoesNotExpireModifiers()
    {
        GameCleanupFixture fixture = CreateCleanupFixture();
        Assert.True(fixture.Card.AddTemporaryStatModifier(
            TemporaryStat.Size,
            2,
            fixture.Game.GetTurnCount, TemporaryStatModifierDuration.EndOfTurn,
            fixture.Game.GetTurnCount));
        AddCardsToHand(fixture.Active, 3, 95100);

        AdvanceToCleanup(fixture.Game);
        Assert.False(fixture.Game.AdvancePhase());
        Assert.Equal(4, fixture.Card.GetCurrentSize());

        CardInstance discarded = fixture.Active.Hand.Pop();
        Assert.True(discarded.SendToTarpits());
        Assert.True(fixture.Active.AddCardToTarpits(discarded));
        Assert.True(fixture.Game.AdvancePhase());
        Assert.Equal(2, fixture.Card.GetCurrentSize());
    }

    [Fact]
    public void EmptyBoardCanExpireModifiers()
    {
        Assert.True(new BoardState().ExpireTemporaryStatModifiers(1));
    }

    [Fact]
    public void ShrinkBackUsesTemporarySizePenalty()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "shrink-back-effect",
            targetSize: 4);

        PlayAndResolve(scenario);

        Assert.Equal(2, scenario.Target.GetCurrentSize());
    }

    [Fact]
    public void ThreatDisplayUsesTemporarySizeBonus()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect",
            targetSize: 2);

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentSize());
    }

    [Fact]
    public void ShrinkBackAndThreatDisplayUseSameGenericEffectType()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance target = CreateDinosaur(95022);

        Assert.True(factory.TryCreate(
            CreateTemporaryInstant(95023, "shrink-back-effect"),
            controller,
            target,
            out InstantEffect? shrink));
        Assert.True(factory.TryCreate(
            CreateTemporaryInstant(95024, "threat-display-effect"),
            controller,
            target,
            out InstantEffect? threat));
        Assert.IsType<TemporaryStatModifierInstantEffect>(shrink);
        Assert.IsType<TemporaryStatModifierInstantEffect>(threat);
    }

    [Fact]
    public void TemporarySizeModifierIsNotAppliedBeforeInstantResolution()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect");

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.Equal(2, scenario.Target.GetCurrentSize());

        ResolveAfterPlay(scenario);
        Assert.Equal(4, scenario.Target.GetCurrentSize());
    }

    [Fact]
    public void ShrinkBackExpiresAtCleanup()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "shrink-back-effect",
            targetSize: 4);
        PlayAndResolve(scenario);
        Assert.Equal(2, scenario.Target.GetCurrentSize());

        AdvanceToCleanup(scenario.Game);
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(4, scenario.Target.GetCurrentSize());
    }

    [Fact]
    public void ThreatDisplayExpiresAtCleanup()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect");
        PlayAndResolve(scenario);
        Assert.Equal(4, scenario.Target.GetCurrentSize());

        AdvanceToCleanup(scenario.Game);
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(2, scenario.Target.GetCurrentSize());
    }

    [Fact]
    public void MultipleSizeInstantsStackUntilCleanup()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect",
            activeBiomass: 4);
        CardInstance second = CreateTemporaryInstant(95025, "threat-display-effect");
        Assert.True(second.SendToHand() && scenario.Active.Hand.Push(second));

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            second,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        Assert.Equal(6, scenario.Target.GetCurrentSize());
    }

    [Fact]
    public void SizeInstantsDoNotChangePrintedOrLastingSize()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect");
        Assert.True(scenario.Target.ModifyCurrentSize(1));
        Assert.Equal(3, scenario.Target.GetCurrentSize());

        PlayAndResolve(scenario);
        Assert.Equal(5, scenario.Target.GetCurrentSize());

        AdvanceToCleanup(scenario.Game);
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(3, scenario.Target.GetCurrentSize());
    }

    [Fact]
    public void ShrinkBackRejectsIllegalTargetBeforePayment()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "shrink-back-effect");
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        AssertRejected(scenario);
    }

    [Fact]
    public void ThreatDisplayRejectsIllegalTargetBeforePayment()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect");
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        AssertRejected(scenario);
    }

    [Fact]
    public void TemporaryStatInstantRejectsEnemyCamoTarget()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect",
            targetOpponent: true,
            targetKeywords: new[] { Keywords.Camo });

        AssertRejected(scenario);
    }

    [Fact]
    public void TemporaryStatInstantAllowsFriendlyCamoTarget()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect",
            targetKeywords: new[] { Keywords.Camo });

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentSize());
    }

    [Fact]
    public void TemporaryStatInstantDoesNothingIfTargetBecomesIllegalBeforeResolution()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect",
            targetOpponent: true);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.Equal(2, scenario.Target.GetCurrentSize());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void TemporaryStatInstantDoesNothingIfTargetLeavesPlayBeforeResolution()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect");
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void TemporaryStatInstantStillMovesToTarpitsWhenTargetBecomesIllegal()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect",
            targetOpponent: true);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public async Task ConcurrentResolutionAppliesTemporaryModifierAtMostOnce()
    {
        TemporaryInstantScenario scenario = ReadyTemporaryScenario(
            "threat-display-effect");
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        bool[] passes = await Task.WhenAll(
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)),
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)));

        Assert.True(passes.Count(result => result) <= 1);
        Assert.Equal(4, scenario.Target.GetCurrentSize());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    private static void AssertRejected(TemporaryInstantScenario scenario)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    private static void PlayAndResolve(TemporaryInstantScenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        ResolveAfterPlay(scenario);
    }

    private static void ResolveAfterPlay(TemporaryInstantScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static TemporaryInstantScenario ReadyTemporaryScenario(
        string abilityKey,
        bool targetOpponent = false,
        int targetSize = 2,
        int activeBiomass = 2,
        KeywordType[]? targetKeywords = null,
        bool openResponse = true)
    {
        GameInstance game = CreateStartedGame(
            out PlayerState active,
            out PlayerState opponent);
        AdvanceToMain(game);
        PlayerState targetController = targetOpponent ? opponent : active;
        CardInstance target = CreateDinosaur(
            96001,
            size: targetSize,
            targetKeywords: targetKeywords);
        Assert.True(game.Board.AddCardToBoard(
            targetController,
            target,
            BiomeType.Tundra));

        CardInstance instant = CreateTemporaryInstant(96002, abilityKey);
        Assert.True(instant.SendToHand() && active.Hand.Push(instant));
        if (activeBiomass > 0)
        {
            Assert.True(active.AddBiomass(activeBiomass));
        }
        if (openResponse)
        {
            Assert.True(game.OpenResponseWindow(active));
        }

        return new TemporaryInstantScenario(
            game,
            active,
            opponent,
            target,
            instant);
    }

    private static GameCleanupFixture CreateCleanupFixture()
    {
        GameInstance game = CreateStartedGame(
            out PlayerState active,
            out _);
        AdvanceToMain(game);
        CardInstance card = CreateDinosaur(96010);
        Assert.True(game.Board.AddCardToBoard(active, card, BiomeType.Tundra));
        return new GameCleanupFixture(game, active, card);
    }

    private static void AdvanceToCleanup(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        PlayerState active = game.GetActivePlayer()!;
        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance>()));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
    }

    private static void AddCardsToHand(
        PlayerState player,
        int count,
        int firstInstanceID)
    {
        for (int index = 0; index < count; index++)
        {
            CardInstance card = CreateDinosaur(firstInstanceID + index);
            Assert.True(card.SendToHand() && player.Hand.Push(card));
        }
    }

    private static GameInstance CreateStartedGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        PlayerState first = new PlayerState(CreateDeck(97000));
        PlayerState second = new PlayerState(CreateDeck(98000));
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());

        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        active = game.GetActivePlayer()!;
        opponent = active == first ? second : first;
        return game;
    }

    private static void AdvanceToMain(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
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

    private static CardInstance CreateTemporaryInstant(
        long instanceID,
        string abilityKey)
    {
        EffectCardData data = new EffectCardData(
            "Temporary Stat Instant",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { abilityKey }
        };
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        int size = 2,
        KeywordType[]? targetKeywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Temporary Modifier Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            size,
            -1,
            "temporary-modifier-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            targetKeywords?.ToList() ?? new List<KeywordType>());
        return new CardInstance(data, instanceID);
    }

    private sealed record TemporaryInstantScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Target,
        CardInstance Instant);

    private sealed record GameCleanupFixture(
        GameInstance Game,
        PlayerState Active,
        CardInstance Card);
}
