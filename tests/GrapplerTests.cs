internal static partial class SmokeTests
{
    private static CardInstance GrapplerCard(long id, int size = 4, List<KeywordType>? keywords = null)
    {
        var allKeywords = new List<KeywordType> { Keywords.Grappler };
        if (keywords != null) allKeywords.AddRange(keywords);
        return new CardInstance(
            new DinoCardData("Grappler", TestCardIDs.FromInt(1), 2, 5, 3, 2, size, 7, "species-12", (int)TribeType.Tyrannosaurs,
                new List<string> { Traits.Carnivore }, allKeywords), id);
    }

    private static CardInstance GrapplerTarget(long id, int size = 2, List<KeywordType>? keywords = null)
    {
        return new CardInstance(
            new DinoCardData("Grappler Target", TestCardIDs.FromInt(1), 2, 5, 3, 2, size, 7, "species-12", (int)TribeType.Tyrannosaurs,
                new List<string> { Traits.Herbivore }, keywords ?? new List<KeywordType>()), id);
    }

    private static void GrapplerBasicValidationSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = GrapplerCard(50600);
        var target = GrapplerTarget(50601);
        var friendly = GrapplerTarget(50602);
        var otherBiome = GrapplerTarget(50603);
        var nonGrappler = GrapplerTarget(50604);

        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            board.AddCardToBoard(sourcePlayer, friendly, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, otherBiome, BiomeType.Wetlands) &&
            board.AddCardToBoard(targetPlayer, nonGrappler, BiomeType.Tundra) &&
            board.ResolveGrappler(source, target, 4) && target.IsTapped(),
            "Grappler should tap an opposing dinosaur in the same biome.");

        Check(!board.ResolveGrappler(source, friendly, 4) &&
            !board.ResolveGrappler(source, source, 4) &&
            !board.ResolveGrappler(source, otherBiome, 4) &&
            !board.ResolveGrappler(nonGrappler, target, 4) &&
            !board.ResolveGrappler(null!, target, 4) &&
            !board.ResolveGrappler(source, null!, 4) &&
            !board.ResolveGrappler(source, target, -1),
            "Grappler should reject friendly, self, cross-biome, non-Grappler, null, and invalid-turn targets.");

        var outsideSource = GrapplerCard(50605);
        var outsideTarget = GrapplerTarget(50606);
        Check(!board.ResolveGrappler(outsideSource, target, 4) &&
            !board.ResolveGrappler(source, outsideTarget, 4),
            "Grappler should reject sources and targets outside play.");
    }

    private static void GrapplerSizeRulesSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = GrapplerCard(50610, 4);
        var twoSmaller = GrapplerTarget(50611, 2);
        var oneSmaller = GrapplerTarget(50612, 3);
        var same = GrapplerTarget(50613, 4);
        var larger = GrapplerTarget(50614, 5);
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, twoSmaller, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, oneSmaller, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, same, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, larger, BiomeType.Tundra) &&
            board.ResolveGrappler(source, twoSmaller, 2) &&
            !board.ResolveGrappler(source, oneSmaller, 2) &&
            !board.ResolveGrappler(source, same, 2) &&
            !board.ResolveGrappler(source, larger, 2),
            "Grappler should require a target at least two current Sizes smaller.");

        var modifiedSource = GrapplerCard(50615, 3);
        var modifiedTarget = GrapplerTarget(50616, 2);
        Check(board.AddCardToBoard(sourcePlayer, modifiedSource, BiomeType.Wetlands) &&
            board.AddCardToBoard(targetPlayer, modifiedTarget, BiomeType.Wetlands) &&
            modifiedSource.ModifyCurrentSize(1) &&
            board.ResolveGrappler(modifiedSource, modifiedTarget, 2),
            "Grappler should use current Size after a Size modification.");
    }

    private static void GrapplerRestrictionSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = GrapplerCard(50620);
        var target = GrapplerTarget(50621, 2, new List<KeywordType> { Keywords.Runner });
        var alreadyTapped = GrapplerTarget(50622);
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, alreadyTapped, BiomeType.Tundra) &&
            board.ResolveGrappler(source, target, 6) &&
            !target.CanActOnTurn(6) && !target.CanBlockOnTurn(6) &&
            target.CanActOnTurn(7) && target.CanBlockOnTurn(7) &&
            board.ResolveGrappler(source, alreadyTapped, 6) && alreadyTapped.IsTapped(),
            "Grappler should tap legal targets and restrict their actions through the current turn, including already-tapped targets.");

        var longerSource = GrapplerCard(50623);
        var longerTarget = GrapplerTarget(50624);
        Check(board.AddCardToBoard(sourcePlayer, longerSource, BiomeType.Wetlands) &&
            board.AddCardToBoard(targetPlayer, longerTarget, BiomeType.Wetlands) &&
            longerTarget.ExtendCannotActUntilTurn(10) &&
            board.ResolveGrappler(longerSource, longerTarget, 3) &&
            !longerTarget.CanActOnTurn(10) && longerTarget.CanActOnTurn(11),
            "Grappler should not shorten a longer existing action restriction.");

        Check(board.SendCardToTarpits(target) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            target.CanActOnTurn(6) && target.CanBlockOnTurn(6),
            "Leaving and re-entering play should clear Grappler restrictions.");
    }

    private static void GrapplerCombatIntegrationSmoke()
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = GrapplerCard(50630);
        var blocker = GrapplerTarget(50631);
        var blockerGrappler = GrapplerCard(50632);
        var combat = new CombatState();
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra) &&
            attacker.UntapCard() &&
            resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, combat, 1,
                grapplerTargets: new Dictionary<CardInstance, CardInstance> { [attacker] = blocker }) &&
            blocker.IsTapped() && combat.Attackers.Contains(attacker),
            "An attacking Grappler should apply its optional target without leaving combat.");

        var secondCombat = new CombatState();
        var smallAttacker = GrapplerTarget(50635, 2);
        Check(board.AddCardToBoard(defenderPlayer, blockerGrappler, BiomeType.Tundra) &&
            board.AddCardToBoard(attackerPlayer, smallAttacker, BiomeType.Tundra) &&
            blockerGrappler.UntapCard() && smallAttacker.UntapCard() &&
            resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { smallAttacker }, attackerPlayer, secondCombat, 1) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, smallAttacker, blockerGrappler,
                secondCombat, 1, smallAttacker) &&
            secondCombat.Blockers[smallAttacker].Contains(blockerGrappler) && smallAttacker.IsTapped(),
            "A blocking Grappler should apply its optional target to an enemy already in combat.");

        Check(board.SendCardToTarpits(attacker) && board.SendCardToTarpits(blocker) &&
            board.SendCardToTarpits(blockerGrappler),
            "The combat fixture should be cleanable between focused combat cases.");

        var noTargetCombat = new CombatState();
        var optionalAttacker = GrapplerCard(50633);
        var optionalDefender = GrapplerTarget(50634);
        Check(board.AddCardToBoard(attackerPlayer, optionalAttacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, optionalDefender, BiomeType.Tundra) &&
            optionalAttacker.UntapCard() &&
            resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { optionalAttacker }, attackerPlayer, noTargetCombat) &&
            noTargetCombat.Attackers.Contains(optionalAttacker),
            "Omitting an optional Grappler target should still allow attack declaration.");
    }

    private static void GrapplerAbilityInteractionSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = GrapplerCard(50640);
        var target = GrapplerTarget(50641, 2, new List<KeywordType> { Keywords.Runner });
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            target.ModifyCurrentHealth(-1, false) &&
            target.AddCounter("poison", 1) &&
            board.ResolveGrappler(source, target, 5) &&
            !target.CanActOnTurn(5) &&
            target.GetCurrentHealth() == 4 &&
            target.HasCounter("poison") &&
            target.HasKeyword(Keywords.Runner.Name),
            "Grappler should restrict activated use without removing passive keywords, counters, or damage.");

        Check(target.ExtendCannotActUntilTurn(8) && !target.CanActOnTurn(8),
            "A Grappler-restricted target should remain unable to use activated abilities during the restriction.");
    }
}
