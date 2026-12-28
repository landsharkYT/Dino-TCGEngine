using Xunit;

public sealed class DinosaurEntryAbilityTests
{
    [Theory]
    [InlineData("concavenator-effect", BiomeType.Wetlands, null, true, 4)]
    [InlineData("concavenator-effect", BiomeType.Plains, null, false, 3)]
    [InlineData("concavenator-effect", BiomeType.Plains, BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey, true, 4)]
    [InlineData("concavenator-effect", BiomeType.Wetlands, BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey, true, 4)]
    [InlineData("cryolophosaurus-effect", BiomeType.Tundra, null, true, 3)]
    [InlineData("cryolophosaurus-effect", BiomeType.Plains, null, false, 3)]
    public void ConditionalEntryHasteLastsThroughTheTurn(string abilityKey, BiomeType biome, string? phenomenonKey, bool expectedHaste, int expectedAttack)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        if (phenomenonKey != null)
        {
            AddPhenomenon(game, active, phenomenonKey);
        }
        CardInstance dinosaur = PutDinosaurInHand(active, abilityKey);
        Assert.True(active.AddBiomass(1));

        Assert.True(game.PlayCard(active, dinosaur, biome));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(expectedHaste, dinosaur.HasKeyword(Keywords.Haste.Name));
        Assert.Equal(!expectedHaste, dinosaur.IsTapped());
        Assert.Equal(expectedAttack, game.Board.GetEffectiveAttack(dinosaur));
        if (phenomenonKey == BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey && biome == BiomeType.Plains)
        {
            Assert.True(game.Board.DestroyCurrentPhenomenon());
            Assert.Equal(3, game.Board.GetEffectiveAttack(dinosaur));
            Assert.True(dinosaur.HasKeyword(Keywords.Haste.Name));
        }

        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(expectedHaste, dinosaur.HasKeyword(Keywords.Haste.Name));
        Assert.True(game.AdvancePhase());
        Assert.False(dinosaur.HasKeyword(Keywords.Haste.Name));
    }
    [Theory]
    [InlineData(false, BiomeType.Tundra, false, true)]
    [InlineData(true, BiomeType.Tundra, false, true)]
    [InlineData(false, BiomeType.Plains, true, true)]
    [InlineData(true, BiomeType.Plains, true, true)]
    [InlineData(false, BiomeType.Plains, false, false)]
    [InlineData(true, BiomeType.Plains, false, false)]
    public void CryolophosaurusCanEnterDuringResponsePriorityInTundraOrDuringIceAge(bool fromBiomass, BiomeType destination, bool iceAgeActive, bool canPlay)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        if (iceAgeActive)
        {
            AddPhenomenon(game, active, BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey);
        }
        CardInstance cryolophosaurus = PutDinosaurInHand(defender, "cryolophosaurus-effect");
        Deck zone = defender.Hand;
        Func<bool> play = () => game.PlayCard(defender, cryolophosaurus, destination);
        if (fromBiomass)
        {
            Assert.True(cryolophosaurus.AddKeyword(Keywords.DoubleBiomass.Name, 1));
            Assert.True(defender.AddCardToBiomass(cryolophosaurus));
            Assert.True(defender.ResetTurnState());
            zone = defender.Biomass;
            play = () => game.PlayBiomassCard(defender, cryolophosaurus, destination);
        }
        Assert.True(defender.AddBiomass(1));

        Assert.False(play());
        Assert.True(game.OpenResponseWindow(active));
        Assert.False(play());
        Assert.True(zone.Contains(cryolophosaurus));
        Assert.Equal(1, defender.GetCurrentBiomass());
        Assert.True(game.PassPriority(active));
        Assert.Same(defender, game.GetPriorityPlayer());

        Assert.Equal(canPlay, play());
        Assert.Equal(canPlay, game.Board.IsCardInPlay(cryolophosaurus));
        Assert.Equal(!canPlay, zone.Contains(cryolophosaurus));
        if (canPlay)
        {
            Assert.Equal(0, defender.GetCurrentBiomass());
            Assert.True(cryolophosaurus.HasKeyword(Keywords.Haste.Name));
            Assert.False(cryolophosaurus.IsTapped());
            Assert.Same(active, game.GetPriorityPlayer());
            Assert.True(game.PassPriority(active));
            Assert.True(game.IsResponseWindowOpen());
        }
        else
        {
            Assert.Equal(1, defender.GetCurrentBiomass());
        }
        Assert.Same(defender, game.GetPriorityPlayer());
        Assert.True(game.PassPriority(defender));
        Assert.False(game.IsResponseWindowOpen());
    }
    [Fact]
    public void ConcavenatorDestroyedOnEntryByHeatwaveReceivesNoHasteInTarpits()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        AddPhenomenon(game, active, BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey);
        CardInstance concavenator = PutDinosaurInHand(active, "concavenator-effect", maxHealth: 1);
        Assert.True(active.AddBiomass(1));

        Assert.True(game.PlayCard(active, concavenator, BiomeType.Plains));
        Assert.True(active.Tarpits.Contains(concavenator));
        Assert.False(concavenator.HasKeyword(Keywords.Haste.Name));
    }
    private static void AddPhenomenon(GameInstance game, PlayerState player, string abilityKey)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(abilityKey, TestCardIDs.FromInt((int)id), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { abilityKey }
        };
        Assert.True(game.Board.AddPhenomenonToBoard(player, new CardInstance(data, id)));
    }
    private static CardInstance PutDinosaurInHand(PlayerState player, string abilityKey, int maxHealth = 5)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData(abilityKey, TestCardIDs.FromInt((int)id), 1, maxHealth, 3, 2, 2, -1, abilityKey, (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType>())
        {
            AbilityKeys = new[] { abilityKey }
        };
        CardInstance dinosaur = new CardInstance(data, id);
        Assert.True(dinosaur.SendToHand());
        Assert.True(player.Hand.Push(dinosaur));
        return dinosaur;
    }
}
