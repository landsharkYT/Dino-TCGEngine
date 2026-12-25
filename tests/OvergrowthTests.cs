using Xunit;

public sealed class OvergrowthTests
{
    [Fact]
    public void OvergrowthKeyEnablesBonusAndAnotherPhenomenonKeyDoesNot()
    {
        GameInstance overgrowthGame = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState overgrowthController,
            out _);
        AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            overgrowthGame,
            overgrowthController,
            BiomeType.Plains);
        Assert.True(overgrowthGame.Board.AddPhenomenonToBoard(
            overgrowthController,
            CreatePhenomenon("overgrowth-effect")));

        Assert.True(overgrowthGame.Board.CanUsePhenomenonBiomassBonus(
            overgrowthController));

        GameInstance otherPhenomenonGame = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState otherController,
            out _);
        AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            otherPhenomenonGame,
            otherController,
            BiomeType.Plains);
        Assert.True(otherPhenomenonGame.Board.AddPhenomenonToBoard(
            otherController,
            CreatePhenomenon("famine-effect")));

        Assert.False(otherPhenomenonGame.Board.CanUsePhenomenonBiomassBonus(
            otherController));
    }

    [Fact]
    public void PhenomenonControllerCanTapBiomassWithOvergrowthBonus()
    {
        GameInstance game = CreateGameWithOvergrowth(
            out PlayerState controller,
            out _);
        CardInstance biomassCard = AddBiomassRowCard(controller);

        Assert.True(game.TapBiomassCard(
            controller,
            biomassCard,
            usePhenomenonBiomassBonus: true));

        Assert.True(biomassCard.IsTapped());
        Assert.Equal(2, controller.GetCurrentBiomass());
    }

    [Fact]
    public void ControllerCanTapBiomassNormallyWithoutUsingOvergrowthBonus()
    {
        GameInstance game = CreateGameWithOvergrowth(
            out PlayerState controller,
            out _);
        CardInstance biomassCard = AddBiomassRowCard(controller);

        Assert.True(game.TapBiomassCard(controller, biomassCard));

        Assert.True(biomassCard.IsTapped());
        Assert.Equal(1, controller.GetCurrentBiomass());
        Assert.True(game.Board.CanUsePhenomenonBiomassBonus(controller));
    }

    [Fact]
    public void BonusRequestWithoutControlledPlainsDinosaurIsRejectedWithoutChanges()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState controller,
            out _);
        AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            controller,
            BiomeType.Tundra);
        Assert.True(game.Board.AddPhenomenonToBoard(
            controller,
            CreatePhenomenon("overgrowth-effect")));
        CardInstance biomassCard = AddBiomassRowCard(controller);
        Assert.True(controller.AddBiomass(4));

        Assert.False(game.TapBiomassCard(
            controller,
            biomassCard,
            usePhenomenonBiomassBonus: true));

        Assert.False(biomassCard.IsTapped());
        Assert.Equal(4, controller.GetCurrentBiomass());
    }

    [Fact]
    public void OpponentCannotUseAnotherPlayersOvergrowthBonus()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState phenomenonController,
            out PlayerState opponent);
        AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            phenomenonController,
            BiomeType.Plains);
        AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            opponent,
            BiomeType.Plains);
        Assert.True(game.Board.AddPhenomenonToBoard(
            phenomenonController,
            CreatePhenomenon("overgrowth-effect")));
        CardInstance biomassCard = AddBiomassRowCard(opponent);
        Assert.True(game.OpenResponseWindow(opponent));

        Assert.False(game.TapBiomassCard(
            opponent,
            biomassCard,
            usePhenomenonBiomassBonus: true));

        Assert.False(biomassCard.IsTapped());
        Assert.Equal(0, opponent.GetCurrentBiomass());
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(opponent, game.GetPriorityPlayer());
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 3)]
    public void OvergrowthAddsExactlyOneBiomassToCardProduction(
        bool doubleBiomass,
        int expectedProduction)
    {
        GameInstance game = CreateGameWithOvergrowth(
            out PlayerState controller,
            out _);
        CardInstance biomassCard = AddBiomassRowCard(
            controller,
            doubleBiomass);

        Assert.True(game.TapBiomassCard(
            controller,
            biomassCard,
            usePhenomenonBiomassBonus: true));

        Assert.Equal(expectedProduction, controller.GetCurrentBiomass());
    }

    [Fact]
    public void OnlyOneBiomassTapPerTurnCanUsePhenomenonBiomassBonus()
    {
        GameInstance game = CreateGameWithOvergrowth(
            out PlayerState controller,
            out _);
        CardInstance firstCard = AddBiomassRowCard(controller);
        CardInstance secondCard = AddBiomassRowCard(controller);

        Assert.True(game.TapBiomassCard(
            controller,
            firstCard,
            usePhenomenonBiomassBonus: true));
        Assert.False(game.TapBiomassCard(
            controller,
            secondCard,
            usePhenomenonBiomassBonus: true));

        Assert.False(secondCard.IsTapped());
        Assert.Equal(2, controller.GetCurrentBiomass());

        Assert.True(game.TapBiomassCard(controller, secondCard));

        Assert.True(secondCard.IsTapped());
        Assert.Equal(3, controller.GetCurrentBiomass());
    }

    [Fact]
    public void OvergrowthBonusIsAvailableAgainOnControllersNextTurn()
    {
        GameInstance game = CreateGameWithOvergrowth(
            out PlayerState controller,
            out PlayerState opponent);
        CardInstance biomassCard = AddBiomassRowCard(controller);

        Assert.True(game.TapBiomassCard(
            controller,
            biomassCard,
            usePhenomenonBiomassBonus: true));
        Assert.Equal(2, controller.GetCurrentBiomass());

        FinishTurn(game, controller);
        AdvanceToMain(game);
        FinishTurn(game, opponent);
        AdvanceToMain(game);

        Assert.False(biomassCard.IsTapped());
        Assert.Equal(0, controller.GetCurrentBiomass());
        Assert.True(game.TapBiomassCard(
            controller,
            biomassCard,
            usePhenomenonBiomassBonus: true));

        Assert.Equal(2, controller.GetCurrentBiomass());
    }

    private static GameInstance CreateGameWithOvergrowth(
        out PlayerState controller,
        out PlayerState opponent)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out controller,
            out opponent);
        AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            controller,
            BiomeType.Plains);
        Assert.True(game.Board.AddPhenomenonToBoard(
            controller,
            CreatePhenomenon("overgrowth-effect")));
        return game;
    }

    private static CardInstance AddBiomassRowCard(
        PlayerState player,
        bool doubleBiomass = false)
    {
        IEnumerable<KeywordType> keywords = doubleBiomass
            ? new[] { Keywords.DoubleBiomass }
            : Array.Empty<KeywordType>();
        CardInstance card = AdaptationAbilityTestFixtures.CreateDinosaur(
            AdaptationAbilityTestFixtures.NextInstanceId(),
            keywords: keywords);

        if (doubleBiomass)
        {
            Assert.True(card.SendToHand());
            Assert.True(player.Hand.Push(card));
            Assert.True(player.AddCardToBiomass(card));
        }
        else
        {
            Assert.True(player.Deck.Push(card));
            Assert.True(player.AddCardToBiomassFromDeck(card));
        }

        return card;
    }

    private static CardInstance CreatePhenomenon(string abilityKey)
    {
        long instanceId = AdaptationAbilityTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(
            $"Phenomenon {abilityKey}",
            TestCardIDs.FromInt((int)instanceId),
            0,
            -1,
            CardType.Phenomenon)
        {
            AbilityKeys = new List<string> { abilityKey }
        };

        return new CardInstance(data, instanceId);
    }

    private static void AdvanceToMain(GameInstance game)
    {
        while (game.GetCurrentPhase != GameInstance.GamePhases.Main)
        {
            Assert.True(game.AdvancePhase());
        }
    }

    private static void FinishTurn(GameInstance game, PlayerState activePlayer)
    {
        Assert.Same(activePlayer, game.GetActivePlayer());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.True(game.AdvancePhase());
        Assert.True(game.DeclareAttackers(
            activePlayer,
            new List<CardInstance>()));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
    }
}
