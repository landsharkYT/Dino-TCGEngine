using Xunit;

public sealed class WaterspoutTests
{
    [Fact]
    public void PlayingWaterspoutGrantsExistingAquaticsAndNotOtherDinosaurs()
    {
        GameInstance game = NewGame(out PlayerState active, out PlayerState opponent);
        CardInstance ownAquatic = Place(game, active, BiomeType.Wetlands, aquatic: true);
        CardInstance opposingAquatic = Place(game, opponent, BiomeType.Wetlands, aquatic: true);
        CardInstance ordinary = Place(game, active, BiomeType.Plains);
        CardInstance waterspout = PlayWaterspout(game, active);

        Assert.Same(waterspout, game.Board.CurrentPhenomenon);
        Assert.Equal(CardZones.InPlay, waterspout.GetCurrentZoneName());
        Assert.DoesNotContain(waterspout, game.Board.GetCardsInPlay());
        foreach (CardInstance aquatic in new[] { ownAquatic, opposingAquatic })
        {
            Assert.True(aquatic.HasKeyword(Keywords.Amphibious.Name));
            Assert.True(aquatic.HasKeyword(Keywords.Reach.Name));
            Assert.Equal(1, aquatic.GetKeywordLevel(Keywords.Amphibious.Name));
            Assert.Equal(1, aquatic.GetKeywordLevel(Keywords.Reach.Name));
        }
        Assert.False(ordinary.HasKeyword(Keywords.Amphibious.Name));
        Assert.False(ordinary.HasKeyword(Keywords.Reach.Name));
    }
    [Fact]
    public void AquaticEnteringDuringWaterspoutGainsGrantsAndNonAquaticDoesNot()
    {
        GameInstance game = NewGame(out PlayerState active, out PlayerState opponent);
        PlayWaterspout(game, active);

        CardInstance aquatic = Place(game, opponent, BiomeType.Scorched_Earth, aquatic: true);
        CardInstance ordinary = Place(game, active, BiomeType.Scorched_Earth);

        Assert.True(aquatic.HasKeyword(Keywords.Amphibious.Name));
        Assert.True(aquatic.HasKeyword(Keywords.Reach.Name));
        Assert.False(game.Board.IsBeached(aquatic));
        Assert.False(ordinary.HasKeyword(Keywords.Amphibious.Name));
        Assert.False(ordinary.HasKeyword(Keywords.Reach.Name));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReplacingOrDestroyingWaterspoutRemovesOnlyItsGrants(bool replace)
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        CardInstance granted = Place(game, active, BiomeType.Wetlands, aquatic: true);
        CardInstance printed = Place(game, active, BiomeType.Wetlands, aquatic: true, keywords: new[] { Keywords.Amphibious, Keywords.Reach });
        CardInstance waterspout = PlayWaterspout(game, active);

        if (replace)
        {
            CardInstance replacement = PlayPhenomenon(game, active);
            Assert.Same(replacement, game.Board.CurrentPhenomenon);
        }
        else
        {
            Assert.True(game.Board.DestroyCurrentPhenomenon());
            Assert.False(game.Board.IsCurrentPhenomenon(waterspout));
        }

        Assert.Equal(CardZones.Tarpits, waterspout.GetCurrentZoneName());
        Assert.Contains(waterspout, active.Tarpits.GetCards());
        Assert.Null(game.Board.GetController(waterspout));
        Assert.False(granted.HasKeyword(Keywords.Amphibious.Name));
        Assert.False(granted.HasKeyword(Keywords.Reach.Name));
        Assert.True(printed.HasKeyword(Keywords.Amphibious.Name));
        Assert.True(printed.HasKeyword(Keywords.Reach.Name));
        Assert.Contains(printed.GetPrintedKeywords(), keyword => keyword.Name == Keywords.Amphibious.Name);
        Assert.Contains(printed.GetPrintedKeywords(), keyword => keyword.Name == Keywords.Reach.Name);
        Assert.True(printed.HasTrait(Traits.Aquatic));
    }
    [Fact]
    public void RefreshingWaterspoutDoesNotAccumulateGrants()
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        CardInstance aquatic = Place(game, active, BiomeType.Wetlands, aquatic: true);
        PlayWaterspout(game, active);

