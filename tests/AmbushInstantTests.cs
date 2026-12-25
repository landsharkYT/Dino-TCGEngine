using Xunit;

public sealed class AmbushInstantTests
{
    [Fact]
    public void AmbushMappingCreatesEffectAndRequiresTarget()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateInstant(160001);
        CardInstance target = CreateDinosaur(160002);

        Assert.True(factory.TryCreate(
            instant,
            controller,
            target,
            out InstantEffect? effect));
        Assert.IsType<AmbushInstantEffect>(effect);
        Assert.False(factory.TryCreate(
            instant,
            controller,
            null,
            out InstantEffect? missingTargetEffect));
        Assert.Null(missingTargetEffect);
    }

    [Theory]
    [InlineData(BiomeType.Plains)]
    [InlineData(BiomeType.Wetlands)]
    public void FriendlyDinosaurInEligibleBiomeAllowsAmbush(BiomeType biome)
    {
        AmbushScenario scenario = ReadyScenario(biome);

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            scenario.Instant,
            scenario.Target));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
    }

    [Theory]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Scorched_Earth)]
    public void UnsupportedBiomeRejectsAmbushBeforePayment(BiomeType biome)
    {
        AmbushScenario scenario = ReadyScenario(biome, biome);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void NoneBiomeIsNotEligibleForAmbush()
    {
        PlayerState first = new PlayerState(CreateDeck(161000));
        PlayerState second = new PlayerState(CreateDeck(162000));
        GameInstance game = StartGameToMain(first, second);
        CardInstance instant = CreateInstant(160003);
        CardInstance target = CreateDinosaur(160004);
        AmbushInstantEffect effect = new AmbushInstantEffect(
            instant,
            first,
            target);

        Assert.Equal(BiomeType.None, target.GetCurrentBiome());
        Assert.False(effect.CanPlay(game));
    }

    [Theory]
    [InlineData(BiomeType.Plains, BiomeType.Wetlands)]
    [InlineData(BiomeType.Wetlands, BiomeType.Plains)]
    public void SupportInDifferentBiomeDoesNotEnableAmbush(
        BiomeType attackerBiome,
        BiomeType supportBiome)
    {
        AmbushScenario scenario = ReadyScenario(attackerBiome, supportBiome);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void OpponentSupportDoesNotEnableAmbush()
    {
        AmbushScenario scenario = ReadyScenario(
            BiomeType.Plains,
            BiomeType.Plains,
            supportControlledByCaster: false);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void AmbushRejectsTargetThatIsNotAttacking()
    {
        AmbushScenario scenario = ReadyScenario(BiomeType.Plains);
        Assert.True(scenario.Game.CombatState.Attackers.Remove(scenario.Target));

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void AmbushRejectsFriendlyAttacker()
    {
        AmbushScenario scenario = ReadyScenario(
            BiomeType.Plains,
            casterControlsAttacker: true);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void AmbushRejectsNonDinosaurTarget()
    {
        AmbushScenario scenario = ReadyScenario(BiomeType.Plains);
        CardInstance nonDinosaur = CreateInstant(160005);

        AssertRejected(scenario, nonDinosaur);
    }

    [Fact]
    public void AmbushRejectsDeadAttacker()
    {
        AmbushScenario scenario = ReadyScenario(BiomeType.Plains);
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(
            -scenario.Target.GetCurrentHealth(),
            false));
        Assert.Equal(0, scenario.Target.GetCurrentHealth());

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void AmbushRejectsAttackerThatLeftTheBoard()
    {
        AmbushScenario scenario = ReadyScenario(BiomeType.Plains);
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));

        int biomassBefore = scenario.Caster.GetCurrentBiomass();
        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Caster.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Caster.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void AmbushRejectsAnActiveCamoAttackerBeforePayment()
    {
        AmbushScenario scenario = ReadyScenario(BiomeType.Plains);
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));
        Assert.True(scenario.Target.IsCamoActive());

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void AmbushWorksDuringBlockerDeclaration()
    {
        AmbushScenario scenario = ReadyScenario(BiomeType.Plains);

        Assert.Equal(
            GameInstance.CombatStep.DeclareBlockers,
            scenario.Game.CombatState.Step);
        ResolveAmbush(scenario);

        AssertAmbushSuppressedKeywords(scenario.Target);
    }

    [Fact]
    public void AmbushWorksDuringDamageStep()
    {
        AmbushScenario scenario = ReadyScenario(BiomeType.Wetlands);
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.Equal(GameInstance.CombatStep.Damage, scenario.Game.CombatState.Step);

        ResolveAmbush(scenario);

        AssertAmbushSuppressedKeywords(scenario.Target);
    }

    [Fact]
    public void AmbushIsRejectedOutsideCombat()
    {
        PlayerState first = new PlayerState(CreateDeck(163000));
        PlayerState second = new PlayerState(CreateDeck(164000));
        GameInstance game = StartGameToMain(first, second);
        PlayerState active = game.GetActivePlayer()!;
        PlayerState other = active == first ? second : first;
        PlayerState caster = active;
        PlayerState attackerController = caster == first ? second : first;
        CardInstance target = CreateDinosaur(160006);
        CardInstance support = CreateDinosaur(160007);
        CardInstance instant = CreateInstant(160008);

        Assert.True(game.Board.AddCardToBoard(
            attackerController,
            target,
            BiomeType.Plains));
        Assert.True(game.Board.AddCardToBoard(caster, support, BiomeType.Plains));
        Assert.True(instant.SendToHand() && caster.Hand.Push(instant));
        Assert.True(caster.AddBiomass(3));
        game.CombatState.Attackers.Add(target);
        game.CombatState.Step = GameInstance.CombatStep.DeclareBlockers;
        Assert.True(game.OpenResponseWindow(caster));

        AssertRejected(new AmbushScenario(
            game,
            active,
            other,
            caster,
            attackerController,
            instant,
            target,
            support),
            target);
    }

    [Fact]
    public void AmbushIsRejectedAfterCombatEnds()
    {
        AmbushScenario scenario = ReadyScenario(BiomeType.Plains);

        Assert.True(scenario.Game.PassPriority(scenario.Caster));
        PlayerState secondPassPlayer =
            scenario.Caster == scenario.Active
                ? scenario.Other
                : scenario.Active;
        Assert.True(scenario.Game.PassPriority(secondPassPlayer));
        Assert.False(scenario.Game.IsResponseWindowOpen());

        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.ResolveCombat());
        Assert.Equal(GameInstance.CombatStep.None, scenario.Game.CombatState.Step);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Caster));

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void AmbushSuppressesApexAndCamoUntilTurnExpiration()
    {
        AmbushScenario scenario = ReadyScenario(
            BiomeType.Plains,
            targetKeywords: new[] { Keywords.Apex, Keywords.Camo });

        Assert.Contains(scenario.Target.GetPrintedKeywords(),
            keyword => keyword.Name.Equals(Keywords.Apex.Name, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(scenario.Target.GetPrintedKeywords(),
            keyword => keyword.Name.Equals(Keywords.Camo.Name, StringComparison.OrdinalIgnoreCase));

        ResolveAmbush(scenario);

        Assert.False(scenario.Target.HasKeyword(Keywords.Apex.Name));
        Assert.Equal(0, scenario.Target.GetKeywordLevel(Keywords.Apex.Name));
        Assert.False(scenario.Target.HasKeyword(Keywords.Camo.Name));
        Assert.Equal(0, scenario.Target.GetKeywordLevel(Keywords.Camo.Name));
        Assert.DoesNotContain(scenario.Target.GetCurrentKeywords(),
            keyword => keyword.Name.Equals(Keywords.Apex.Name, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(scenario.Target.GetCurrentKeywords(),
            keyword => keyword.Name.Equals(Keywords.Camo.Name, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(scenario.Target.GetPrintedKeywords(),
            keyword => keyword.Name.Equals(Keywords.Apex.Name, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(scenario.Target.GetPrintedKeywords(),
            keyword => keyword.Name.Equals(Keywords.Camo.Name, StringComparison.OrdinalIgnoreCase));

        Assert.True(scenario.Target.ExpireTemporaryKeywordModifiers(
            scenario.Game.GetTurnCount));

        Assert.True(scenario.Target.HasKeyword(Keywords.Apex.Name));
        Assert.True(scenario.Target.HasKeyword(Keywords.Camo.Name));
        Assert.Contains(scenario.Target.GetCurrentKeywords(),
            keyword => keyword.Name.Equals(Keywords.Apex.Name, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(scenario.Target.GetCurrentKeywords(),
            keyword => keyword.Name.Equals(Keywords.Camo.Name, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AmbushDoesNothingIfTargetIsIllegalAtResolution(bool removeFromBoard)
    {
        AmbushScenario scenario = ReadyScenario(
            BiomeType.Plains,
            targetKeywords: new[] { Keywords.Apex });
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            scenario.Instant,
            scenario.Target));

        if (removeFromBoard)
        {
            Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));
        }
        else
        {
            Assert.True(scenario.Game.CombatState.Attackers.Remove(scenario.Target));
        }

        ResolveAfterAmbushWasPlayed(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Target.HasKeyword(Keywords.Apex.Name));
    }

    [Fact]
    public void LosingSupportAfterCastDoesNotCancelAmbush()
    {
        AmbushScenario scenario = ReadyScenario(
            BiomeType.Wetlands,
            targetKeywords: new[] { Keywords.Apex });
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Support));

        ResolveAfterAmbushWasPlayed(scenario);

        Assert.False(scenario.Target.HasKeyword(Keywords.Apex.Name));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void TemporaryLevelZeroKeywordModifierSuppressesPrintedHaste()
    {
        CardInstance hasteDinosaur = CreateDinosaur(
            160009,
            keywords: new[] { Keywords.Haste });

        Assert.True(hasteDinosaur.HasKeyword(Keywords.Haste.Name));
        Assert.True(hasteDinosaur.AddTemporaryKeywordModifier(
            Keywords.Haste.Name,
            0,
            1,
            TemporaryStatModifierDuration.EndOfTurn,
            1));

        Assert.False(hasteDinosaur.HasKeyword(Keywords.Haste.Name));
        Assert.Equal(0, hasteDinosaur.GetKeywordLevel(Keywords.Haste.Name));
        Assert.DoesNotContain(hasteDinosaur.GetCurrentKeywords(),
            keyword => keyword.Name.Equals(Keywords.Haste.Name, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(hasteDinosaur.GetPrintedKeywords(),
            keyword => keyword.Name.Equals(Keywords.Haste.Name, StringComparison.OrdinalIgnoreCase));

        Assert.True(hasteDinosaur.ExpireTemporaryKeywordModifiers(1));

        Assert.True(hasteDinosaur.HasKeyword(Keywords.Haste.Name));
        Assert.Equal(1, hasteDinosaur.GetKeywordLevel(Keywords.Haste.Name));
        Assert.Contains(hasteDinosaur.GetCurrentKeywords(),
            keyword => keyword.Name.Equals(Keywords.Haste.Name, StringComparison.OrdinalIgnoreCase));
    }

    private static void AssertAmbushSuppressedKeywords(CardInstance target)
    {
        Assert.False(target.HasKeyword(Keywords.Apex.Name));
        Assert.Equal(0, target.GetKeywordLevel(Keywords.Apex.Name));
        Assert.False(target.HasKeyword(Keywords.Camo.Name));
        Assert.Equal(0, target.GetKeywordLevel(Keywords.Camo.Name));
    }

    private static void AssertRejected(
        AmbushScenario scenario,
        CardInstance target)
    {
        int biomassBefore = scenario.Caster.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            scenario.Instant,
            target));
        Assert.True(scenario.Caster.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Caster.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    private static void ResolveAmbush(AmbushScenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            scenario.Instant,
            scenario.Target));
        ResolveAfterAmbushWasPlayed(scenario);
    }

    private static void ResolveAfterAmbushWasPlayed(AmbushScenario scenario)
    {
        PlayerState firstToPass = scenario.Caster == scenario.Active
            ? scenario.Other
            : scenario.Active;
        Assert.True(scenario.Game.PassPriority(firstToPass));
        Assert.True(scenario.Game.PassPriority(scenario.Caster));
    }

    private static AmbushScenario ReadyScenario(
        BiomeType targetBiome,
        BiomeType? supportBiome = null,
        bool supportControlledByCaster = true,
        bool casterControlsAttacker = false,
        KeywordType[]? targetKeywords = null)
    {
        PlayerState first = new PlayerState(CreateDeck(165000));
        PlayerState second = new PlayerState(CreateDeck(166000));
        GameInstance game = StartGameToMain(first, second);
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Combat, game.GetCurrentPhase);

        PlayerState active = game.GetActivePlayer()!;
        PlayerState other = active == first ? second : first;
        PlayerState caster = casterControlsAttacker ? active : other;
        PlayerState targetController = casterControlsAttacker ? caster : active;
        PlayerState supportController = supportControlledByCaster ? caster : active;

        CardInstance target = CreateDinosaur(160010, targetKeywords);
        Assert.True(game.Board.AddCardToBoard(
            targetController,
            target,
            targetBiome));
        Assert.True(target.UntapCard());

        CardInstance support = CreateDinosaur(160011);
        Assert.True(game.Board.AddCardToBoard(
            supportController,
            support,
            supportBiome ?? targetBiome));

        CardInstance instant = CreateInstant(160012);
        Assert.True(instant.SendToHand() && caster.Hand.Push(instant));
        Assert.True(caster.AddBiomass(3));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { target }));
        Assert.Contains(target, game.CombatState.Attackers);
        Assert.True(game.OpenResponseWindow(caster));

        return new AmbushScenario(
            game,
            active,
            other,
            caster,
            targetController,
            instant,
            target,
            support);
    }

    private static GameInstance StartGameToMain(
        PlayerState first,
        PlayerState second)
    {
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        return game;
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        IEnumerable<KeywordType>? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Ambush Test Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            2,
            -1,
            "ambush-test-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateInstant(long instanceID)
    {
        EffectCardData data = new EffectCardData(
            "Ambush",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new[] { "ambush-effect" }
        };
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

    private sealed record AmbushScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Other,
        PlayerState Caster,
        PlayerState TargetController,
        CardInstance Instant,
        CardInstance Target,
        CardInstance Support);
}
