using Xunit;

public sealed class OxygenRichEraTests
{
    [Fact]
    public void OxygenRichEraIncreasesSizeOfAllDinosaursAlreadyInPlay()
    {
        BoardState board = new BoardState();
        PlayerState firstPlayer = new PlayerState(new Deck());
        PlayerState secondPlayer = new PlayerState(new Deck());
        CardInstance firstBiomeDinosaur = CreateDinosaur(2_301_001, size: 3);
        CardInstance otherBiomeDinosaur = CreateDinosaur(2_301_002, size: 4);
        CardInstance opponentDinosaur = CreateDinosaur(2_301_003, size: 5);

        Assert.True(board.AddCardToBoard(
            firstPlayer,
            firstBiomeDinosaur,
            BiomeType.Tundra));
        Assert.True(board.AddCardToBoard(
            firstPlayer,
            otherBiomeDinosaur,
            BiomeType.Scorched_Earth));
        Assert.True(board.AddCardToBoard(
            secondPlayer,
            opponentDinosaur,
            BiomeType.Wetlands));

        Assert.True(board.AddPhenomenonToBoard(
            firstPlayer,
            CreateOxygenRichEra(2_301_004)));

        Assert.Equal(4, firstBiomeDinosaur.GetCurrentSize());
        Assert.Equal(5, otherBiomeDinosaur.GetCurrentSize());
        Assert.Equal(6, opponentDinosaur.GetCurrentSize());
    }

    [Fact]
    public void DinosaurEnteringPlayDuringOxygenRichEraGainsSize()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());

        Assert.True(board.AddPhenomenonToBoard(
            controller,
            CreateOxygenRichEra(2_302_001)));

        CardInstance enteringDinosaur = CreateDinosaur(2_302_002, size: 3);

        Assert.True(board.AddCardToBoard(
            controller,
            enteringDinosaur,
            BiomeType.Plains));

        Assert.Equal(4, enteringDinosaur.GetCurrentSize());
    }

    [Fact]
    public void DestroyingOxygenRichEraRemovesBonusAndSendsItToControllerTarpits()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = CreateDinosaur(2_303_001, size: 3);
        CardInstance phenomenon = CreateOxygenRichEra(2_303_002);
        Assert.True(board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Tundra));
        Assert.True(board.AddPhenomenonToBoard(controller, phenomenon));
        Assert.Equal(4, dinosaur.GetCurrentSize());

        Assert.True(board.DestroyCurrentPhenomenon());

        Assert.Equal(3, dinosaur.GetCurrentSize());
        Assert.Equal(CardZones.Tarpits, phenomenon.GetCurrentZoneName());
        Assert.Contains(phenomenon, controller.Tarpits.GetCards());
        Assert.Null(board.GetController(phenomenon));
        Assert.False(board.IsCurrentPhenomenon(phenomenon));
    }

    [Fact]
    public void ReplacingOxygenRichEraWithPhenomenonWithoutSizeBonusRemovesBonus()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = CreateDinosaur(2_304_001, size: 3);
        CardInstance oxygenRichEra = CreateOxygenRichEra(2_304_002);
        CardInstance replacement = CreatePhenomenon(2_304_003);
        Assert.True(board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Wetlands));
        Assert.True(board.AddPhenomenonToBoard(controller, oxygenRichEra));
        Assert.Equal(4, dinosaur.GetCurrentSize());

        Assert.True(board.AddPhenomenonToBoard(controller, replacement));

        Assert.Equal(3, dinosaur.GetCurrentSize());
        Assert.Equal(CardZones.Tarpits, oxygenRichEra.GetCurrentZoneName());
        Assert.Contains(oxygenRichEra, controller.Tarpits.GetCards());
        Assert.Same(replacement, board.CurrentPhenomenon);
    }

    [Fact]
    public void DinosaurLeavingPlayLosesOxygenRichEraBonus()
    {
        BoardState board = new BoardState();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = CreateDinosaur(2_305_001, size: 3);
        Assert.True(board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Tundra));
        Assert.True(board.AddPhenomenonToBoard(
            controller,
            CreateOxygenRichEra(2_305_002)));
        Assert.Equal(4, dinosaur.GetCurrentSize());

        Assert.True(board.SendCardToTarpits(dinosaur));

        Assert.Equal(3, dinosaur.GetCurrentSize());
        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.DoesNotContain(dinosaur, board.GetCardsInPlay());
        Assert.Null(board.GetController(dinosaur));
    }

    [Fact]
    public void OxygenRichEraSizeBonusCombinesWithAdaptationSizeModifier()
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
            "insular-dwarfism-effect");

        Assert.Equal(2, dinosaur.GetCurrentSize());
        Assert.True(game.Board.AddPhenomenonToBoard(
            active,
            CreateOxygenRichEra(2_306_001)));

        Assert.Equal(3, dinosaur.GetCurrentSize());
        Assert.True(game.Board.DestroyCurrentPhenomenon());
        Assert.Equal(2, dinosaur.GetCurrentSize());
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
            "Phenomenon without Size bonus",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Phenomenon);

        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateDinosaur(long instanceId, int size)
    {
        DinoCardData data = new DinoCardData(
            "Oxygen-Rich Era test dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            0,
            5,
            3,
            2,
            size,
            -1,
            "oxygen-rich-era-test-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());

        return new CardInstance(data, instanceId);
    }
}
