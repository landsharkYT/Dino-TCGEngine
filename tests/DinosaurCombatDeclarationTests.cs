using Xunit;

public sealed class DinosaurCombatDeclarationTests
{
    [Fact]
    public void ApatosaurusAttackOpensPriorityBeforeBlockersAndDamagesEnemiesInItsDeclarationBiome()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Tundra, new[] { "apatosaurus-effect" }, new[] { Keywords.Haste });
        CardInstance ally = AddDinosaur(game, active, BiomeType.Tundra, Array.Empty<string>());
        CardInstance blocker = AddDinosaur(game, defender, BiomeType.Tundra, Array.Empty<string>());
        CardInstance lethalTarget = AddDinosaur(game, defender, BiomeType.Tundra, Array.Empty<string>(), health: 1);
        CardInstance otherBiome = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>());
        Assert.True(blocker.UntapCard());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.Same(active, game.GetPriorityPlayer());
        Assert.Equal(5, blocker.GetCurrentHealth());
        Assert.False(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.Board.SendCardToTarpits(attacker));
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(4, blocker.GetCurrentHealth());
        Assert.Contains(lethalTarget, defender.Tarpits.GetCards());
        Assert.Equal(5, ally.GetCurrentHealth());
        Assert.Equal(5, otherBiome.GetCurrentHealth());
        Assert.True(game.FinishBlockerDeclaration());
    }
    [Theory]
    [InlineData(3, 3)]
    [InlineData(4, 2)]
    public void DefenderTriggersResolveBeforeTylosaurusWeakensBothBlockersOnce(int attackerSize, int spikedDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Tundra, new[] { "tylosaurus-effect" }, new[] { Keywords.Haste, Keywords.Fearsome }, health: 8, size: attackerSize);
        Assert.True(attacker.AddTrait(Traits.Flying));
        CardInstance firstBlocker = AddDinosaur(game, defender, BiomeType.Tundra, new[] { "amargasaurus-effect" }, new[] { Keywords.Reach });
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Tundra, new[] { "kentrosaurus-effect", "sauropelta-effect" }, new[] { Keywords.Reach, Keywords.Spiked });
        Assert.True(firstBlocker.UntapCard());
        Assert.True(secondBlocker.UntapCard());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, firstBlocker));
        Assert.False(game.FinishBlockerDeclaration());
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(2, game.CombatState.PendingBlockDeclarationEffects.Count);
        Assert.True(game.DeclareBlocker(defender, attacker, secondBlocker));
        Assert.Equal(8, attacker.GetCurrentHealth());

        Assert.True(game.FinishBlockerDeclaration());
        Assert.Same(active, game.GetPriorityPlayer());
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.False(game.ResolveCombat());

        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(8 - spikedDamage, attacker.GetCurrentHealth());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.True(attacker.HasCounter(Counters.Bleed.Name));
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(6 - spikedDamage, attacker.GetCurrentHealth());
        Assert.Equal(3, firstBlocker.GetCurrentAttack());
        Assert.Equal(3, secondBlocker.GetCurrentAttack());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(1, firstBlocker.GetCurrentAttack());
        Assert.Equal(1, secondBlocker.GetCurrentAttack());
        Assert.False(game.IsResponseWindowOpen());
        Assert.True(game.ResolveCombat());
    }
    [Theory]
    [InlineData("deinosuchus-effect", 5, Traits.Herbivore)]
    [InlineData("deinosuchus-effect", 6, Traits.Aquatic)]
    [InlineData("fasolasuchus-effect", 6, Traits.Omnivore)]
    public void NonqualifyingBlockerDoesNotQueueAttackBonus(string abilityKey, int blockerSize, string blockerTrait)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Wetlands, new[] { abilityKey }, new[] { Keywords.Haste, Keywords.Amphibious });
        CardInstance blocker = AddDinosaur(game, defender, BiomeType.Wetlands, Array.Empty<string>(), size: blockerSize);
        Assert.True(blocker.AddTrait(blockerTrait));
        Assert.True(blocker.UntapCard());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.True(game.FinishBlockerDeclaration());
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(3, attacker.GetCurrentAttack());
    }
    [Theory]
    [InlineData("deinosuchus-effect", 6, Traits.Carnivore)]
    [InlineData("fasolasuchus-effect", 2, Traits.Herbivore)]
    public void LaterQualifyingBlockersQueueOneAttackBonusThatLastsThroughCleanup(string abilityKey, int qualifyingSize, string qualifyingTrait)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Wetlands, new[] { abilityKey }, new[] { Keywords.Haste, Keywords.Fearsome }, health: 8);
        CardInstance firstBlocker = AddDinosaur(game, defender, BiomeType.Wetlands, Array.Empty<string>());
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Wetlands, Array.Empty<string>(), size: qualifyingSize);
        CardInstance thirdBlocker = AddDinosaur(game, defender, BiomeType.Wetlands, Array.Empty<string>(), size: qualifyingSize);
        Assert.True(secondBlocker.AddTrait(qualifyingTrait));
        Assert.True(thirdBlocker.AddTrait(qualifyingTrait));
        Assert.True(firstBlocker.UntapCard());
        Assert.True(secondBlocker.UntapCard());
        Assert.True(thirdBlocker.UntapCard());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, firstBlocker));
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.True(game.DeclareBlocker(defender, attacker, secondBlocker));
        Assert.Single(game.CombatState.PendingBlockDeclarationEffects);
        Assert.True(game.DeclareBlocker(defender, attacker, thirdBlocker));
        Assert.Single(game.CombatState.PendingBlockDeclarationEffects);
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(3, attacker.GetCurrentAttack());

        Assert.True(game.FinishBlockerDeclaration());
        Assert.False(game.ResolveCombat());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(5, attacker.GetCurrentAttack());

        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.Empty(game.CombatState.TriggeredBlockAbilities);
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
        Assert.Equal(5, attacker.GetCurrentAttack());
        Assert.True(game.AdvancePhase());
        Assert.Equal(3, attacker.GetCurrentAttack());
    }
    private static CardInstance AddDinosaur(GameInstance game, PlayerState controller, BiomeType biome, string[] abilityKeys, KeywordType[]? keywords = null, int health = 5, int size = 2)
    {
        long instanceID = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Combat declaration test dinosaur", TestCardIDs.FromInt((int)instanceID), 0, health, 3, 2, size, -1, "combat-declaration-test-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), keywords?.ToList() ?? new List<KeywordType>())
        {
            AbilityKeys = abilityKeys
        };
        CardInstance card = new CardInstance(data, instanceID);
        Assert.True(game.Board.AddCardToBoard(controller, card, biome));
        return card;
    }
}
