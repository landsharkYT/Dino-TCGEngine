using Xunit;

public sealed class DinosaurPassiveStatTests
{
    [Fact]
    public void ArmadillosuchusGainsDefenseWhileWounded()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        CardInstance armadillosuchus = AddDinosaur(board, player, BiomeType.Wetlands, new[] { "armadillosuchus-effect" });

        Assert.Equal(2, board.GetEffectiveDefense(armadillosuchus));
        Assert.True(armadillosuchus.ModifyCurrentHealthWithoutDeathResolution(-1, false));
        Assert.Equal(3, board.GetEffectiveDefense(armadillosuchus));
        Assert.Equal(2, armadillosuchus.GetCurrentDefense());
        Assert.True(armadillosuchus.ModifyCurrentHealthWithoutDeathResolution(1, false));
        Assert.Equal(2, board.GetEffectiveDefense(armadillosuchus));
    }

    [Fact]
    public void DeinonychusGrantsAtMostOneAttackBonusToFriendlyRaptorsInItsBiome()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        PlayerState opponent = new PlayerState(new Deck());
        string[] abilityKeys = new[] { "deinoychus-effect" };
        CardInstance first = AddDinosaur(board, player, BiomeType.Wetlands, abilityKeys, tribe: TribeType.Raptors);
        Assert.Equal(3, board.GetEffectiveAttack(first));

        CardInstance second = AddDinosaur(board, player, BiomeType.Wetlands, abilityKeys, tribe: TribeType.Raptors);
        CardInstance ally = AddDinosaur(board, player, BiomeType.Wetlands, tribe: TribeType.Raptors);
        CardInstance enemy = AddDinosaur(board, opponent, BiomeType.Wetlands, tribe: TribeType.Raptors);
        Assert.Equal(4, board.GetEffectiveAttack(first));
        Assert.Equal(4, board.GetEffectiveAttack(ally));
        Assert.Equal(3, board.GetEffectiveAttack(enemy));

        Assert.True(board.SendCardToTarpits(second));
        Assert.Equal(4, board.GetEffectiveAttack(ally));
        Assert.True(board.MigrateCardByEffect(first, BiomeType.Plains));
        Assert.Equal(3, board.GetEffectiveAttack(ally));
    }

    [Fact]
    public void CamarasaurusAndParasaurolophusUseTheCurrentHerd()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        KeywordType[] herd = new[] { Keywords.Herd };
        CardInstance camarasaurus = AddDinosaur(board, player, BiomeType.Tundra, new[] { "camarasaurus-effect" }, keywords: herd);
        CardInstance herbivore = AddDinosaur(board, player, BiomeType.Wetlands, traits: new[] { Traits.Herbivore });
        Assert.Equal(2, board.GetEffectiveDefense(camarasaurus));
        Assert.Equal(2, board.GetEffectiveDefense(herbivore));

        AddDinosaur(board, player, BiomeType.Tundra, new[] { "parasaurolophus-effect" }, keywords: herd);
        AddDinosaur(board, player, BiomeType.Tundra, keywords: herd);
        Assert.Equal(5, board.GetEffectiveDefense(camarasaurus));
        Assert.Equal(4, board.GetEffectiveDefense(herbivore));
        Assert.True(board.MigrateCardByEffect(herbivore, BiomeType.Plains));
        Assert.Equal(2, board.GetEffectiveDefense(herbivore));
    }

    [Fact]
    public void PachyrhinosaurusAndYutyrannusGainBonusesInTundraOrDuringIceAge()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        PlayerState opponent = new PlayerState(new Deck());
        string[] endotherm = new[] { Traits.Endotherm };
        CardInstance pachyrhinosaurus = AddDinosaur(board, player, BiomeType.Wetlands, new[] { "pachyrhinosaurus-effect" }, endotherm);
        CardInstance yutyrannus = AddDinosaur(board, player, BiomeType.Wetlands, new[] { "yutyrannus-effect" }, endotherm);
        CardInstance enemy = AddDinosaur(board, opponent, BiomeType.Tundra);
        Assert.Equal(3, board.GetEffectiveAttack(pachyrhinosaurus));
        Assert.Equal(3, board.GetEffectiveAttack(yutyrannus));
        Assert.Equal(2, board.GetEffectiveDefense(pachyrhinosaurus));

        Assert.True(board.MigrateCardByEffect(yutyrannus, BiomeType.Tundra));
        Assert.Equal(5, board.GetEffectiveAttack(yutyrannus));
        Assert.Equal(3, board.GetEffectiveDefense(yutyrannus));
        Assert.Equal(3, board.GetEffectiveDefense(pachyrhinosaurus));
        Assert.Equal(2, board.GetEffectiveDefense(enemy));

        long instanceID = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Ice Age", TestCardIDs.FromInt((int)instanceID), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey }
        };
        Assert.True(board.AddPhenomenonToBoard(player, new CardInstance(data, instanceID)));
        Assert.Equal(4, board.GetEffectiveAttack(pachyrhinosaurus));
        Assert.Equal(5, board.GetEffectiveAttack(yutyrannus));
        Assert.True(board.MigrateCardByEffect(yutyrannus, BiomeType.Wetlands));
        Assert.Equal(5, board.GetEffectiveAttack(yutyrannus));
        Assert.True(board.DestroyCurrentPhenomenon());
        Assert.Equal(3, board.GetEffectiveAttack(pachyrhinosaurus));
        Assert.Equal(3, board.GetEffectiveAttack(yutyrannus));
        Assert.Equal(2, board.GetEffectiveDefense(pachyrhinosaurus));
        Assert.True(board.MigrateCardByEffect(pachyrhinosaurus, BiomeType.Tundra));
        Assert.Equal(4, board.GetEffectiveAttack(pachyrhinosaurus));
    }

    [Fact]
    public void PostosuchusAndTorvosaurusUpdateBonusesOnMigration()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        PlayerState opponent = new PlayerState(new Deck());
        string[] carnivore = new[] { Traits.Carnivore };
        CardInstance postosuchus = AddDinosaur(board, player, BiomeType.Plains, new[] { "postosuchus-effect" }, carnivore);
        CardInstance torvosaurus = AddDinosaur(board, player, BiomeType.Wetlands, new[] { "torvosaurus-effect" }, carnivore);
        AddDinosaur(board, opponent, BiomeType.Wetlands, traits: carnivore);
        Assert.Equal(4, board.GetEffectiveAttack(postosuchus));
        Assert.Equal(4, board.GetEffectiveAttack(torvosaurus));
        Assert.Equal(3, board.GetEffectiveDefense(torvosaurus));

        Assert.True(board.MigrateCardByEffect(postosuchus, BiomeType.Wetlands));
        Assert.Equal(3, board.GetEffectiveAttack(postosuchus));
        Assert.Equal(3, board.GetEffectiveAttack(torvosaurus));
        Assert.Equal(2, board.GetEffectiveDefense(torvosaurus));
    }

    [Fact]
    public void WoollyMammothCountsEachQualifyingFriendlyDinosaurOnceAcrossBiomes()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        PlayerState opponent = new PlayerState(new Deck());
        string[] bothTraits = new[] { Traits.Herbivore, Traits.Endotherm };
        CardInstance mammoth = AddDinosaur(board, player, BiomeType.Tundra, new[] { "woolly-mammoth-effect" }, bothTraits);
        CardInstance ally = AddDinosaur(board, player, BiomeType.Wetlands, traits: bothTraits);
        AddDinosaur(board, player, BiomeType.Plains, traits: new[] { Traits.Endotherm });
        AddDinosaur(board, opponent, BiomeType.Tundra, traits: bothTraits);

        Assert.Equal(5, board.GetEffectiveAttack(mammoth));
        Assert.Equal(3, mammoth.GetCurrentAttack());
        Assert.True(board.SendCardToTarpits(ally));
        Assert.Equal(4, board.GetEffectiveAttack(mammoth));
    }

    private static CardInstance AddDinosaur(BoardState board, PlayerState player, BiomeType biome, string[]? abilityKeys = null,
        string[]? traits = null, KeywordType[]? keywords = null, TribeType tribe = TribeType.Tyrannosaurs)
    {
        long instanceID = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Passive test dinosaur", TestCardIDs.FromInt((int)instanceID), 0, 5, 3, 2, 2, -1,
            "passive-test-dinosaur", (int)tribe, traits?.ToList() ?? new List<string>(), keywords?.ToList() ?? new List<KeywordType>())
        {
            AbilityKeys = abilityKeys ?? Array.Empty<string>()
        };
        CardInstance card = new CardInstance(data, instanceID);
        Assert.True(board.AddCardToBoard(player, card, biome));
        return card;
    }
}
