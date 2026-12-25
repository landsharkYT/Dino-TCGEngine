using Xunit;

public sealed class BeachedUpkeepTests
{
    [Fact]
    public void EnteringUpkeepQueuesTriggerForActivePlayersBeachedDinosaur()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);

        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.True(game.HasPendingEffects());
        Assert.Equal(5, dinosaur.GetCurrentHealth());
    }

    [Fact]
    public void OpponentsBeachedDinosaurDoesNotTriggerDuringActivePlayersUpkeep()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out _,
            out PlayerState opponent);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, opponent, BiomeType.Plains, aquatic: true);

        Assert.True(game.AdvancePhase());

        Assert.False(game.HasPendingEffects());
        Assert.Equal(5, dinosaur.GetCurrentHealth());
    }

    [Fact]
    public void DinosaurThatBecomesBeachedAfterUpkeepBeginsGetsNoTrigger()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains);
        Assert.True(game.AdvancePhase());
        Assert.False(game.HasPendingEffects());

        Assert.True(dinosaur.AddTrait(Traits.Aquatic));
        Assert.True(game.Board.IsBeached(dinosaur));
        Assert.False(game.HasPendingEffects());
        Assert.Equal(5, dinosaur.GetCurrentHealth());
    }

    [Fact]
    public void TriggerDoesNoDamageIfDinosaurStopsBeingBeachedBeforeResolution()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());
        Assert.True(dinosaur.AddKeyword(Keywords.Amphibious.Name, 1));

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.False(game.Board.IsBeached(dinosaur));
        Assert.Equal(5, dinosaur.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
    }

    [Fact]
    public void TriggerForDinosaurThatLeavesPlayRemainsPendingAndDoesNoDamage()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());
        Assert.True(game.Board.SendCardToTarpits(dinosaur));
        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());

        Assert.False(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.False(game.HasPendingEffects());
        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
    }

    [Fact]
    public void BeachedTriggerRemovesExactlyOneHpIgnoringDefenseAndArmor()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(dinosaur.ApplyArmorDamage(1));
        Assert.Equal(1, dinosaur.GetCurrentDefense());
        Assert.True(game.AdvancePhase());

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(4, dinosaur.GetCurrentHealth());
        Assert.Equal(1, dinosaur.GetCurrentDefense());
        Assert.True(game.Board.IsCardInPlay(dinosaur));
    }

    [Fact]
    public void BeachedLossAndBleedApplyAsSeparateUpkeepDamage()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(dinosaur.AddCounter(Counters.Bleed.Name, 1));
        Assert.True(game.AdvancePhase());

        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(4, dinosaur.GetCurrentHealth());
        Assert.True(game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.Draw, game.GetCurrentPhase);
        Assert.Equal(3, dinosaur.GetCurrentHealth());
        Assert.True(dinosaur.HasCounter(Counters.Bleed.Name));
    }

    [Fact]
    public void LethalBeachedLossUsesNormalTarpitsCleanup()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-4, false));
        Assert.Equal(1, dinosaur.GetCurrentHealth());
        Assert.True(game.AdvancePhase());

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.DoesNotContain(dinosaur, game.Board.CardsInPlay);
        Assert.Null(game.Board.GetController(dinosaur));
        Assert.Contains(dinosaur, active.Tarpits.GetCards());
    }

    [Fact]
    public void RegenerationCanSaveDinosaurFromLethalBeachedLoss()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            active,
            BiomeType.Plains,
            aquatic: true,
            keywords: new[] { Keywords.Regeneration });
        Assert.True(active.AddBiomass(2));
        Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-4, false));
        Assert.True(game.AdvancePhase());

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.True(game.Board.IsCardInPlay(dinosaur));
        Assert.Equal(5, dinosaur.GetCurrentHealth());
        Assert.True(dinosaur.IsTapped());
        Assert.True(dinosaur.HasUsedRegenerationThisTurn());
        Assert.Equal(0, active.GetCurrentBiomass());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InsufficientOrAlreadyUsedRegenerationDoesNotPreventLethalCleanup(
        bool regenerationAlreadyUsed)
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            active,
            BiomeType.Plains,
            aquatic: true,
            keywords: new[] { Keywords.Regeneration });
        Assert.True(active.AddBiomass(regenerationAlreadyUsed ? 2 : 1));

        if (regenerationAlreadyUsed)
        {
            Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-5, false));
            Assert.True(game.Board.ResolveLethalCard(dinosaur));
            Assert.True(game.Board.IsCardInPlay(dinosaur));
            Assert.True(dinosaur.HasUsedRegenerationThisTurn());
            Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-4, false));
        }
        else
        {
            Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-4, false));
        }

        Assert.Equal(1, dinosaur.GetCurrentHealth());
        Assert.True(game.AdvancePhase());
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.DoesNotContain(dinosaur, game.Board.CardsInPlay);
        Assert.Null(game.Board.GetController(dinosaur));
        Assert.Equal(regenerationAlreadyUsed ? 0 : 1, active.GetCurrentBiomass());
    }

    [Fact]
    public void PendingBeachedTriggerBlocksPhaseAdvanceAndResolvesAfterTwoPassesOnce()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());
        Assert.False(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.False(game.HasPendingEffects());
        Assert.Equal(4, dinosaur.GetCurrentHealth());
        Assert.False(game.PassPriority(active));
        Assert.Equal(4, dinosaur.GetCurrentHealth());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Draw, game.GetCurrentPhase);
    }

    [Fact]
    public void MultipleBeachedDinosaursCreateAndResolveSeparateTriggers()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance first = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        CardInstance second = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Scorched_Earth, aquatic: true);
        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());

        Assert.True(game.SubmitPendingCardChoice(active, first));
        Assert.True(game.SubmitPendingCardChoice(active, second));

        Assert.Equal(5, first.GetCurrentHealth());
        Assert.Equal(5, second.GetCurrentHealth());

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.True(game.HasPendingEffects());
        Assert.Equal(4, first.GetCurrentHealth());
        Assert.Equal(5, second.GetCurrentHealth());

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.False(game.HasPendingEffects());
        Assert.Equal(4, first.GetCurrentHealth());
        Assert.Equal(4, second.GetCurrentHealth());
    }

    [Fact]
    public void ActivePlayerCanChooseOrderOfSimultaneousBeachedTriggers()
    {
        GameInstance game = BeachedTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance first = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        CardInstance second = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Scorched_Earth, aquatic: true);
        Assert.True(game.AdvancePhase());

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(
            game.GetPendingCardChoice(active));

        Assert.Equal(2, choice.SelectableCards.Count);
        Assert.Contains(first, choice.SelectableCards);
        Assert.Contains(second, choice.SelectableCards);
        Assert.Same(active, choice.Controller);
    }
}
