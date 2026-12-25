using Xunit;

public sealed class MonsoonTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FlyingAttackUnderMonsoonRequiresEndotherm(bool endotherm)
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance attacker = PlaceDinosaur(
            game,
            active,
            BiomeType.Plains,
            flying: true,
            endotherm: endotherm);
        PlayMonsoon(game, active);
        Assert.True(game.AdvancePhase());

        Assert.Equal(
            endotherm,
            game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.Equal(endotherm, attacker.IsTapped());
        Assert.Equal(endotherm, game.CombatState.Attackers.Contains(attacker));
    }

    [Fact]
    public void NonFlyingDinosaurCanAttackDuringMonsoon()
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance attacker = PlaceDinosaur(
            game,
            active,
            BiomeType.Plains);
        PlayMonsoon(game, active);
        Assert.True(game.AdvancePhase());

        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance> { attacker }));
        Assert.Contains(attacker, game.CombatState.Attackers);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AquaticBlockerInAnotherPhysicalBiomeSharesWetlandsLane(
        bool endotherm)
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = PlaceDinosaur(
            game,
            active,
            BiomeType.Wetlands,
            aquatic: true);
        CardInstance blocker = PlaceDinosaur(
            game,
            defender,
            BiomeType.Plains,
            aquatic: true,
            endotherm: endotherm);
        PlayMonsoon(game, active);
        Assert.True(game.AdvancePhase());
        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance> { attacker }));

        Assert.NotEqual(attacker.GetCurrentBiome(), blocker.GetCurrentBiome());
        Assert.True(game.Board.IsBeached(blocker));
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.Equal(BiomeType.Plains, blocker.GetCurrentBiome());
        Assert.Contains(blocker, game.CombatState.Blockers[attacker]);

        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.Equal(4, attacker.GetCurrentHealth());
        Assert.Equal(4, blocker.GetCurrentHealth());
        Assert.Equal(40, defender.GetHealth());
    }

    [Fact]
    public void EndothermAquaticAttackerStillUsesMonsoonsWetlandsLane()
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = PlaceDinosaur(
            game,
            active,
            BiomeType.Plains,
            aquatic: true,
            amphibious: true,
            endotherm: true);
        CardInstance blocker = PlaceDinosaur(
            game,
            defender,
            BiomeType.Wetlands,
            aquatic: true);
        PlayMonsoon(game, active);
        Assert.True(game.AdvancePhase());

        Assert.False(game.Board.IsBeached(attacker));
        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.NotEqual(attacker.GetCurrentBiome(), blocker.GetCurrentBiome());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WetlandsAquaticRestrictionAppliesToEffectiveLane(
        bool blockerHasAmphibious)
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = PlaceDinosaur(
            game,
            active,
            BiomeType.Wetlands);
        CardInstance blocker = PlaceDinosaur(
            game,
            defender,
            BiomeType.Plains,
            aquatic: true,
            amphibious: blockerHasAmphibious);
        PlayMonsoon(game, active);
        Assert.True(game.AdvancePhase());
        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance> { attacker }));

        Assert.Equal(
            blockerHasAmphibious,
            game.DeclareBlocker(defender, attacker, blocker));
        Assert.Equal(
            blockerHasAmphibious,
            game.CombatState.Blockers[attacker].Contains(blocker));
    }

    [Fact]
    public void NonAquaticDinosaurInAnotherBiomeDoesNotJoinMonsoonsLane()
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = PlaceDinosaur(
            game,
            active,
            BiomeType.Wetlands,
            aquatic: true);
        CardInstance blocker = PlaceDinosaur(
            game,
            defender,
            BiomeType.Plains,
            amphibious: true);
        PlayMonsoon(game, active);
        Assert.True(game.AdvancePhase());
        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance> { attacker }));

        Assert.False(game.DeclareBlocker(defender, attacker, blocker));
        Assert.False(blocker.IsTapped());
        Assert.Empty(game.CombatState.Blockers[attacker]);
    }

    [Fact]
    public void AquaticBlockerMigratingAfterDeclarationLeavesCombat()
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = PlaceDinosaur(
            game,
            active,
            BiomeType.Wetlands,
            aquatic: true);
        CardInstance blocker = PlaceDinosaur(
            game,
            defender,
            BiomeType.Plains,
            aquatic: true);
        PlayMonsoon(game, active);
        Assert.True(game.AdvancePhase());
        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.Equal(BiomeType.Plains, game.CombatState.CombatBiomes[blocker]);

        Assert.True(game.Board.MigrateCardByEffect(blocker, BiomeType.Wetlands));
        Assert.Equal(BiomeType.Wetlands, blocker.GetCurrentBiome());
        Assert.True(game.ResolveCombat());

        Assert.Equal(5, attacker.GetCurrentHealth());
        Assert.Equal(5, blocker.GetCurrentHealth());
        Assert.Equal(40, defender.GetHealth());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReplacingOrDestroyingMonsoonRestoresOrdinaryCombatRules(
        bool replace)
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance flying = PlaceDinosaur(
            game,
            active,
            BiomeType.Plains,
            flying: true);
        CardInstance aquaticAttacker = PlaceDinosaur(
            game,
            active,
            BiomeType.Wetlands,
            aquatic: true);
        CardInstance aquaticBlocker = PlaceDinosaur(
            game,
            defender,
            BiomeType.Plains,
            aquatic: true);
        CardInstance monsoon = PlayMonsoon(game, active);

        Assert.False(game.CombatResolver.CanAttack(flying, game.GetTurnCount));
        Assert.True(game.CombatResolver.CanBlock(
            aquaticBlocker,
            aquaticAttacker,
            active,
            game.GetTurnCount));

        if (replace)
        {
            CardInstance replacement = CreatePhenomenon();
            Assert.True(replacement.SendToHand());
            Assert.True(active.Hand.Push(replacement));
            Assert.True(active.AddBiomass(1));
            Assert.True(game.PlayCard(active, replacement, BiomeType.None));
        }
        else
        {
            Assert.True(game.Board.DestroyCurrentPhenomenon());
        }

        Assert.Equal(CardZones.Tarpits, monsoon.GetCurrentZoneName());
        Assert.True(game.CombatResolver.CanAttack(flying, game.GetTurnCount));
        Assert.False(game.CombatResolver.CanBlock(
            aquaticBlocker,
            aquaticAttacker,
            active,
            game.GetTurnCount));
        Assert.True(game.AdvancePhase());
        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance> { flying, aquaticAttacker }));
        Assert.False(game.DeclareBlocker(
            defender,
            aquaticAttacker,
            aquaticBlocker));
    }

    [Fact]
    public void MonsoonDoesNotPermitAquaticLandEntryOrRemoveBeached()
    {
        GameInstance game = BeachedTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance existingLandDinosaur = PlaceDinosaur(
            game,
            active,
            BiomeType.Plains);
        Assert.True(existingLandDinosaur.AddTrait(Traits.Aquatic));
        CardInstance aquaticFromDeck = BeachedTestFixtures.Dinosaur(
            BeachedTestFixtures.NextInstanceId(),
            traits: new[] { Traits.Aquatic });
        PlayMonsoon(game, active);

        Assert.False(game.Board.AddCardToBoard(
            active,
            aquaticFromDeck,
            BiomeType.Plains));
        Assert.Equal(CardZones.Deck, aquaticFromDeck.GetCurrentZoneName());
        Assert.DoesNotContain(aquaticFromDeck, game.Board.GetCardsInPlay());
        Assert.True(game.Board.IsBeached(existingLandDinosaur));
        Assert.Equal(BiomeType.Plains, existingLandDinosaur.GetCurrentBiome());
        Assert.False(game.CombatResolver.CanAttack(
            existingLandDinosaur,
            game.GetTurnCount));
    }

    private static CardInstance PlaceDinosaur(
        GameInstance game,
        PlayerState owner,
        BiomeType biome,
        bool aquatic = false,
        bool flying = false,
        bool endotherm = false,
        bool amphibious = false)
    {
        List<string> traits = new List<string>();
        if (flying)
        {
            traits.Add(Traits.Flying);
        }
        if (endotherm)
        {
            traits.Add(Traits.Endotherm);
        }
        if (aquatic && biome == BiomeType.Wetlands)
        {
            traits.Add(Traits.Aquatic);
        }

        List<KeywordType> keywords = new List<KeywordType> { Keywords.Haste };
        if (amphibious)
        {
            keywords.Add(Keywords.Amphibious);
        }
        CardInstance dinosaur = BeachedTestFixtures.Dinosaur(
            BeachedTestFixtures.NextInstanceId(),
            traits: traits,
            keywords: keywords);
        Assert.True(game.Board.AddCardToBoard(owner, dinosaur, biome));
        if (aquatic && biome != BiomeType.Wetlands)
        {
            // The dinosaur entered legally before gaining Aquatic on land.
            Assert.True(dinosaur.AddTrait(Traits.Aquatic));
        }
        Assert.False(dinosaur.IsTapped());
        return dinosaur;
    }

    private static CardInstance PlayMonsoon(GameInstance game, PlayerState active)
    {
        CardInstance monsoon = CreatePhenomenon(
            BuiltInPhenomenonEffectRegistry.MonsoonAbilityKey);
        Assert.True(monsoon.SendToHand());
        Assert.True(active.Hand.Push(monsoon));
        Assert.True(active.AddBiomass(1));
        Assert.True(game.PlayCard(active, monsoon, BiomeType.None));
        Assert.Same(monsoon, game.Board.CurrentPhenomenon);
        return monsoon;
    }

    private static CardInstance CreatePhenomenon(string? abilityKey = null)
    {
        long instanceId = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(
            "Monsoon test Phenomenon",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Phenomenon)
        {
            AbilityKeys = abilityKey == null
                ? new List<string>()
                : new List<string> { abilityKey }
        };
        return new CardInstance(data, instanceId);
    }
}
