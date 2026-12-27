using Xunit;

public sealed class DinosaurPlayCostTests
{
    [Theory]
    [InlineData(false, 3, 5)]
    [InlineData(true, 12, 3)]
    public void CarnotaurusPaysByTarpitsPairsAndRefundsTheDiscountedCost(bool fromBiomass, int tarpitsCount, int expectedCost)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        for (int index = 0; index < tarpitsCount; index++)
        {
            CardInstance discarded = BeachedTestFixtures.Dinosaur(BeachedTestFixtures.NextInstanceId());
            Assert.True(discarded.SendToTarpits());
            Assert.True(active.AddCardToTarpits(discarded));
        }
        CardInstance carnotaurus = MakeDinosaur("carnotaurus-effect", 6, Keywords.DoubleBiomass);
        Assert.True(carnotaurus.AddTrait(Traits.Aquatic));
        Assert.True(carnotaurus.SendToHand());
        Assert.True(active.Hand.Push(carnotaurus));
        Deck sourceZone = active.Hand;
        Func<BiomeType, bool> play = biome => game.PlayCard(active, carnotaurus, biome);
        if (fromBiomass)
        {
            Assert.True(active.AddCardToBiomass(carnotaurus));
            Assert.True(active.ResetTurnState());
            sourceZone = active.Biomass;
            play = biome => game.PlayBiomassCard(active, carnotaurus, biome);
        }
        string startingZone = carnotaurus.GetCurrentZoneName();
        Assert.True(active.AddBiomass(expectedCost - 1));
        Assert.False(play(BiomeType.Wetlands));
        Assert.True(sourceZone.Contains(carnotaurus));
        Assert.Equal(expectedCost - 1, active.GetCurrentBiomass());

        Assert.True(active.AddBiomass(1));
        Assert.False(play(BiomeType.Plains));
        Assert.Equal(startingZone, carnotaurus.GetCurrentZoneName());
        Assert.True(sourceZone.Contains(carnotaurus));
        Assert.Equal(expectedCost, active.GetCurrentBiomass());

        Assert.True(play(BiomeType.Wetlands));
        Assert.True(game.Board.IsCardInPlay(carnotaurus));
        Assert.False(sourceZone.Contains(carnotaurus));
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(6, carnotaurus.GetCurrentBiomassCost());
    }
    [Theory]
    [InlineData(9, 6)]
    [InlineData(7, 5)]
    public void MegalodonCountsEachWoundedOrBleedingEnemyDinosaurOnce(int baseCost, int expectedCost)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance wounded = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Wetlands);
        CardInstance bleeding = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Plains);
        CardInstance woundedAndBleeding = BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Tundra);
        CardInstance friendly = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Wetlands);
        BeachedTestFixtures.PutDinosaurInPlay(game.Board, opponent, BiomeType.Wetlands);
        Assert.True(wounded.ModifyCurrentHealth(-1, false));
        Assert.True(bleeding.AddCounter(Counters.Bleed.Name, 1));
        Assert.True(woundedAndBleeding.ModifyCurrentHealth(-1, false));
        Assert.True(woundedAndBleeding.AddCounter(Counters.Bleed.Name, 1));
        Assert.True(friendly.ModifyCurrentHealth(-1, false));

        CardInstance megalodon = MakeDinosaur("megalodon-effect", baseCost);
        Assert.True(megalodon.SendToHand());
        Assert.True(active.Hand.Push(megalodon));
        Assert.True(active.AddBiomass(expectedCost - 1));
        Assert.False(game.PlayCard(active, megalodon, BiomeType.Wetlands));
        Assert.True(active.Hand.Contains(megalodon));
        Assert.Equal(expectedCost - 1, active.GetCurrentBiomass());

        Assert.True(active.AddBiomass(1));
        Assert.True(game.PlayCard(active, megalodon, BiomeType.Wetlands));
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(baseCost, megalodon.GetCurrentBiomassCost());
    }
    [Theory]
    [InlineData("carnotaurus-effect", 2)]
    [InlineData("megalodon-effect", 4)]
    public void DiscountFloorDoesNotRaiseABaseCostBelowIt(string abilityKey, int baseCost)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance dinosaur = MakeDinosaur(abilityKey, baseCost);
        Assert.True(dinosaur.SendToHand());
        Assert.True(active.Hand.Push(dinosaur));
        Assert.True(active.AddBiomass(baseCost));

        Assert.True(game.PlayCard(active, dinosaur, BiomeType.Wetlands));
        Assert.True(game.Board.IsCardInPlay(dinosaur));
        Assert.Equal(0, active.GetCurrentBiomass());
    }
    private static CardInstance MakeDinosaur(string abilityKey, int cost, params KeywordType[] keywords)
    {
        long instanceID = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData(abilityKey, TestCardIDs.FromInt((int)instanceID), cost, 5, 3, 2, 2, -1, abilityKey, (int)TribeType.Tyrannosaurs, new List<string>(), keywords.ToList())
        {
            AbilityKeys = new[] { abilityKey }
        };
        return new CardInstance(data, instanceID);
    }
}