        Assert.True(game.Board.ApplyCurrentPhenomenonToDinosaur(aquatic));
        Assert.True(game.Board.ApplyCurrentPhenomenonToDinosaur(aquatic));

        for (int index = 0; index < 3; index++)
        {
            Assert.True(game.Board.RemoveCurrentPhenomenonFromDinosaur(aquatic));
            Assert.True(game.Board.ApplyCurrentPhenomenonToDinosaur(aquatic));
            Assert.Equal(1, aquatic.GetKeywordLevel(Keywords.Reach.Name));
            Assert.Equal(1, aquatic.GetKeywordLevel(Keywords.Amphibious.Name));
        }

        Assert.True(game.Board.DestroyCurrentPhenomenon());
        Assert.False(aquatic.HasKeyword(Keywords.Reach.Name));
        Assert.False(aquatic.HasKeyword(Keywords.Amphibious.Name));
    }
    [Theory]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Plains)]
    [InlineData(BiomeType.Scorched_Earth)]
    public void AquaticLandEntryRequiresWaterspoutAndFailurePreservesHand(BiomeType biome)
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        CardInstance aquatic = Dinosaur(aquatic: true);
        PutInHand(active, aquatic);
        Assert.True(active.AddBiomass(2));

        Assert.False(game.PlayCard(active, aquatic, biome));
        Assert.True(active.Hand.Contains(aquatic));
        Assert.Equal(CardZones.Hand, aquatic.GetCurrentZoneName());
        Assert.DoesNotContain(aquatic, game.Board.GetCardsInPlay());
        Assert.Equal(2, active.GetCurrentBiomass());

        PlayWaterspout(game, active);
        Assert.True(game.PlayCard(active, aquatic, biome));
        Assert.Equal(biome, aquatic.GetCurrentBiome());
        Assert.False(game.Board.IsBeached(aquatic));
    }
    [Theory]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Wetlands)]
    [InlineData(BiomeType.Plains)]
    [InlineData(BiomeType.Scorched_Earth)]
    public void WaterspoutAllowsAquaticAndOrdinaryEntryToEveryPlayableBiome(BiomeType biome)
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        PlayWaterspout(game, active);

        CardInstance aquatic = Place(game, active, biome, aquatic: true);
        CardInstance ordinary = Place(game, active, biome);

        Assert.Equal(biome, aquatic.GetCurrentBiome());
        Assert.Equal(biome, ordinary.GetCurrentBiome());
        Assert.True(game.Board.IsCardInPlay(aquatic));
        Assert.True(game.Board.IsCardInPlay(ordinary));
    }
    [Fact]
    public void WaterspoutDoesNotPermitNoneAndItsRemovalStopsNewLandEntry()
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        PlayWaterspout(game, active);
        CardInstance aquatic = Dinosaur(aquatic: true);
        PutInHand(active, aquatic);
        Assert.True(active.AddBiomass(2));

        Assert.False(game.PlayCard(active, aquatic, BiomeType.None));
        Assert.True(active.Hand.Contains(aquatic));
        Assert.True(game.Board.DestroyCurrentPhenomenon());
        Assert.False(game.PlayCard(active, aquatic, BiomeType.Plains));
        Assert.True(active.Hand.Contains(aquatic));
        Assert.Equal(CardZones.Hand, aquatic.GetCurrentZoneName());
        Assert.Equal(2, active.GetCurrentBiomass());
    }
    [Theory]
    [InlineData(BiomeType.Wetlands)]
    [InlineData(BiomeType.Plains)]
    [InlineData(BiomeType.Scorched_Earth)]
    public void WaterspoutLetsAquaticNormallyMigrateFromTundraToAnyOtherBiome(BiomeType destination)
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        PlayWaterspout(game, active);
        CardInstance aquatic = Place(game, active, BiomeType.Tundra, aquatic: true);
        Assert.True(active.AddBiomass(3));

        Assert.True(game.MigrateCard(active, aquatic, destination));
        Assert.Equal(destination, aquatic.GetCurrentBiome());
        Assert.Equal(2, active.GetCurrentBiomass());
        Assert.False(game.Board.IsBeached(aquatic));
    }
    [Fact]
    public void WaterspoutMigrationRejectsSameBiomeSecondMoveAndNoneWithoutSpending()
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        PlayWaterspout(game, active);
        CardInstance aquatic = Place(game, active, BiomeType.Tundra, aquatic: true);
        Assert.True(active.AddBiomass(3));

        Assert.False(game.MigrateCard(active, aquatic, BiomeType.Tundra));
        Assert.False(game.MigrateCard(active, aquatic, BiomeType.None));
        Assert.Equal(BiomeType.Tundra, aquatic.GetCurrentBiome());
        Assert.Equal(3, active.GetCurrentBiomass());
        Assert.True(game.MigrateCard(active, aquatic, BiomeType.Scorched_Earth));
        Assert.Equal(2, active.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.MigrateCard(active, aquatic, BiomeType.Plains));
        Assert.Equal(BiomeType.Scorched_Earth, aquatic.GetCurrentBiome());
        Assert.Equal(2, active.GetCurrentBiomass());
    }
    [Fact]
    public void NonAquaticAndAquaticWithoutWaterspoutStillUseAdjacency()
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        CardInstance aquatic = Place(game, active, BiomeType.Wetlands, aquatic: true);
        Assert.True(active.AddBiomass(3));
        Assert.False(game.MigrateCard(active, aquatic, BiomeType.Scorched_Earth));
        Assert.Equal(BiomeType.Wetlands, aquatic.GetCurrentBiome());
        Assert.Equal(3, active.GetCurrentBiomass());

        PlayWaterspout(game, active);
        CardInstance ordinary = Place(game, active, BiomeType.Tundra);
        Assert.False(game.MigrateCard(active, ordinary, BiomeType.Scorched_Earth));
        Assert.Equal(BiomeType.Tundra, ordinary.GetCurrentBiome());
        Assert.Equal(3, active.GetCurrentBiomass());
        Assert.True(game.MigrateCard(active, ordinary, BiomeType.Wetlands));
        Assert.Equal(2, active.GetCurrentBiomass());
    }
    [Fact]
    public void WaterspoutMigrationFromWetlandsStillActivatesAquaticAmbush()
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        PlayWaterspout(game, active);
        CardInstance aquatic = Place(game, active, BiomeType.Wetlands, aquatic: true, keywords: new[] { Keywords.AquaticAmbush });
        Assert.False(aquatic.HasAquaticAmbush());
        Assert.True(active.AddBiomass(1));

        Assert.True(game.MigrateCard(active, aquatic, BiomeType.Scorched_Earth));
        Assert.True(aquatic.HasAquaticAmbush());
        Assert.Equal(BiomeType.Scorched_Earth, aquatic.GetCurrentBiome());
        Assert.False(game.Board.IsBeached(aquatic));
    }
    [Fact]
    public void WaterspoutDoesNotGiveRunnerOrEffectMovementNonAdjacentPermission()
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        PlayWaterspout(game, active);
        CardInstance runner = Place(game, active, BiomeType.Tundra, aquatic: true, keywords: new[] { Keywords.Runner, Keywords.Haste });
        CardInstance effectTarget = Place(game, active, BiomeType.Tundra, aquatic: true);

        Assert.False(game.UseRunner(active, runner, BiomeType.Scorched_Earth));
        Assert.False(runner.IsTapped());
        Assert.Equal(BiomeType.Tundra, runner.GetCurrentBiome());
        Assert.False(game.Board.MigrateCardByEffect(effectTarget, BiomeType.Scorched_Earth));
        Assert.Equal(BiomeType.Tundra, effectTarget.GetCurrentBiome());
        Assert.True(game.UseRunner(active, runner, BiomeType.Wetlands));
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(BiomeType.Wetlands, runner.GetCurrentBiome());
        Assert.True(game.Board.MigrateCardByEffect(effectTarget, BiomeType.Wetlands));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExistingLandAquaticBecomesBeachedWhenWaterspoutLeaves(bool replace)
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        CardInstance aquatic = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(game.Board.IsBeached(aquatic));
        CardInstance waterspout = PlayWaterspout(game, active);
        Assert.False(game.Board.IsBeached(aquatic));
        Assert.True(aquatic.HasKeyword(Keywords.Amphibious.Name));

        if (replace)
        {
            PlayPhenomenon(game, active);
        }
        else
        {
            Assert.True(game.Board.DestroyCurrentPhenomenon());
        }

        Assert.Equal(CardZones.Tarpits, waterspout.GetCurrentZoneName());
        Assert.True(game.Board.IsCardInPlay(aquatic));
        Assert.Equal(BiomeType.Plains, aquatic.GetCurrentBiome());
        Assert.True(game.Board.IsBeached(aquatic));
        Assert.False(aquatic.HasKeyword(Keywords.Amphibious.Name));
        Assert.False(aquatic.HasKeyword(Keywords.Reach.Name));
    }
    [Fact]
    public void AquaticMigratedOntoLandBecomesBeachedAfterWaterspoutLeaves()
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        CardInstance aquatic = Place(game, active, BiomeType.Wetlands, aquatic: true);
        PlayWaterspout(game, active);
        Assert.True(active.AddBiomass(1));
        Assert.True(game.MigrateCard(active, aquatic, BiomeType.Plains));
        Assert.False(game.Board.IsBeached(aquatic));

        Assert.True(game.Board.DestroyCurrentPhenomenon());

        Assert.True(game.Board.IsBeached(aquatic));
        Assert.False(game.Board.MigrateCard(aquatic, BiomeType.Wetlands));
        Assert.True(game.Board.MigrateCardByEffect(aquatic, BiomeType.Wetlands));
        Assert.False(game.Board.IsBeached(aquatic));
    }
    [Fact]
    public void PrintedAmphibiousOrWetlandsKeepAquaticUnbeachedAfterWaterspoutLeaves()
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        CardInstance printed = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains, aquatic: true, keywords: new[] { Keywords.Amphibious });
        CardInstance wetlands = Place(game, active, BiomeType.Wetlands, aquatic: true);
        PlayWaterspout(game, active);
        Assert.True(game.Board.DestroyCurrentPhenomenon());

        Assert.False(game.Board.IsBeached(printed));
        Assert.True(printed.HasKeyword(Keywords.Amphibious.Name));
        Assert.False(game.Board.IsBeached(wetlands));
        Assert.False(wetlands.HasKeyword(Keywords.Amphibious.Name));
    }
    [Fact]
    public void PendingBeachedTriggerDoesNoDamageIfWaterspoutRemovesBeachedStatus()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(out PlayerState active, out _);
        CardInstance aquatic = BeachedTestFixtures.PutDinosaurInPlay(game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());
        Assert.True(game.Board.IsBeached(aquatic));

        CardInstance waterspout = CreatePhenomenon(BuiltInPhenomenonEffectRegistry.WaterspoutAbilityKey);
        Assert.True(game.Board.AddPhenomenonToBoard(active, waterspout));
        Assert.False(game.Board.IsBeached(aquatic));
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(5, aquatic.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LandAquaticCanAttackWithWaterspoutButNotAfterItLeaves(bool removeWaterspout)
    {
        GameInstance game = NewGame(out PlayerState active, out _);
        PlayWaterspout(game, active);
        CardInstance aquatic = Place(game, active, BiomeType.Plains, aquatic: true);

        if (removeWaterspout)
        {
            Assert.True(game.Board.DestroyCurrentPhenomenon());
            Assert.True(game.Board.IsBeached(aquatic));
        }
        else
        {
            Assert.False(game.Board.IsBeached(aquatic));
        }

        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.Equal(!removeWaterspout, game.DeclareAttackers(active, new List<CardInstance> { aquatic }));
        Assert.Equal(!removeWaterspout, aquatic.IsTapped());
        Assert.Equal(!removeWaterspout, game.CombatState.Attackers.Contains(aquatic));
    }
    [Fact]
    public void GrantedReachLetsAquaticBlockFlyingOnlyInSameBiome()
    {
        GameInstance game = NewGame(out PlayerState active, out PlayerState defender);
        PlayWaterspout(game, active);
        CardInstance flying = Place(game, active, BiomeType.Plains, traits: new[] { Traits.Flying });
        CardInstance blocker = Place(game, defender, BiomeType.Plains, aquatic: true);
        CardInstance elsewhere = Place(game, defender, BiomeType.Tundra, aquatic: true);
        Assert.False(game.Board.IsBeached(blocker));
        Assert.True(blocker.HasKeyword(Keywords.Reach.Name));
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { flying }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.False(game.DeclareBlocker(defender, flying, elsewhere));
        Assert.True(game.DeclareBlocker(defender, flying, blocker));
        Assert.Contains(blocker, game.CombatState.Blockers[flying]);
    }
    [Fact]
    public void RemovingWaterspoutRestoresFlyingBlockRestriction()
    {
        GameInstance game = NewGame(out PlayerState active, out PlayerState defender);
        PlayWaterspout(game, active);
        CardInstance flying = Place(game, active, BiomeType.Plains, traits: new[] { Traits.Flying });
        CardInstance blocker = Place(game, defender, BiomeType.Plains, aquatic: true);
        Assert.True(game.Board.DestroyCurrentPhenomenon());
        Assert.True(game.Board.IsBeached(blocker));
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { flying }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.False(game.DeclareBlocker(defender, flying, blocker));
        Assert.False(blocker.HasKeyword(Keywords.Reach.Name));
        Assert.Empty(game.CombatState.Blockers[flying]);
    }
    private static GameInstance NewGame(out PlayerState active, out PlayerState opponent)
    {
        return BeachedTestFixtures.MainGame(out active, out opponent);
    }
    private static CardInstance Dinosaur(bool aquatic = false, IEnumerable<KeywordType>? keywords = null, IEnumerable<string>? traits = null)
    {
        List<string> allTraits = traits?.ToList() ?? new List<string>();
        if (aquatic)
        {
            allTraits.Add(Traits.Aquatic);
        }
        List<KeywordType> allKeywords = keywords?.ToList() ?? new List<KeywordType>();
        if (!allKeywords.Any(keyword => keyword.Name == Keywords.Haste.Name))
        {
            allKeywords.Add(Keywords.Haste);
        }
        return BeachedTestFixtures.Dinosaur(BeachedTestFixtures.NextInstanceId(), traits: allTraits, keywords: allKeywords);
    }
    private static CardInstance Place(GameInstance game, PlayerState player, BiomeType biome, bool aquatic = false, IEnumerable<KeywordType>? keywords = null, IEnumerable<string>? traits = null)
    {
        CardInstance card = Dinosaur(aquatic, keywords, traits);
        Assert.True(game.Board.AddCardToBoard(player, card, biome, game.GetTurnCount));
        Assert.False(card.IsTapped());
        return card;
    }
    private static CardInstance PlayWaterspout(GameInstance game, PlayerState player)
    {
        return PlayPhenomenon(game, player, BuiltInPhenomenonEffectRegistry.WaterspoutAbilityKey);
    }
    private static CardInstance PlayPhenomenon(GameInstance game, PlayerState player, string? abilityKey = null)
    {
        CardInstance phenomenon = CreatePhenomenon(abilityKey);
        PutInHand(player, phenomenon);
        Assert.True(player.AddBiomass(1));
        Assert.True(game.PlayCard(player, phenomenon, BiomeType.None));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Same(phenomenon, game.Board.CurrentPhenomenon);
        return phenomenon;
    }
    private static CardInstance CreatePhenomenon(string? abilityKey = null)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Waterspout test Phenomenon", TestCardIDs.FromInt((int)id), 1, -1, CardType.Phenomenon)
        {
            AbilityKeys = abilityKey == null
                ? new List<string>()
                : new List<string> { abilityKey }
        };
        return new CardInstance(data, id);
    }
    private static void PutInHand(PlayerState player, CardInstance card)
    {
        Assert.True(card.SendToHand());
        Assert.True(player.Hand.Push(card));
    }
}
