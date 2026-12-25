using Xunit;

public sealed class LavaEruptionTests
{
    [Fact]
    public void ScorchedEarthDinosaursGoToTheirOwnersTarpitsEvenWithRegeneration()
    {
        BoardState board = new BoardState();
        PlayerState first = new PlayerState(new Deck());
        PlayerState second = new PlayerState(new Deck());
        CardInstance ordinary = AddDinosaur(board, first, BiomeType.Scorched_Earth);
        CardInstance regenerating = AddDinosaur(
            board,
            second,
            BiomeType.Scorched_Earth,
            keywords: new[] { Keywords.Regeneration });
        Assert.True(second.AddBiomass(2));

        Assert.True(board.AddPhenomenonToBoard(first, CreateLavaEruption()));

        AssertDestroyed(board, first, ordinary);
        AssertDestroyed(board, second, regenerating);
        Assert.Equal(2, second.GetCurrentBiomass());
    }

    [Theory]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Wetlands)]
    [InlineData(BiomeType.Plains)]
    public void OtherBiomesLoseExactlyFourHpIgnoringDefense(BiomeType biome)
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(
            board,
            controller,
            biome,
            maxHealth: 7,
            defense: 10);

        Assert.True(board.AddPhenomenonToBoard(controller, CreateLavaEruption()));

        Assert.Equal(3, dinosaur.GetCurrentHealth());
        Assert.Equal(10, dinosaur.GetCurrentDefense());
        Assert.True(board.IsCardInPlay(dinosaur));
    }

    [Fact]
    public void LethalDamageOutsideScorchedEarthUsesNormalBoardCleanup()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(
            board,
            controller,
            BiomeType.Tundra,
            maxHealth: 4,
            defense: 9);

        Assert.True(board.AddPhenomenonToBoard(controller, CreateLavaEruption()));

        AssertDestroyed(board, controller, dinosaur);
    }

    [Fact]
    public void LethalDamageOutsideScorchedEarthAllowsRegenerationForTwoBiomass()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(
            board,
            controller,
            BiomeType.Plains,
            maxHealth: 5,
            keywords: new[] { Keywords.Regeneration });
        Assert.True(dinosaur.UntapCard());
        Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-1, false));
        Assert.True(controller.AddBiomass(3));

        Assert.True(board.AddPhenomenonToBoard(controller, CreateLavaEruption()));

        Assert.True(board.IsCardInPlay(dinosaur));
        Assert.Same(controller, board.GetController(dinosaur));
        Assert.Equal(5, dinosaur.GetCurrentHealth());
        Assert.True(dinosaur.IsTapped());
        Assert.Equal(1, controller.GetCurrentBiomass());
        Assert.DoesNotContain(dinosaur, controller.Tarpits.GetCards());
    }

    [Fact]
    public void ScorchedEarthDestructionCleansUpAdaptationsAndControllerMappings()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState owner,
            out _);
        CardInstance dinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            owner,
            BiomeType.Scorched_Earth);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(
            game,
            owner,
            dinosaur,
            "alpha-effect");

        Assert.True(game.Board.AddPhenomenonToBoard(
            owner,
            CreateLavaEruption()));

        AssertDestroyed(game.Board, owner, dinosaur);
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Contains(adaptation, owner.Tarpits.GetCards());
        Assert.Null(game.Board.GetController(adaptation));
        Assert.DoesNotContain(adaptation, dinosaur.GetAttachedCards());
    }

    [Fact]
    public void LavaEruptionRunsOnEntryOnlyAndDoesNotRepeatOnPhaseOrBiomeChange()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState controller,
            out _);
        CardInstance dinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            controller,
            BiomeType.Wetlands,
            maxHealth: 10);

        Assert.True(game.Board.AddPhenomenonToBoard(
            controller,
            CreateLavaEruption()));
        Assert.Equal(6, dinosaur.GetCurrentHealth());

        Assert.True(game.Board.MigrateCardByEffect(dinosaur, BiomeType.Plains));
        Assert.Equal(6, dinosaur.GetCurrentHealth());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Combat, game.GetCurrentPhase);
        Assert.Equal(6, dinosaur.GetCurrentHealth());

        Assert.True(game.DeclareAttackers(controller, new List<CardInstance>()));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());

        Assert.Equal(6, dinosaur.GetCurrentHealth());
        Assert.True(game.Board.IsCardInPlay(dinosaur));
    }

    [Fact]
    public void PlayingLavaEruptionFromHandTriggersEntryEffectOnce()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState controller,
            out _);
        CardInstance dinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            controller,
            BiomeType.Tundra,
            maxHealth: 6);
        CardInstance phenomenon = CreateLavaEruption();
        Assert.True(phenomenon.SendToHand());
        Assert.True(controller.Hand.Push(phenomenon));
        Assert.True(controller.AddBiomass(1));

        Assert.True(game.PlayCard(controller, phenomenon, BiomeType.None));

        Assert.Equal(2, dinosaur.GetCurrentHealth());
        Assert.Equal(0, controller.GetCurrentBiomass());
        Assert.Same(phenomenon, game.Board.CurrentPhenomenon);
        Assert.Equal(CardZones.InPlay, phenomenon.GetCurrentZoneName());
        Assert.False(controller.Hand.Contains(phenomenon));

        Assert.True(game.AdvancePhase());
        Assert.Equal(2, dinosaur.GetCurrentHealth());
    }

    [Fact]
    public void PhenomenonInBiomassRowCannotBeReplayedOrTriggerLavaEruption()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState controller,
            out PlayerState opponent);
        CardInstance dinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            controller,
            BiomeType.Tundra,
            maxHealth: 6);
        CardInstance phenomenon = CreateLavaEruption();
        Assert.True(phenomenon.SendToHand());
        Assert.True(controller.Hand.Push(phenomenon));
        Assert.True(game.BiomassCard(controller, phenomenon));

        FinishEmptyTurn(game, controller);
        AdvanceToMain(game);
        FinishEmptyTurn(game, opponent);
        AdvanceToMain(game);
        Assert.True(controller.AddBiomass(1));

        Assert.False(game.PlayBiomassCard(
            controller,
            phenomenon,
            BiomeType.Plains));

        Assert.Equal(6, dinosaur.GetCurrentHealth());
        Assert.True(controller.Biomass.Contains(phenomenon));
        Assert.Equal(CardZones.Biomass, phenomenon.GetCurrentZoneName());
        Assert.Equal(1, controller.GetCurrentBiomass());
        Assert.False(game.Board.IsCurrentPhenomenon(phenomenon));
    }

    [Fact]
    public void LavaEruptionEntersSuccessfullyOnAnEmptyBoard()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance phenomenon = CreateLavaEruption();

        Assert.True(board.AddPhenomenonToBoard(controller, phenomenon));

        Assert.Same(phenomenon, board.CurrentPhenomenon);
        Assert.Equal(CardZones.InPlay, phenomenon.GetCurrentZoneName());
        Assert.Empty(board.GetCardsInPlay());
    }

    [Fact]
    public void OtherPhenomenonDoesNotTriggerLavaEruption()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance scorched = AddDinosaur(
            board,
            controller,
            BiomeType.Scorched_Earth);
        CardInstance tundra = AddDinosaur(
            board,
            controller,
            BiomeType.Tundra);

        Assert.True(board.AddPhenomenonToBoard(
            controller,
            CreatePhenomenon("famine-effect")));

        Assert.Equal(5, scorched.GetCurrentHealth());
        Assert.Equal(5, tundra.GetCurrentHealth());
        Assert.True(board.IsCardInPlay(scorched));
        Assert.True(board.IsCardInPlay(tundra));
    }

    private static CardInstance AddDinosaur(
        BoardState board,
        PlayerState owner,
        BiomeType biome,
        int maxHealth = 5,
        int defense = 2,
        IEnumerable<KeywordType>? keywords = null)
    {
        CardInstance dinosaur = AdaptationAbilityTestFixtures.CreateDinosaur(
            AdaptationAbilityTestFixtures.NextInstanceId(),
            maxHealth: maxHealth,
            defense: defense,
            keywords: keywords);
        Assert.True(board.AddCardToBoard(owner, dinosaur, biome));
        return dinosaur;
    }

    private static CardInstance CreateLavaEruption()
    {
        return CreatePhenomenon(
            BuiltInPhenomenonEffectRegistry.LavaEruptionAbilityKey);
    }

    private static CardInstance CreatePhenomenon(string abilityKey)
    {
        long instanceId = AdaptationAbilityTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(
            $"Phenomenon {abilityKey}",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Phenomenon)
        {
            AbilityKeys = new List<string> { abilityKey }
        };
        return new CardInstance(data, instanceId);
    }

    private static void AssertDestroyed(
        BoardState board,
        PlayerState owner,
        CardInstance dinosaur)
    {
        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.Contains(dinosaur, owner.Tarpits.GetCards());
        Assert.False(board.IsCardInPlay(dinosaur));
        Assert.DoesNotContain(dinosaur, board.GetCardsInPlay());
        Assert.Null(board.GetController(dinosaur));
    }

    private static void AdvanceToMain(GameInstance game)
    {
        while (game.GetCurrentPhase != GameInstance.GamePhases.Main)
        {
            Assert.True(game.AdvancePhase());
        }
    }

    private static void FinishEmptyTurn(
        GameInstance game,
        PlayerState active)
    {
        Assert.Same(active, game.GetActivePlayer());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.True(game.AdvancePhase());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
    }
}
