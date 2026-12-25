using Xunit;

public sealed class FamineTests
{
    [Fact]
    public void FamineReducesSizeOfDinosaursAlreadyInPlayAcrossPlayersAndBiomes()
    {
        BoardState board = new BoardState();
        PlayerState firstPlayer = new PlayerState(new Deck());
        PlayerState secondPlayer = new PlayerState(new Deck());
        CardInstance firstDinosaur = CreateDinosaur(2_311_001, size: 4);
        CardInstance secondDinosaur = CreateDinosaur(2_311_002, size: 3);

        Assert.True(board.AddCardToBoard(
            firstPlayer,
            firstDinosaur,
            BiomeType.Tundra));
        Assert.True(board.AddCardToBoard(
            secondPlayer,
            secondDinosaur,
            BiomeType.Scorched_Earth));
        Assert.True(board.AddPhenomenonToBoard(
            firstPlayer,
            CreateFamine(2_311_003)));

        Assert.Equal(3, firstDinosaur.GetCurrentSize());
        Assert.Equal(2, secondDinosaur.GetCurrentSize());
    }

    [Fact]
    public void DinosaurEnteringPlayDuringFamineLosesOneSize()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        Assert.True(board.AddPhenomenonToBoard(
            controller,
            CreateFamine(2_312_001)));

        CardInstance enteringDinosaur = CreateDinosaur(2_312_002, size: 4);

        Assert.True(board.AddCardToBoard(
            controller,
            enteringDinosaur,
            BiomeType.Plains));

        Assert.Equal(3, enteringDinosaur.GetCurrentSize());
    }

    [Fact]
    public void LeavingAndReenteringPlayRemovesThenRestoresFaminePenalty()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = CreateDinosaur(2_313_001, size: 4);
        Assert.True(board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Wetlands));
        Assert.True(board.AddPhenomenonToBoard(
            controller,
            CreateFamine(2_313_002)));
        Assert.Equal(3, dinosaur.GetCurrentSize());

        Assert.True(board.SendCardToTarpits(dinosaur));

        Assert.Equal(4, dinosaur.GetCurrentSize());
        Assert.True(controller.Tarpits.Remove(dinosaur));
        Assert.True(board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Wetlands));

        Assert.Equal(3, dinosaur.GetCurrentSize());
    }

    [Fact]
    public void DestroyingFamineRemovesItsSizePenalty()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = CreateDinosaur(2_314_001, size: 4);
        CardInstance famine = CreateFamine(2_314_002);
        Assert.True(board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Tundra));
        Assert.True(board.AddPhenomenonToBoard(controller, famine));
        Assert.Equal(3, dinosaur.GetCurrentSize());

        Assert.True(board.DestroyCurrentPhenomenon());

        Assert.Equal(4, dinosaur.GetCurrentSize());
        Assert.Equal(CardZones.Tarpits, famine.GetCurrentZoneName());
        Assert.Contains(famine, controller.Tarpits.GetCards());
    }

    [Fact]
    public void ReplacingFamineWithPhenomenonWithoutSizeBonusRestoresSize()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = CreateDinosaur(2_315_001, size: 4);
        CardInstance famine = CreateFamine(2_315_002);
        CardInstance replacement = CreatePhenomenon(2_315_003);
        Assert.True(board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Wetlands));
        Assert.True(board.AddPhenomenonToBoard(controller, famine));
        Assert.Equal(3, dinosaur.GetCurrentSize());

        Assert.True(board.AddPhenomenonToBoard(controller, replacement));

        Assert.Equal(4, dinosaur.GetCurrentSize());
        Assert.Equal(CardZones.Tarpits, famine.GetCurrentZoneName());
        Assert.Contains(famine, controller.Tarpits.GetCards());
        Assert.Same(replacement, board.CurrentPhenomenon);
    }

    [Fact]
    public void ReplacingFamineWithOxygenRichEraChangesSizeFromMinusOneToPlusOne()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = CreateDinosaur(2_316_001, size: 4);
        CardInstance famine = CreateFamine(2_316_002);
        CardInstance oxygenRichEra = CreateOxygenRichEra(2_316_003);
        Assert.True(board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Plains));
        Assert.True(board.AddPhenomenonToBoard(controller, famine));
        Assert.Equal(3, dinosaur.GetCurrentSize());

        Assert.True(board.AddPhenomenonToBoard(controller, oxygenRichEra));

        Assert.Equal(5, dinosaur.GetCurrentSize());
        Assert.Equal(CardZones.Tarpits, famine.GetCurrentZoneName());
        Assert.Same(oxygenRichEra, board.CurrentPhenomenon);
    }

    [Fact]
    public void FaminePenaltyCombinesWithAndDoesNotRemoveAdaptationSizeBonus()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            size: 4);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            dinosaur,
            "gigantism-effect");

        Assert.Equal(6, dinosaur.GetCurrentSize());
        CardInstance famine = CreateFamine(2_317_001);
        Assert.True(game.Board.AddPhenomenonToBoard(active, famine));

        Assert.Equal(5, dinosaur.GetCurrentSize());
        Assert.True(game.Board.DestroyCurrentPhenomenon());

        Assert.Equal(6, dinosaur.GetCurrentSize());
    }

    private static CardInstance CreateFamine(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Famine",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Phenomenon)
        {
            AbilityKeys = new List<string>
            {
                "famine-effect"
            }
        };

        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateOxygenRichEra(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Oxygen-Rich Era",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Phenomenon)
        {
            AbilityKeys = new List<string>
            {
                "oxygenrich-era-effect"
            }
        };

        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreatePhenomenon(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Phenomenon without Size modifier",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Phenomenon);

        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateDinosaur(long instanceId, int size)
    {
        DinoCardData data = new DinoCardData(
            "Famine test dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            0,
            5,
            3,
            2,
            size,
            -1,
            "famine-test-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());

        return new CardInstance(data, instanceId);
    }
}
