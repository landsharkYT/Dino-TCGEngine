using Xunit;

public sealed class IceAgeTests
{
    [Fact]
    public void IceAgePenalizesExistingNonEndothermsAcrossPlayersButNotEndotherms()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance normal = PlaceDinosaur(game, active, BiomeType.Plains);
        CardInstance opposing = PlaceDinosaur(game, opponent, BiomeType.Wetlands);
        CardInstance endotherm = PlaceDinosaur(game, active, BiomeType.Tundra, endotherm: true);

        PlayIceAge(game, active);

        Assert.Equal(2, normal.GetCurrentAttack());
        Assert.Equal(2, opposing.GetCurrentAttack());
        Assert.Equal(3, endotherm.GetCurrentAttack());
        Assert.Equal(2, game.Board.GetEffectiveAttack(normal));
        Assert.Equal(3, game.Board.GetEffectiveAttack(endotherm));
    }
    [Fact]
    public void IceAgeReplacementDestroysBothPlayersSwarmAdaptationsOnly()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance previous = CreatePhenomenon();
        PutInHand(active, previous);
        Assert.True(active.AddBiomass(1));
        Assert.True(game.PlayCard(active, previous, BiomeType.None));
        GameTestSetup.CloseEmptyResponseWindow(game);

        CardInstance activeHost = PlaceDinosaur(game, active, BiomeType.Plains);
        CardInstance opposingHost = PlaceDinosaur(game, opponent, BiomeType.Wetlands);
        CardInstance ordinary = AdaptationAbilityTestFixtures.Attach(game, active, activeHost);
        CardInstance activeSwarm = AttachSwarmAdaptation(game, active, activeHost);
        CardInstance opposingSwarm = AttachSwarmAdaptation(game, opponent, opposingHost);

        PlayIceAge(game, active);

        Assert.Contains(previous, active.Tarpits.GetCards());
        Assert.Contains(activeSwarm, active.Tarpits.GetCards());
        Assert.Contains(opposingSwarm, opponent.Tarpits.GetCards());
        Assert.DoesNotContain(activeSwarm, opponent.Tarpits.GetCards());
        Assert.DoesNotContain(opposingSwarm, active.Tarpits.GetCards());
        Assert.Equal(CardZones.Tarpits, activeSwarm.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, opposingSwarm.GetCurrentZoneName());
        Assert.Null(game.Board.GetController(activeSwarm));
        Assert.Null(game.Board.GetController(opposingSwarm));
        Assert.Same(ordinary, Assert.Single(activeHost.GetAttachedCards()));
        Assert.Empty(opposingHost.GetAttachedCards());
        Assert.Equal(CardZones.Attached, ordinary.GetCurrentZoneName());
        Assert.Same(active, game.Board.GetController(ordinary));
    }
    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 3)]
    public void DinosaurEnteringDuringIceAgeReceivesApplicableAttackModifier(bool endotherm, int expectedAttack)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        PlayIceAge(game, active);

        CardInstance entering = PlaceDinosaur(game, opponent, BiomeType.Plains, endotherm: endotherm);

        Assert.Equal(expectedAttack, entering.GetCurrentAttack());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReplacingOrDestroyingIceAgeRestoresAttack(bool replace)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance dinosaur = PlaceDinosaur(game, active, BiomeType.Plains);
        CardInstance iceAge = PlayIceAge(game, active);
        Assert.Equal(2, dinosaur.GetCurrentAttack());

        if (replace)
        {
            CardInstance replacement = CreatePhenomenon();
            PutInHand(active, replacement);
            Assert.True(active.AddBiomass(1));
            Assert.True(game.PlayCard(active, replacement, BiomeType.None));
            GameTestSetup.CloseEmptyResponseWindow(game);
            Assert.Same(replacement, game.Board.CurrentPhenomenon);
        }
        else
        {
            Assert.True(game.Board.DestroyCurrentPhenomenon());
        }

        Assert.Equal(3, dinosaur.GetCurrentAttack());
        Assert.Equal(CardZones.Tarpits, iceAge.GetCurrentZoneName());
        Assert.Contains(iceAge, active.Tarpits.GetCards());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AquaticAttackerCanAttackDuringIceAgeOnlyWithEndotherm(bool endotherm)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance attacker = PlaceDinosaur(game, active, BiomeType.Wetlands, aquatic: true, endotherm: endotherm);
        PlayIceAge(game, active);
        Assert.True(GameTestSetup.AdvanceToCombat(game));

        Assert.Equal(endotherm, game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.Equal(endotherm, attacker.IsTapped());
        Assert.Equal(endotherm, game.CombatState.Attackers.Contains(attacker));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AquaticBlockerCanBlockDuringIceAgeOnlyWithEndotherm(bool endotherm)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = PlaceDinosaur(game, active, BiomeType.Wetlands, aquatic: true, endotherm: true);
        CardInstance blocker = PlaceDinosaur(game, defender, BiomeType.Wetlands, aquatic: true, endotherm: endotherm);
        PlayIceAge(game, active);
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.Equal(endotherm, game.DeclareBlocker(defender, attacker, blocker));
        Assert.Equal(endotherm, game.CombatState.Blockers[attacker].Contains(blocker));
    }
    [Fact]
    public void ControllerWithTundraDinosaurCanRequestIceAgeBiomassBonus()
    {
        GameInstance game = CreateIceAgeGameWithTundraDinosaur(out PlayerState controller, out _);
        CardInstance biomassCard = AddBiomassRowCard(controller);

        Assert.True(game.Board.CanUsePhenomenonBiomassBonus(controller));
        Assert.True(game.TapBiomassCard(controller, biomassCard, usePhenomenonBiomassBonus: true));
        Assert.True(biomassCard.IsTapped());
        Assert.Equal(2, controller.GetCurrentBiomass());
    }
    [Fact]
    public void OtherBiomesDoNotQualifyForIceAgeBiomassBonus()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState controller, out _);
        PlaceDinosaur(game, controller, BiomeType.Plains);
        PlaceDinosaur(game, controller, BiomeType.Wetlands);
        PlaceDinosaur(game, controller, BiomeType.Scorched_Earth);
        PlayIceAge(game, controller);
        CardInstance biomassCard = AddBiomassRowCard(controller);

        Assert.False(game.Board.CanUsePhenomenonBiomassBonus(controller));
        Assert.False(game.TapBiomassCard(controller, biomassCard, usePhenomenonBiomassBonus: true));
        Assert.False(biomassCard.IsTapped());
        Assert.Equal(0, controller.GetCurrentBiomass());
        Assert.True(game.TapBiomassCard(controller, biomassCard));
        Assert.Equal(1, controller.GetCurrentBiomass());
    }
    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 3)]
    public void IceAgeAddsOneToNormalOrFaceUpDoubleBiomass(bool doubleBiomass, int expectedBiomass)
    {
        GameInstance game = CreateIceAgeGameWithTundraDinosaur(out PlayerState controller, out _);
        CardInstance biomassCard = AddBiomassRowCard(controller, doubleBiomass);

        Assert.True(game.TapBiomassCard(controller, biomassCard, usePhenomenonBiomassBonus: true));

        Assert.Equal(expectedBiomass, controller.GetCurrentBiomass());
    }
    [Fact]
    public void IceAgeBonusCanOnlyBeRequestedOncePerTurn()
    {
        GameInstance game = CreateIceAgeGameWithTundraDinosaur(out PlayerState controller, out _);
        CardInstance first = AddBiomassRowCard(controller);
        CardInstance second = AddBiomassRowCard(controller);

        Assert.True(game.TapBiomassCard(controller, first, usePhenomenonBiomassBonus: true));
        Assert.False(game.TapBiomassCard(controller, second, usePhenomenonBiomassBonus: true));
        Assert.False(second.IsTapped());
        Assert.Equal(2, controller.GetCurrentBiomass());
        Assert.True(game.TapBiomassCard(controller, second));
        Assert.Equal(3, controller.GetCurrentBiomass());
    }
    [Fact]
    public void IceAgeBonusReturnsOnControllersNextTurn()
    {
        GameInstance game = CreateIceAgeGameWithTundraDinosaur(out PlayerState controller, out PlayerState opponent);
        CardInstance biomassCard = AddBiomassRowCard(controller);
        Assert.True(game.TapBiomassCard(controller, biomassCard, usePhenomenonBiomassBonus: true));

        FinishTurn(game, controller);
        AdvanceToMain(game);
        FinishTurn(game, opponent);
        AdvanceToMain(game);

        Assert.Same(controller, game.GetActivePlayer());
        Assert.False(biomassCard.IsTapped());
        Assert.Equal(0, controller.GetCurrentBiomass());
        Assert.True(game.TapBiomassCard(controller, biomassCard, usePhenomenonBiomassBonus: true));
        Assert.Equal(2, controller.GetCurrentBiomass());
    }
    [Fact]
    public void OpponentCannotUseIceAgeOwnersBonusEvenWithTundraDinosaur()
    {
        GameInstance game = CreateIceAgeGameWithTundraDinosaur(out PlayerState controller, out PlayerState opponent);
        PlaceDinosaur(game, opponent, BiomeType.Tundra);
        CardInstance biomassCard = AddBiomassRowCard(opponent);
        Assert.True(game.OpenResponseWindow(opponent));

        Assert.False(game.Board.CanUsePhenomenonBiomassBonus(opponent));
        Assert.False(game.TapBiomassCard(opponent, biomassCard, usePhenomenonBiomassBonus: true));
        Assert.False(biomassCard.IsTapped());
        Assert.Equal(0, opponent.GetCurrentBiomass());
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(opponent, game.GetPriorityPlayer());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IceAgeBonusStopsAfterReplacementOrDestruction(bool replace)
    {
        GameInstance game = CreateIceAgeGameWithTundraDinosaur(out PlayerState controller, out _);
        CardInstance biomassCard = AddBiomassRowCard(controller);
        CardInstance iceAge = game.Board.CurrentPhenomenon;

        if (replace)
        {
            CardInstance replacement = CreatePhenomenon();
            PutInHand(controller, replacement);
            Assert.True(controller.AddBiomass(1));
            Assert.True(game.PlayCard(controller, replacement, BiomeType.None));
            GameTestSetup.CloseEmptyResponseWindow(game);
        }
        else
        {
            Assert.True(game.Board.DestroyCurrentPhenomenon());
        }

        int biomassBefore = controller.GetCurrentBiomass();
        Assert.Equal(CardZones.Tarpits, iceAge.GetCurrentZoneName());
        Assert.False(game.Board.CanUsePhenomenonBiomassBonus(controller));
        Assert.False(game.TapBiomassCard(controller, biomassCard, usePhenomenonBiomassBonus: true));
        Assert.False(biomassCard.IsTapped());
        Assert.Equal(biomassBefore, controller.GetCurrentBiomass());
    }
    private static GameInstance CreateIceAgeGameWithTundraDinosaur(out PlayerState controller, out PlayerState opponent)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out controller, out opponent);
        PlaceDinosaur(game, controller, BiomeType.Tundra);
        PlayIceAge(game, controller);
        return game;
    }
    private static CardInstance PlaceDinosaur(GameInstance game, PlayerState owner, BiomeType biome, bool aquatic = false, bool endotherm = false)
    {
        List<string> traits = new List<string>();
        if (aquatic)
        {
            traits.Add(Traits.Aquatic);
        }
        if (endotherm)
        {
            traits.Add(Traits.Endotherm);
        }
        CardInstance dinosaur = BeachedTestFixtures.Dinosaur(BeachedTestFixtures.NextInstanceId(), traits: traits, keywords: new[] { Keywords.Haste });
        Assert.True(game.Board.AddCardToBoard(owner, dinosaur, biome, game.GetTurnCount));
        Assert.False(dinosaur.IsTapped());
        return dinosaur;
    }
    private static CardInstance AttachSwarmAdaptation(GameInstance game, PlayerState owner, CardInstance host)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Swarm test Adaptation", TestCardIDs.FromInt((int)id), 1, -1, CardType.Adaptation)
        {
            Traits = new[] { Traits.Swarm }
        };
        CardInstance adaptation = new CardInstance(data, id);
        PutInHand(owner, adaptation);
        Assert.True(game.Board.AttachAdaptation(owner, host, adaptation));
        return adaptation;
    }
    private static CardInstance PlayIceAge(GameInstance game, PlayerState owner)
    {
        CardInstance iceAge = CreatePhenomenon(BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey);
        PutInHand(owner, iceAge);
        Assert.True(owner.AddBiomass(1));
        Assert.True(game.PlayCard(owner, iceAge, BiomeType.None));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Same(iceAge, game.Board.CurrentPhenomenon);
        return iceAge;
    }
    private static CardInstance CreatePhenomenon(string? abilityKey = null)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Ice Age test Phenomenon", TestCardIDs.FromInt((int)id), 1, -1, CardType.Phenomenon)
        {
            AbilityKeys = abilityKey == null
                ? new List<string>()
                : new List<string> { abilityKey }
        };
        return new CardInstance(data, id);
    }
    private static void PutInHand(PlayerState player, CardInstance card)
    {
        Assert.True(card.SendToHand());
        Assert.True(player.Hand.Push(card));
    }
    private static CardInstance AddBiomassRowCard(PlayerState player, bool doubleBiomass = false)
    {
        CardInstance card = BeachedTestFixtures.Dinosaur(BeachedTestFixtures.NextInstanceId(), keywords: doubleBiomass ? new[] { Keywords.DoubleBiomass } : Array.Empty<KeywordType>());
        if (doubleBiomass)
        {
            PutInHand(player, card);
            Assert.True(player.AddCardToBiomass(card));
            Assert.True(card.IsFaceUp());
        }
        else
        {
            Assert.True(player.Deck.Push(card));
            Assert.True(player.AddCardToBiomassFromDeck(card));
        }
        return card;
    }
    private static void AdvanceToMain(GameInstance game)
    {
        while (game.GetCurrentPhase != GameInstance.GamePhases.Main)
        {
            Assert.True(game.AdvancePhase());
        }
    }
    private static void FinishTurn(GameInstance game, PlayerState active)
    {
        Assert.Same(active, game.GetActivePlayer());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
    }
}
