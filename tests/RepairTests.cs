using Xunit;

internal static partial class SmokeTests
{
    private static GameInstance CreateRepairGame(out PlayerState player, out CardInstance source, out CardInstance target)
    {
        var game = NewStartedGame(out player, out _);
        AdvanceToMain(game);
        source = player.Hand.Peek();
        Check(player.AddBiomass(10) && game.PlayCard(player, source, BiomeType.Tundra), "The Repair source should enter play.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        target = player.Hand.Peek();
        Check(player.AddBiomass(10) && game.PlayCard(player, target, BiomeType.Tundra), "The Repair target should enter play.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        return game;
    }
    private static void RepairRestoresArmorSmoke()
    {
        var card = Instance();
        Check(card.ApplyArmorDamage(2) && card.ModifyCurrentHealth(-2, false), "The dinosaur should begin with armor damage and HP damage.");
        Check(card.GetCurrentDefense() == 0 && card.GetCurrentHealth() == 3, "The damaged dinosaur should have reduced DEF and HP.");
        Check(card.RepairArmor(1), "Repair 1 should be accepted.");
        Check(card.GetCurrentDefense() == 1 && card.GetCurrentHealth() == 3, "Repair should restore DEF without healing HP.");
        Check(card.RepairArmor(5) && card.GetCurrentDefense() == 2, "Repair should remove the remaining armor damage and restore printed DEF.");
    }
    private static void RepairCapsAtMaximumDefenseSmoke()
    {
        var card = Instance();
        Check(card.GetCurrentDefense() == 2 && card.RepairArmor(3), "Repair should be accepted when no armor damage exists.");
        Check(card.GetCurrentDefense() == 2, "Repair should not raise DEF above maximum DEF.");
    }
    private static void RepairRejectsInvalidAmountsSmoke()
    {
        var card = Instance();
        Check(card.ApplyArmorDamage(1) && card.GetCurrentDefense() == 1, "The dinosaur should receive armor damage.");
        Check(!card.RepairArmor(0) && card.GetCurrentDefense() == 1, "Repair 0 should be rejected without changing DEF.");
        Check(!card.RepairArmor(-1) && card.GetCurrentDefense() == 1, "Negative Repair should be rejected without changing DEF.");
    }
    private static void RepairRejectsNonDinosaurSmoke()
    {
        var effect = new CardInstance(new EffectCardData("Repair Target", TestCardIDs.FromInt(2), 1, 1, CardType.Instant), 1100);
        Check(!effect.RepairArmor(1), "RepairArmor should reject non-dinosaur cards.");
    }
    private static void RepairDoesNotRemoveDefensePenaltySmoke()
    {
        var card = Instance();
        Check(card.ModifyCurrentDefense(-1, false) && card.GetCurrentDefense() == 1, "The dinosaur should receive a normal DEF penalty.");
        Check(card.RepairArmor(1), "Repair should be callable after a DEF penalty.");
        Check(card.GetCurrentDefense() == 1, "Repair should not remove a normal DEF penalty.");
    }
    private static void RepairResetsAfterLeavingPlaySmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var card = Instance(1101);
        Check(board.AddCardToBoard(player, card, BiomeType.Tundra, 1), "The repair lifecycle dinosaur should enter play.");
        Check(card.ApplyArmorDamage(2) && card.GetCurrentDefense() == 0, "The dinosaur should receive armor damage in play.");
        Check(board.SendCardToTarpits(card) && board.AddCardToBoard(player, card, BiomeType.Tundra, 1), "The dinosaur should leave and re-enter play.");
        Check(card.GetCurrentDefense() == 2, "Leaving play should clear armor damage before the dinosaur returns.");
    }
    private static void RepairFriendlySameBiomeSmoke()
    {
        var game = CreateRepairGame(out var player, out var source, out var target);
        Check(source.AddKeyword(Keywords.Repair.Name, 1) && target.ApplyArmorDamage(1), "The source should have Repair 1 and the friendly target should have armor damage.");
        int biomassBefore = player.GetCurrentBiomass();
        bool sourceWasTapped = source.IsTapped();
        var opponent = game.GetNonActivePlayer()!;
        Check(game.UseRepair(player, source, target), "Repair should queue for a friendly dinosaur in the same biome during Main.");
        Check(game.HasPendingEffects() && game.GetPriorityPlayer() == opponent && target.GetCurrentDefense() == 1, "Repair should give the opponent priority while the target's armor is still damaged.");
        Check(player.GetCurrentBiomass() == biomassBefore && source.IsTapped() == sourceWasTapped, "Announcing Repair should preserve Biomass and the source's tap state.");
        Check(game.PassPriority(opponent) && target.GetCurrentDefense() == 1, "Repair should wait after the opponent passes.");
        Check(game.PassPriority(player), "The second pass should resolve Repair.");
        Check(target.GetCurrentDefense() == 2, "Repair should restore the friendly target's armor DEF.");
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    private static void RepairOpposingSameBiomeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Repair.Name, 1) && blocker.ApplyArmorDamage(1), "The attacking source should have Repair 1 and the opposing target should have armor damage.");
        Check(!game.UseRepair(attackerPlayer, attacker, blocker), "Repair should reject an opposing target under the current friendly-target rules.");
        Check(blocker.GetCurrentDefense() == 1, "Rejecting an opposing Repair should not change the target.");
    }
    private static void RepairRejectsOtherBiomeSmoke()
    {
        var game = CreateRepairGame(out var player, out var source, out var target);
        Check(source.AddKeyword(Keywords.Repair.Name, 1) && target.ApplyArmorDamage(1) && target.Migrate(BiomeType.Wetlands), "The Repair target should move to another biome.");
        Check(!game.UseRepair(player, source, target), "Repair should reject a target in another biome.");
        Check(target.GetCurrentDefense() == 1, "A cross-biome Repair rejection should not change DEF.");
    }
    private static void RepairRejectsSourceWithoutKeywordSmoke()
    {
        var game = CreateRepairGame(out var player, out var source, out var target);
        Check(target.ApplyArmorDamage(1) && !source.HasKeyword(Keywords.Repair.Name), "The source should not have Repair and the target should have armor damage.");
        Check(!game.UseRepair(player, source, target), "A source without Repair should be rejected.");
        Check(target.GetCurrentDefense() == 1, "A source-without-Repair rejection should not change DEF.");
    }
    private static void RepairRejectsOpponentSourceSmoke()
    {
        var game = NewStartedGame(out var firstPlayer, out var secondPlayer);
        AdvanceToMain(game);
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        var opposingSource = secondPlayer.Hand.Peek();
        Check(opposingSource.AddKeyword(Keywords.Repair.Name, 1) && secondPlayer.AddBiomass(10) && game.PlayCard(secondPlayer, opposingSource, BiomeType.Tundra), "The opposing Repair source should enter play.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        var friendlyTarget = firstPlayer.Hand.Peek();
        Check(firstPlayer.AddBiomass(10) && game.PlayCard(firstPlayer, friendlyTarget, BiomeType.Tundra) && friendlyTarget.ApplyArmorDamage(1), "The friendly target should enter play with armor damage.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!game.UseRepair(firstPlayer, opposingSource, friendlyTarget), "Repair should reject a source controlled by the opponent.");
        Check(friendlyTarget.GetCurrentDefense() == 1, "An opponent-source rejection should not change the target.");
    }
    private static void RepairRejectsOutsideMainSmoke()
    {
        var game = CreateRepairGame(out var player, out var source, out var target);
        Check(source.AddKeyword(Keywords.Repair.Name, 1) && target.ApplyArmorDamage(1), "The source should have Repair 1 and the target should have armor damage.");
        Check(game.GetCurrentPhase == GameInstance.GamePhases.Main, "The Repair setup should begin in Main.");
        Check(GameTestSetup.AdvanceToCombat(game) && game.GetCurrentPhase == GameInstance.GamePhases.Combat, "The game should leave Main before the rejection.");
        Check(!game.UseRepair(player, source, target), "Repair should be rejected outside Main.");
        Check(target.GetCurrentDefense() == 1, "An outside-Main rejection should not change DEF.");
    }
    private static void RepairLevelTwoSmoke()
    {
        var game = CreateRepairGame(out var player, out var source, out var target);
        Check(source.AddKeyword(Keywords.Repair.Name, 2) && target.ApplyArmorDamage(2), "The source should have Repair 2 and the target should have two armor damage.");
        Check(game.UseRepair(player, source, target), "Repair 2 should be usable in Main.");
        Check(target.GetCurrentDefense() == 0, "Repair 2 should leave armor damage in place until it resolves.");
        BeachedTestFixtures.ResolveTopEffect(game);
        Check(target.GetCurrentDefense() == 2 && target.GetCurrentHealth() == 5, "Repair 2 should remove up to two armor damage without restoring HP.");
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
}

public sealed class RepairActivatedEffectTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RepairResolvesWithoutChangingAnIllegalTarget(bool targetLeavesPlay)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance source = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Tundra, keywords: new[] { Keywords.Repair });
        CardInstance target = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Tundra);
        Assert.True(target.ApplyArmorDamage(1));
        Assert.True(game.UseRepair(fixture.Active, source, target));
        PendingEffectView pending = Assert.Single(game.GetPendingEffectViews());
        Assert.Equal(source.GetInstanceID(), pending.SourceInstanceId);
        Assert.Equal(target.GetInstanceID(), pending.TargetInstanceId);
        Assert.Equal("Repair 1: restore the target's armor.", pending.Summary);

        if (targetLeavesPlay)
        {
            Assert.True(game.Board.SendCardToTarpits(target));
        }
        else
        {
            Assert.True(game.Board.MigrateCardByEffect(target, BiomeType.Wetlands));
        }
        int defenseBeforeResolution = target.GetCurrentDefense();
        string zoneBeforeResolution = target.GetCurrentZoneName();
        BiomeType biomeBeforeResolution = target.GetCurrentBiome();
        Assert.True(game.PassPriority(fixture.Opponent));
        Assert.True(game.PassPriority(fixture.Active));
        Assert.Equal(defenseBeforeResolution, target.GetCurrentDefense());
        Assert.Equal(zoneBeforeResolution, target.GetCurrentZoneName());
        Assert.Equal(biomeBeforeResolution, target.GetCurrentBiome());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
    }
}
