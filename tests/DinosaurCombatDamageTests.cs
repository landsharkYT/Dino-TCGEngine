using Xunit;

public sealed class DinosaurCombatDamageTests
{
    [Theory]
    [InlineData("anurognathus-effect", false)]
    [InlineData("archaeopteryx-effect", false)]
    [InlineData("beelzubufo-effect", false)]
    [InlineData("beelzubufo-effect", true)]
    public void CombatDamageDestroysSwarmAdaptationsUnlessTargetHasThickHide(string abilityKey, bool thickHide)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, new[] { abilityKey }, attack: 3);
        KeywordType[] targetKeywords = thickHide ? new[] { Keywords.ThickHide } : Array.Empty<KeywordType>();
        CardInstance target = AddDinosaur(game, defender, Array.Empty<string>(), targetKeywords, health: 12, attack: 0, defense: 0);
        CardInstance ordinary = AdaptationAbilityTestFixtures.Attach(game, defender, target);

        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData swarmData = new EffectCardData("Swarm test Adaptation", TestCardIDs.FromInt((int)id), 1, -1, CardType.Adaptation)
        {
            Traits = new[] { Traits.Swarm }
        };
        CardInstance swarm = new CardInstance(swarmData, id);
        Assert.True(swarm.SendToHand());
        Assert.True(defender.Hand.Push(swarm));
        Assert.True(game.Board.AttachAdaptation(defender, target, swarm));

        DeclareBlockedAttack(game, active, defender, attacker, target);
        Assert.True(game.ResolveCombat());

        Assert.Equal(9, target.GetCurrentHealth());
        Assert.True(game.Board.IsCardInPlay(target));
        Assert.Contains(ordinary, target.GetAttachedCards());
        Assert.Same(defender, game.Board.GetController(ordinary));
        if (thickHide)
        {
            Assert.Contains(swarm, target.GetAttachedCards());
            Assert.Same(defender, game.Board.GetController(swarm));
            Assert.DoesNotContain(swarm, defender.Tarpits.GetCards());
            return;
        }

        Assert.Same(ordinary, Assert.Single(target.GetAttachedCards()));
        Assert.Equal(CardZones.Tarpits, swarm.GetCurrentZoneName());
        Assert.Contains(swarm, defender.Tarpits.GetCards());
        Assert.DoesNotContain(swarm, active.Tarpits.GetCards());
        Assert.Null(game.Board.GetController(swarm));
    }
    [Theory]
    [InlineData(false, 12)]
    [InlineData(true, 11)]
    public void BlockingPunctureIgnoresAttackerDefense(bool blockerHasPuncture, int expectedAttackerHealth)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, Array.Empty<string>(), health: 12, attack: 1, defense: 1);

        KeywordType[] blockerKeywords = Array.Empty<KeywordType>();
        if (blockerHasPuncture)
        {
            blockerKeywords = new[] { Keywords.Puncture };
        }

        CardInstance blocker = AddDinosaur(game, defender, Array.Empty<string>(), blockerKeywords, health: 12, attack: 1, defense: 2);
        DeclareBlockedAttack(game, active, defender, attacker, blocker);

        Assert.True(game.ResolveCombat());
        Assert.Equal(expectedAttackerHealth, attacker.GetCurrentHealth());
        Assert.Equal(12, blocker.GetCurrentHealth());
    }
    [Theory]
    [InlineData("irritator-effect", 3, 4, 6)]
    [InlineData("irritator-effect", 4, 4, 1)]
    [InlineData("livyatan-effect", 7, 4, 5)]
    [InlineData("livyatan-effect", 6, 4, 1)]
    [InlineData("tyrannosaurus-rex-effect", 3, 4, 3)]
    [InlineData("tyrannosaurus-rex-effect", 3, 1, 5)]
    public void DefenseOverridesApplyOnlyToTheAttackingDinosaur(string abilityKey, int blockerSize, int blockerDefense, int expectedDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, new[] { abilityKey }, attack: 5, defense: 4);
        CardInstance blocker = AddDinosaur(game, defender, new[] { "irritator-effect" }, health: 12, attack: 5, defense: blockerDefense, size: blockerSize);
        DeclareBlockedAttack(game, active, defender, attacker, blocker);

        Assert.True(game.ResolveCombat());
        Assert.Equal(12 - expectedDamage, blocker.GetCurrentHealth());
        Assert.Equal(11, attacker.GetCurrentHealth());
        Assert.Equal(blockerDefense, blocker.GetCurrentDefense());
    }
    [Fact]
    public void OrdinaryDoubleStrikeLocksBonusesUsingBothPrintedAndEffectiveDefense()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, new[] { "machimosaurus-effect", "helicoprion-effect", "liopleurodon-effect" }, new[] { Keywords.DoubleStrike, new KeywordType(Keywords.Crush.Name, 2) });
        CardInstance blocker = AddDinosaur(game, defender, Array.Empty<string>(), health: 14, defense: 2);
        DeclareBlockedAttack(game, active, defender, attacker, blocker);

        Assert.True(game.ResolveCombat());
        Assert.Equal(2, blocker.GetPrintedDefense());
        Assert.Equal(0, blocker.GetCurrentDefense());
        Assert.Equal(7, blocker.GetCurrentHealth());
    }
    [Fact]
    public void DoubleStrikeStampedeUsesTropeognathusBonusOnceAndIncludesBlockerBonus()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, new[] { "tropeognathus-effect" }, new[] { Keywords.DoubleStrike, Keywords.Stampede }, attack: 8);
        Assert.True(attacker.AddTrait(Traits.Herbivore));
        CardInstance blocker = AddDinosaur(game, defender, new[] { "hatzegopteryx-effect" }, health: 7, defense: 0);
        DeclareBlockedAttack(game, active, defender, attacker, blocker);

        Assert.True(game.ResolveCombat());
        Assert.Contains(blocker, defender.Tarpits.GetCards());
        Assert.Equal(37, defender.GetHealth());
        Assert.Equal(9, attacker.GetCurrentHealth());
        Assert.Equal((attacker, blocker), Assert.Single(game.CombatState.TropeognathusBonusTargets));
        Assert.True(game.AdvancePhase());
        Assert.Empty(game.CombatState.TropeognathusBonusTargets);
    }
    [Theory]
    [InlineData(false, false, 6)]
    [InlineData(false, true, 4)]
    [InlineData(true, true, 5)]
    public void BlockingTarbosaurusReducesGrappledAttackersStampedePoolWhileInCombat(bool doubleStrike, bool grapple, int playerDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, Array.Empty<string>(), new[] { Keywords.Stampede }, attack: 10);
        CardInstance tarbosaurus = AddDinosaur(game, defender, new[] { "tarbosaurus-effect" }, new[] { Keywords.Grappler }, health: 4, defense: 0, size: 4);
        if (doubleStrike)
        {
            Assert.True(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1));
        }
        CardInstance? grappleTarget = null;
        if (grapple)
        {
            grappleTarget = attacker;
        }

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, tarbosaurus, grappleTarget));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());

        Assert.Contains(tarbosaurus, defender.Tarpits.GetCards());
        Assert.Equal(40 - playerDamage, defender.GetHealth());
        Assert.Equal(10, game.Board.GetEffectiveAttack(attacker));
    }
    [Theory]
    [InlineData(5, 5)]
    [InlineData(1, 2)]
    public void AttackingTarbosaurusReducesGrappledBlockersAttackBeforeDamageBonuses(int blockerAttack, int expectedDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance tarbosaurus = AddDinosaur(game, active, new[] { "tarbosaurus-effect" }, new[] { Keywords.Grappler }, defense: 0, size: 4);
        CardInstance blocker = AddDinosaur(game, defender, new[] { "hatzegopteryx-effect" }, attack: blockerAttack);
        Assert.True(tarbosaurus.AddTrait(Traits.Herbivore));
        DeclareBlockedAttack(game, active, defender, tarbosaurus, blocker);
        Assert.True(game.Board.ResolveGrappler(tarbosaurus, blocker, game.GetTurnCount));

        Assert.True(game.ResolveCombat());
        Assert.Equal(12 - expectedDamage, tarbosaurus.GetCurrentHealth());
        Assert.Equal(blockerAttack, game.Board.GetEffectiveAttack(blocker));
    }
    [Theory]
    [InlineData(TribeType.Arthropods, 3)]
    [InlineData(TribeType.Tyrannosaurs, 1)]
    public void BeelzubufoDealsBonusCombatDamageAgainstTheArthropodTribe(TribeType blockerTribe, int expectedDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance beelzubufo = AddDinosaur(game, active, new[] { "beelzubufo-effect" });
        CardInstance blocker = AddDinosaur(game, defender, Array.Empty<string>(), tribe: blockerTribe);
        DeclareBlockedAttack(game, active, defender, beelzubufo, blocker);

        Assert.True(game.ResolveCombat());
        Assert.Equal(12 - expectedDamage, blocker.GetCurrentHealth());
    }
    [Theory]
    [InlineData(4, false, 12, 0)]
    [InlineData(5, true, 12, 0)]
    [InlineData(5, false, 12, 3)]
    [InlineData(4, false, 1, 0)]
    public void AttackingElasmosaurusPreventsSmallOrFlyingBlockerDamageAndItsTriggers(int blockerSize, bool flying, int blockerHealth, int expectedDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance elasmosaurus = AddDinosaur(game, active, new[] { "elasmosaurus-effect" });
        CardInstance blocker = AddDinosaur(game, defender, Array.Empty<string>(), new[] { Keywords.Venomous }, health: blockerHealth, attack: 5, defense: 0, size: blockerSize);
        if (flying)
        {
            Assert.True(blocker.AddTrait(Traits.Flying));
        }
        DeclareBlockedAttack(game, active, defender, elasmosaurus, blocker);

        Assert.True(game.ResolveCombat());
        Assert.Equal(12 - expectedDamage, elasmosaurus.GetCurrentHealth());
        Assert.Equal(expectedDamage > 0, elasmosaurus.HasCounter(Counters.Poison.Name));
        Assert.Equal(blockerHealth == 1, defender.Tarpits.Contains(blocker));
    }
    [Theory]
    [InlineData(2, true, 4, 0)]
    [InlineData(1, false, 4, 0)]
    [InlineData(2, false, 3, 3)]
    public void AttackingMeganeuropsisGainsAttackAndPreventsDamageFromQualifyingBlockers(int blockerSize, bool flying, int damageToBlocker, int damageToAttacker)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, new[] { "meganeuropsis-effect" });
        CardInstance blocker = AddDinosaur(game, defender, Array.Empty<string>(), attack: 5, defense: 0, size: blockerSize);
        if (flying)
        {
            Assert.True(blocker.AddTrait(Traits.Flying));
        }
        DeclareBlockedAttack(game, active, defender, attacker, blocker);

        Assert.True(game.ResolveCombat());

        Assert.Equal(12 - damageToBlocker, blocker.GetCurrentHealth());
        Assert.Equal(12 - damageToAttacker, attacker.GetCurrentHealth());
    }
    [Theory]
    [InlineData(2, 7)]
    [InlineData(1, 10)]
    public void MeganeuropsisGainsOneAttackAgainstMultipleBlockersAndStillTakesSpikedDamage(int secondBlockerSize, int expectedAttackerHealth)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, new[] { "meganeuropsis-effect" }, new[] { Keywords.Fearsome });
        CardInstance firstBlocker = AddDinosaur(game, defender, Array.Empty<string>(), new[] { Keywords.Spiked }, attack: 5, defense: 0, size: 1);
        CardInstance secondBlocker = AddDinosaur(game, defender, Array.Empty<string>(), attack: 5, defense: 0, size: secondBlockerSize);
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, firstBlocker));
        Assert.True(game.ProposeBlock(defender, attacker, secondBlocker));
        Assert.True(game.CommitProposedBlocks(defender));
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(10, attacker.GetCurrentHealth());
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.ResolveCombat());

        Assert.Equal(8, firstBlocker.GetCurrentHealth());
        Assert.Equal(12, secondBlocker.GetCurrentHealth());
        Assert.Equal(expectedAttackerHealth, attacker.GetCurrentHealth());
    }
    [Fact]
    public void BlockingElasmosaurusTakesDamageFromASmallFlyingAttacker()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, Array.Empty<string>(), attack: 5, size: 4);
        Assert.True(attacker.AddTrait(Traits.Flying));
        CardInstance elasmosaurus = AddDinosaur(game, defender, new[] { "elasmosaurus-effect" }, new[] { Keywords.Reach });
        DeclareBlockedAttack(game, active, defender, attacker, elasmosaurus);

        Assert.True(game.ResolveCombat());
        Assert.Equal(9, elasmosaurus.GetCurrentHealth());
    }
    [Theory]
    [InlineData(BiomeType.Tundra, true, 3, 0)]
    [InlineData(BiomeType.Tundra, false, 3, 2)]
    [InlineData(BiomeType.Wetlands, true, 2, 3)]
    public void SimosuchusGainsDefenseAndPreventsFlyingCombatDamageOutsideWetlands(BiomeType biome, bool flying, int expectedDefense, int expectedDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, Array.Empty<string>(), new[] { Keywords.Venomous }, attack: 5, biome: biome);
        if (flying)
        {
            Assert.True(attacker.AddTrait(Traits.Flying));
        }
        CardInstance simosuchus = AddDinosaur(game, defender, new[] { "simosuchus-effect" }, new[] { Keywords.Reach }, biome: biome);
        Assert.Equal(expectedDefense, game.Board.GetEffectiveDefense(simosuchus));
        DeclareBlockedAttack(game, active, defender, attacker, simosuchus);

        Assert.True(game.ResolveCombat());
        Assert.Equal(12 - expectedDamage, simosuchus.GetCurrentHealth());
        Assert.Equal(expectedDamage > 0, simosuchus.HasCounter(Counters.Poison.Name));
    }
    [Theory]
    [InlineData(false, false, false, 3, 2)]
    [InlineData(true, false, false, 2, 3)]
    [InlineData(true, true, false, 2, 3)]
    [InlineData(true, true, true, 2, 3)]
    public void ShunosaurusCrushReducesAttackersDefenseBeforeDamageAndOnlyOnTheFirstHit(bool shunosaurus, bool doubleStrike, bool stampede, int expectedDefense, int expectedDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, Array.Empty<string>(), attack: 8, defense: 3);
        if (doubleStrike)
        {
            Assert.True(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1));
        }
        if (stampede)
        {
            Assert.True(attacker.AddKeyword(Keywords.Stampede.Name, 1));
        }
        string[] blockerAbilityKeys = Array.Empty<string>();
        if (shunosaurus)
        {
            blockerAbilityKeys = new[] { "shunosaurus-effect" };
        }
        CardInstance blocker = AddDinosaur(game, defender, blockerAbilityKeys, new[] { new KeywordType(Keywords.Crush.Name, 1) }, attack: 5);
        DeclareBlockedAttack(game, active, defender, attacker, blocker);
        Assert.Equal(3, attacker.GetCurrentDefense());

        Assert.True(game.ResolveCombat());

        Assert.Equal(expectedDefense, attacker.GetCurrentDefense());
        Assert.Equal(12 - expectedDamage, attacker.GetCurrentHealth());
    }
    [Theory]
    [InlineData(true, false, false, 3)]
    [InlineData(false, false, false, 3)]
    [InlineData(true, true, false, 2)]
    [InlineData(false, true, false, 2)]
    [InlineData(true, false, true, 4)]
    [InlineData(false, false, true, 4)]
    [InlineData(true, true, true, 4)]
    [InlineData(false, true, true, 4)]
    public void PulmonoscorpiusDamageTriggersRespectThickHide(bool pulmonoscorpiusAttacks, bool doubleStrike, bool thickHide, int expectedAttack)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        PlayerState sourceController = active;
        PlayerState targetController = defender;
        int turnsUntilOpponentsTurn = 1;
        if (!pulmonoscorpiusAttacks)
        {
            (sourceController, targetController) = (defender, active);
            turnsUntilOpponentsTurn = 2;
        }
        CardInstance pulmonoscorpius = AddDinosaur(game, sourceController, new[] { "pulmonoscorpius-effect" }, new[] { Keywords.Venomous }, attack: 5);
        CardInstance target = AddDinosaur(game, targetController, Array.Empty<string>(), attack: 4);
        if (thickHide)
        {
            Assert.True(target.AddKeyword(Keywords.ThickHide.Name, 1));
        }
        if (doubleStrike)
        {
            Assert.True(pulmonoscorpius.AddKeyword(Keywords.DoubleStrike.Name, 1));
        }
        CardInstance attacker = pulmonoscorpius;
        CardInstance blocker = target;
        if (!pulmonoscorpiusAttacks)
        {
            (attacker, blocker) = (target, pulmonoscorpius);
        }
        DeclareBlockedAttack(game, active, defender, attacker, blocker);

        Assert.True(game.ResolveCombat());
        Assert.Equal(9, target.GetCurrentHealth());
        Assert.Equal(expectedAttack, target.GetCurrentAttack());
        Assert.Equal(!thickHide, target.HasCounter(Counters.Poison.Name));

        for (int turnsFinished = 0; turnsFinished <= turnsUntilOpponentsTurn; turnsFinished++)
        {
            if (turnsFinished > 0)
            {
                Assert.True(game.AdvancePhase());
                Assert.True(game.AdvancePhase());
                Assert.True(game.AdvancePhase());
                Assert.True(GameTestSetup.AdvanceToCombat(game));
                Assert.True(game.DeclareAttackers(game.GetActivePlayer()!, new List<CardInstance>()));
                GameTestSetup.CloseEmptyResponseWindow(game);
                Assert.True(game.FinishBlockerDeclaration());
                GameTestSetup.CloseEmptyResponseWindow(game);
                Assert.True(game.ResolveCombat());
            }
            Assert.True(game.AdvancePhase());
            Assert.True(game.AdvancePhase());
            Assert.Equal(expectedAttack, target.GetCurrentAttack());
            GameTestSetup.DiscardDownToNine(game);
            Assert.True(game.AdvancePhase());
        }
        Assert.Same(sourceController, game.GetActivePlayer());
        Assert.Equal(4, target.GetCurrentAttack());
    }
    [Theory]
    [InlineData("unblocked", true, BiomeType.Plains, 4, 0)]
    [InlineData("unblocked", true, BiomeType.Tundra, 3, 0)]
    [InlineData("unblocked", false, BiomeType.Plains, 3, 0)]
    [InlineData("blocked", true, BiomeType.Plains, 0, 4)]
    [InlineData("double strike", true, BiomeType.Plains, 0, 4)]
    [InlineData("stampede", true, BiomeType.Plains, 4, 0)]
    public void AquilopsGainsAttackFromAnotherFriendlyHerbivoreInItsBiome(string combat, bool friendly, BiomeType herbivoreBiome, int playerDamage, int blockerDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance aquilops = AddDinosaur(game, active, new[] { "aquilops-effect" }, biome: BiomeType.Plains);
        Assert.True(aquilops.AddTrait(Traits.Herbivore));
        PlayerState herbivoreController = defender;
        if (friendly)
        {
            herbivoreController = active;
        }
        CardInstance herbivore = AddDinosaur(game, herbivoreController, Array.Empty<string>(), biome: herbivoreBiome);
        Assert.True(herbivore.AddTrait(Traits.Herbivore));
        if (combat == "double strike")
        {
            Assert.True(aquilops.AddKeyword(Keywords.DoubleStrike.Name, 1));
        }
        if (combat == "stampede")
        {
            Assert.True(aquilops.AddKeyword(Keywords.Stampede.Name, 1));
        }
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { aquilops }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        CardInstance blocker = AddDinosaur(game, defender, Array.Empty<string>(), attack: 0, defense: 0, biome: BiomeType.Plains);
        if (combat != "unblocked")
        {
            Assert.True(game.DeclareBlocker(defender, aquilops, blocker));
        }
        Assert.True(game.FinishBlockerDeclaration());
        if (combat == "stampede")
        {
            Assert.True(game.Board.SendCardToTarpits(blocker));
        }

        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.Equal(40 - playerDamage, defender.GetHealth());
        Assert.Equal(12 - blockerDamage, blocker.GetCurrentHealth());
        Assert.Equal(3, game.Board.GetEffectiveAttack(aquilops));
    }
    [Fact]
    public void AquilopsDoesNotGainAttackWhileBlocking()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, Array.Empty<string>(), attack: 1, defense: 0);
        CardInstance aquilops = AddDinosaur(game, defender, new[] { "aquilops-effect" });
        CardInstance herbivore = AddDinosaur(game, defender, Array.Empty<string>());
        Assert.True(herbivore.AddTrait(Traits.Herbivore));
        DeclareBlockedAttack(game, active, defender, attacker, aquilops);

        Assert.True(game.ResolveCombat());
        Assert.Equal(9, attacker.GetCurrentHealth());
    }
    private static void DeclareBlockedAttack(GameInstance game, PlayerState active, PlayerState defender, CardInstance attacker, CardInstance blocker)
    {
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    private static CardInstance AddDinosaur(GameInstance game, PlayerState controller, string[] abilityKeys, KeywordType[]? keywords = null, int health = 12, int attack = 3, int defense = 2, int size = 2, TribeType tribe = TribeType.Tyrannosaurs, BiomeType biome = BiomeType.Tundra)
    {
        long instanceID = BeachedTestFixtures.NextInstanceId();
        List<KeywordType> cardKeywords = new List<KeywordType> { Keywords.Haste };
        if (keywords != null)
        {
            cardKeywords.AddRange(keywords);
        }
        DinoCardData data = new DinoCardData("Combat damage test dinosaur", TestCardIDs.FromInt((int)instanceID), 0, health, attack, defense, size, -1, "combat-damage-test-dinosaur", (int)tribe, new List<string>(), cardKeywords)
        {
            AbilityKeys = abilityKeys
        };
        CardInstance card = new CardInstance(data, instanceID);
        Assert.True(game.Board.AddCardToBoard(controller, card, biome, Math.Max(1, game.GetTurnCount - 1)));
        return card;
    }
}
