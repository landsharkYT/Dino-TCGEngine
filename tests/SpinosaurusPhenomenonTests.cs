using Xunit;

public sealed class SpinosaurusPhenomenonTests
{
    [Theory]
    [InlineData(BiomeType.Wetlands, 2, 9)]
    [InlineData(BiomeType.Plains, 1, 8)]
    public void SpinosaurusIgnoresHeatwaveOnlyInWetlands(BiomeType biome, int expectedDefense, int expectedMaxHealth)
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        CardInstance spinosaurus = AddAquaticDinosaur(board, player, biome, "spinosaurus-effect");
        CardInstance otherAquatic = AddAquaticDinosaur(board, player, biome);

        AddPhenomenon(board, player, BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey);

        Assert.Equal(expectedDefense, spinosaurus.GetCurrentDefense());
        Assert.Equal(expectedMaxHealth, spinosaurus.GetMaxHealth());
        Assert.Equal(1, otherAquatic.GetCurrentDefense());
        Assert.Equal(expectedMaxHealth, otherAquatic.GetMaxHealth());
    }
    [Theory]
    [InlineData(BiomeType.Wetlands, true, 6)]
    [InlineData(BiomeType.Plains, false, 5)]
    public void SpinosaurusIgnoresIceAgeAttackPenaltyAndCombatRestrictionOnlyInWetlands(BiomeType biome, bool canFight, int expectedAttack)
    {
        BoardState board = new BoardState();
        CombatResolver combat = new CombatResolver(board);
        PlayerState active = new PlayerState(new Deck());
        PlayerState defender = new PlayerState(new Deck());
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(board, active, biome, keywords: new[] { Keywords.Haste, Keywords.Amphibious });
        Assert.True(attacker.AddTrait(Traits.Endotherm));
        CardInstance spinosaurus = AddAquaticDinosaur(board, defender, biome, "spinosaurus-effect");
        CardInstance otherAquatic = AddAquaticDinosaur(board, defender, biome);

        AddPhenomenon(board, active, BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey);

        Assert.Equal(expectedAttack, spinosaurus.GetCurrentAttack());
        Assert.Equal(canFight, combat.CanAttack(spinosaurus, 1));
        Assert.Equal(canFight, combat.CanBlock(spinosaurus, attacker, active, 1));
        Assert.Equal(5, otherAquatic.GetCurrentAttack());
        Assert.False(combat.CanAttack(otherAquatic, 1));
        Assert.False(combat.CanBlock(otherAquatic, attacker, active, 1));
    }
    [Theory]
    [InlineData(BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey, 6, 1, 8, true)]
    [InlineData(BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey, 5, 2, 9, false)]
    public void MigrationReappliesClimateEffectsOutsideWetlandsAndRemovesThemOnReturn(string climate, int attack, int defense, int maxHealth, bool canAttack)
    {
        BoardState board = new BoardState();
        CombatResolver combat = new CombatResolver(board);
        PlayerState player = new PlayerState(new Deck());
        CardInstance spinosaurus = AddAquaticDinosaur(board, player, BiomeType.Wetlands, "spinosaurus-effect");
        AddPhenomenon(board, player, climate, BuiltInPhenomenonEffectRegistry.WaterspoutAbilityKey);
        Assert.Equal((6, 2, 9), (spinosaurus.GetCurrentAttack(), spinosaurus.GetCurrentDefense(), spinosaurus.GetMaxHealth()));
        Assert.True(combat.CanAttack(spinosaurus, 1));
        Assert.True(spinosaurus.HasKeyword(Keywords.Reach.Name));

        Assert.True(board.MigrateCard(spinosaurus, BiomeType.Plains));
        Assert.Equal((attack, defense, maxHealth), (spinosaurus.GetCurrentAttack(), spinosaurus.GetCurrentDefense(), spinosaurus.GetMaxHealth()));
        Assert.Equal(canAttack, combat.CanAttack(spinosaurus, 1));

        Assert.True(board.MigrateCardByEffect(spinosaurus, BiomeType.Wetlands));
        Assert.Equal((6, 2, 9), (spinosaurus.GetCurrentAttack(), spinosaurus.GetCurrentDefense(), spinosaurus.GetMaxHealth()));
        Assert.True(combat.CanAttack(spinosaurus, 1));
        Assert.True(spinosaurus.HasKeyword(Keywords.Reach.Name));
    }
    private static CardInstance AddAquaticDinosaur(BoardState board, PlayerState player, BiomeType biome, params string[] abilityKeys)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Climate test dinosaur", TestCardIDs.FromInt((int)id), 0, 9, 6, 2, 8, -1, null, (int)TribeType.Spinosaurs, new List<string>(), new List<KeywordType> { Keywords.Haste, Keywords.Amphibious })
        {
            AbilityKeys = abilityKeys
        };
        CardInstance dinosaur = new CardInstance(data, id);
        Assert.True(board.AddCardToBoard(player, dinosaur, biome, 1));
        Assert.True(dinosaur.AddTrait(Traits.Aquatic));
        return dinosaur;
    }
    private static void AddPhenomenon(BoardState board, PlayerState player, params string[] abilityKeys)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Climate test phenomenon", TestCardIDs.FromInt((int)id), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = abilityKeys
        };
        Assert.True(board.AddPhenomenonToBoard(player, new CardInstance(data, id)));
    }
}
