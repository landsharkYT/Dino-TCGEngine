using Xunit;

public sealed class BeachedCombatTests
{
    [Fact]
    public void BeachedDinosaurCannotBeDeclaredAsAttacker()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out _);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains, aquatic: true);
        Assert.True(attacker.UntapCard());

        Assert.False(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.False(attacker.IsTapped());
        Assert.Empty(game.CombatState.Attackers);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void BeachedDinosaurCannotBlockFlyingEvenWithFlyingOrReach(
        bool blockerHasFlying,
        bool blockerHasReach)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            active,
            BiomeType.Plains);
        Assert.True(attacker.AddTrait(Traits.Flying));
        List<KeywordType> blockerKeywords = new();
        if (blockerHasReach)
        {
            blockerKeywords.Add(Keywords.Reach);
        }
        CardInstance blocker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            defender,
            BiomeType.Plains,
            aquatic: true,
            keywords: blockerKeywords);
        if (blockerHasFlying)
        {
            Assert.True(blocker.AddTrait(Traits.Flying));
        }
        Assert.True(attacker.UntapCard());
        Assert.True(blocker.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));

        Assert.True(game.Board.IsBeached(blocker));
        Assert.True(attacker.HasTrait(Traits.Flying));
        Assert.False(game.CombatResolver.CanBlock(
            blocker,
            attacker,
            active,
            game.GetTurnCount));
        Assert.False(game.DeclareBlocker(defender, attacker, blocker));
        Assert.False(blocker.IsTapped());
        Assert.Empty(game.CombatState.Blockers[attacker]);
    }

    [Fact]
    public void BeachedDinosaurCanBlockNonFlyingAttacker()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains);
        CardInstance blocker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, defender, BiomeType.Plains, aquatic: true);
        Assert.True(attacker.UntapCard());
        Assert.True(blocker.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));

        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.Contains(blocker, game.CombatState.Blockers[attacker]);
    }

    [Fact]
    public void AmphibiousAquaticDinosaurOnLandCanAttackAndBlock()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            active,
            BiomeType.Plains,
            aquatic: true,
            keywords: new[] { Keywords.Amphibious });
        CardInstance blocker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            defender,
            BiomeType.Plains,
            aquatic: true,
            keywords: new[] { Keywords.Amphibious });
        Assert.True(attacker.UntapCard());
        Assert.True(blocker.UntapCard());
        Assert.False(game.Board.IsBeached(attacker));
        Assert.False(game.Board.IsBeached(blocker));

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
    }

    [Fact]
    public void AttackerThatBecomesBeachedIsRemovedAndDealsNoCombatDamage()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains);
        Assert.True(attacker.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(attacker.AddTrait(Traits.Aquatic));

        game.CombatResolver.UpdateBeachedCombatRemoval(game.CombatState);
        Assert.True(game.CombatState.IsRemovedFromCombat(attacker));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());

        Assert.Equal(40, defender.GetHealth());
        Assert.Equal(5, attacker.GetCurrentHealth());
        Assert.True(game.Board.IsCardInPlay(attacker));
    }

    [Fact]
    public void BeachedBlockerRemovedAgainstFlyingAttackerKeepsAttackerBlocked()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            active,
            BiomeType.Plains);
        Assert.True(attacker.AddTrait(Traits.Flying));
        CardInstance blocker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            defender,
            BiomeType.Plains,
            keywords: new[] { Keywords.Reach });
        Assert.True(attacker.UntapCard());
        Assert.True(blocker.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(blocker.AddTrait(Traits.Aquatic));

        game.CombatResolver.UpdateBeachedCombatRemoval(game.CombatState);
        Assert.True(game.CombatState.IsRemovedFromCombat(blocker));
        Assert.Contains(blocker, game.CombatState.Blockers[attacker]);
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());

        Assert.Equal(40, defender.GetHealth());
        Assert.Equal(5, attacker.GetCurrentHealth());
        Assert.Equal(5, blocker.GetCurrentHealth());
    }

    [Fact]
    public void BeachedBlockerAgainstNonFlyingAttackerStaysAndDealsDamage()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains);
        CardInstance blocker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, defender, BiomeType.Plains);
        Assert.True(attacker.UntapCard());
        Assert.True(blocker.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(blocker.AddTrait(Traits.Aquatic));

        game.CombatResolver.UpdateBeachedCombatRemoval(game.CombatState);
        Assert.False(game.CombatState.IsRemovedFromCombat(blocker));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());

        Assert.Equal(4, attacker.GetCurrentHealth());
        Assert.Equal(4, blocker.GetCurrentHealth());
        Assert.Equal(40, defender.GetHealth());
    }

    [Fact]
    public void RemovedAttackerStaysRemovedAfterEnteringWetlandsAndGainingAmphibious()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains);
        Assert.True(attacker.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(attacker.AddTrait(Traits.Aquatic));
        game.CombatResolver.UpdateBeachedCombatRemoval(game.CombatState);
        Assert.True(game.CombatState.IsRemovedFromCombat(attacker));

        Assert.True(attacker.AddKeyword(Keywords.Amphibious.Name, 1));
        Assert.True(game.Board.MigrateCardByEffect(attacker, BiomeType.Wetlands));
        Assert.False(game.Board.IsBeached(attacker));
        Assert.True(game.CombatState.IsRemovedFromCombat(attacker));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());

        Assert.Equal(40, defender.GetHealth());
        Assert.Equal(5, attacker.GetCurrentHealth());
    }

    [Theory]
    [InlineData(false, 40)]
    [InlineData(true, 37)]
    public void RemovedBlockerKeepsAttackerBlockedAndStampedeUsesAssignedBlockerRule(
        bool stampede,
        int expectedDefenderHealth)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out PlayerState defender);
        List<KeywordType> attackerKeywords = stampede
            ? new List<KeywordType> { Keywords.Stampede }
            : new List<KeywordType>();
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            active,
            BiomeType.Plains,
            keywords: attackerKeywords);
        Assert.True(attacker.AddTrait(Traits.Flying));
        CardInstance blocker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            defender,
            BiomeType.Plains,
            keywords: new[] { Keywords.Reach });
        Assert.True(attacker.UntapCard());
        Assert.True(blocker.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(blocker.AddTrait(Traits.Aquatic));
        game.CombatResolver.UpdateBeachedCombatRemoval(game.CombatState);

        Assert.Contains(blocker, game.CombatState.Blockers[attacker]);
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.Equal(expectedDefenderHealth, defender.GetHealth());
        Assert.Equal(5, attacker.GetCurrentHealth());
        Assert.Equal(5, blocker.GetCurrentHealth());
    }

    [Fact]
    public void RemovingOneOfMultipleBlockersPreservesTheOtherBlockersDamage()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out PlayerState defender);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            active,
            BiomeType.Plains);
        Assert.True(attacker.AddTrait(Traits.Flying));
        Assert.True(attacker.AddKeyword(Keywords.Fearsome.Name, 1));
        CardInstance removedBlocker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            defender,
            BiomeType.Plains,
            keywords: new[] { Keywords.Reach });
        CardInstance remainingBlocker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board,
            defender,
            BiomeType.Plains,
            keywords: new[] { Keywords.Reach });
        Assert.True(attacker.UntapCard());
        Assert.True(removedBlocker.UntapCard());
        Assert.True(remainingBlocker.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, removedBlocker));
        Assert.True(game.DeclareBlocker(defender, attacker, remainingBlocker));
        Assert.True(removedBlocker.AddTrait(Traits.Aquatic));
        game.CombatResolver.UpdateBeachedCombatRemoval(game.CombatState);

        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());

        Assert.Equal(5, removedBlocker.GetCurrentHealth());
        Assert.Equal(4, remainingBlocker.GetCurrentHealth());
        Assert.Equal(4, attacker.GetCurrentHealth());
        Assert.Equal(40, defender.GetHealth());
    }

    [Fact]
    public void BeachedDoubleStrikeAttackerDoesNotDealItsSecondHit()
    {
        BoardState board = new BoardState();
        PlayerState attackerPlayer = new PlayerState(new Deck());
        PlayerState defenderPlayer = new PlayerState(new Deck());
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            board,
            attackerPlayer,
            BiomeType.Plains,
            attack: 6,
            keywords: new[] { Keywords.DoubleStrike });
        CardInstance blocker = BeachedTestFixtures.PutDinosaurInPlay(
            board, defenderPlayer, BiomeType.Plains);
        Assert.True(attacker.UntapCard());
        Assert.True(blocker.UntapCard());
        CombatResolver resolver = new CombatResolver(board);
        CombatState combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();

        List<(CardInstance source, CardInstance target, int damage)> firstHit =
            resolver.ResolveFirstCombatHit(defenderPlayer, combat);
        resolver.ApplyPendingCombatDamage(firstHit, combat);
        Assert.Equal(3, blocker.GetCurrentHealth());
        Assert.Equal(4, attacker.GetCurrentHealth());

        Assert.True(attacker.AddTrait(Traits.Aquatic));
        resolver.UpdateBeachedCombatRemoval(combat);
        List<(CardInstance source, CardInstance target, int damage)> secondHit =
            resolver.ResolveSecondCombatHit(defenderPlayer, combat);
        resolver.ApplyPendingCombatDamage(secondHit, combat);

        Assert.Empty(secondHit);
        Assert.Equal(3, blocker.GetCurrentHealth());
        Assert.Equal(4, attacker.GetCurrentHealth());
    }

    [Fact]
    public void BeachedDoubleStrikeBlockerDoesNotDealItsSecondHit()
    {
        BoardState board = new BoardState();
        PlayerState attackerPlayer = new PlayerState(new Deck());
        PlayerState defenderPlayer = new PlayerState(new Deck());
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            board, attackerPlayer, BiomeType.Plains);
        CardInstance blocker = BeachedTestFixtures.PutDinosaurInPlay(
            board,
            defenderPlayer,
            BiomeType.Plains,
            attack: 6,
            keywords: new[] { Keywords.DoubleStrike });
        Assert.True(attacker.AddTrait(Traits.Flying));
        Assert.True(blocker.AddTrait(Traits.Flying));
        Assert.True(attacker.UntapCard());
        Assert.True(blocker.UntapCard());
        CombatResolver resolver = new CombatResolver(board);
        CombatState combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();

        List<(CardInstance source, CardInstance target, int damage)> firstHit =
            resolver.ResolveFirstCombatHit(defenderPlayer, combat);
        resolver.ApplyPendingCombatDamage(firstHit, combat);
        Assert.Equal(3, attacker.GetCurrentHealth());
        Assert.Equal(4, blocker.GetCurrentHealth());

        Assert.True(blocker.AddTrait(Traits.Aquatic));
        resolver.UpdateBeachedCombatRemoval(combat);
        List<(CardInstance source, CardInstance target, int damage)> secondHit =
            resolver.ResolveSecondCombatHit(defenderPlayer, combat);
        resolver.ApplyPendingCombatDamage(secondHit, combat);

        Assert.Empty(secondHit);
        Assert.Equal(3, attacker.GetCurrentHealth());
        Assert.Equal(4, blocker.GetCurrentHealth());
    }

    [Fact]
    public void CombatEndClearsBeachedRemovalMarker()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(
            out PlayerState active,
            out _);
        CardInstance attacker = BeachedTestFixtures.PutDinosaurInPlay(
            game.Board, active, BiomeType.Plains);
        Assert.True(attacker.UntapCard());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.True(attacker.AddTrait(Traits.Aquatic));
        game.CombatResolver.UpdateBeachedCombatRemoval(game.CombatState);
        Assert.True(game.CombatState.IsRemovedFromCombat(attacker));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());

        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.CombatStep.None, game.CombatState.Step);
        Assert.False(game.CombatState.IsRemovedFromCombat(attacker));
    }
}
