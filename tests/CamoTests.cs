internal static partial class SmokeTests
{
    private static CardInstance CamoDinosaur(long id, List<KeywordType>? keywords = null, List<string>? traits = null)
    {
        var allKeywords = new List<KeywordType> { Keywords.Camo };
        if (keywords != null)
        {
            allKeywords.AddRange(keywords);
        }
        return Instance(id, traits: traits, keywords: allKeywords);
    }

    private static void CamoCombatFixture(
        out BoardState board,
        out CombatResolver resolver,
        out PlayerState attackerPlayer,
        out PlayerState defenderPlayer,
        out CardInstance attacker,
        out CardInstance blocker,
        List<KeywordType>? attackerKeywords = null,
        List<KeywordType>? blockerKeywords = null,
        List<string>? attackerTraits = null)
    {
        board = new BoardState();
        resolver = new CombatResolver(board);
        attackerPlayer = new PlayerState(new Deck());
        defenderPlayer = new PlayerState(new Deck());
        attacker = CamoDinosaur(50600, attackerKeywords, attackerTraits);
        blocker = CamoDinosaur(50601, blockerKeywords);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra) &&
            attacker.UntapCard() && blocker.UntapCard(),
            "The Camo combat fixture should contain untapped combatants.");
    }

    private static bool DeclareCamoAttack(
        CombatResolver resolver,
        PlayerState attackerPlayer,
        CardInstance attacker,
        out CombatState combat)
    {
        combat = new CombatState();
        return resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, combat);
    }

    private static bool DeclareCamoBlock(
        CombatResolver resolver,
        PlayerState attackerPlayer,
        PlayerState defenderPlayer,
        CardInstance attacker,
        CardInstance blocker,
        out CombatState combat)
    {
        combat = new CombatState();
        return resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, combat) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, blocker, combat, 1);
    }

    private static void CamoStateSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var camo = CamoDinosaur(50602);
        var ordinary = Instance(50603);
        Check(board.AddCardToBoard(player, camo, BiomeType.Tundra) && camo.IsCamoActive() &&
            board.AddCardToBoard(player, ordinary, BiomeType.Tundra) && !ordinary.IsCamoActive() &&
            camo.IsCamoActive() && camo.BreakCamo() && !camo.IsCamoActive() &&
            !camo.BreakCamo(),
            "Camo should start active, remain active until broken, and make repeated BreakCamo harmless.");
    }

    private static void CamoLeavingPlaySmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var camo = CamoDinosaur(50604);
        Check(board.AddCardToBoard(player, camo, BiomeType.Tundra) && camo.BreakCamo() &&
            board.SendCardToTarpits(camo) && camo.IsCamoActive() &&
            board.AddCardToBoard(player, camo, BiomeType.Tundra) && camo.IsCamoActive() &&
            camo.BreakCamo() && board.RemoveCardFromBoard(camo) && camo.SendToExile() && camo.IsCamoActive() &&
            board.AddCardToBoard(player, camo, BiomeType.Tundra) && camo.BreakCamo() &&
            board.RemoveCardFromBoard(camo) && camo.SendToHand() && camo.IsCamoActive(),
            "Tarpits, Exile, and Hand transitions should reset Camo before the dinosaur returns to play.");

        var staying = CamoDinosaur(50605);
        Check(board.AddCardToBoard(player, staying, BiomeType.Tundra) &&
            staying.BreakCamo() && staying.IsInPlay() && !staying.IsCamoActive(),
            "Camo should remain broken while the dinosaur stays in play.");
    }

    private static void CamoAttackDeclarationSmoke()
    {
        CamoCombatFixture(out _, out var resolver, out var attackerPlayer,
            out _, out var attacker, out _);
        Check(!attacker.IsTapped() && attacker.IsCamoActive() &&
            DeclareCamoAttack(resolver, attackerPlayer, attacker, out var combat) &&
            !attacker.IsCamoActive() && attacker.IsTapped() && combat.Attackers.Contains(attacker),
            "A successful attack declaration should break Camo for that attacker before later combat effects.");

        var second = CamoDinosaur(50606);
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        Check(board.AddCardToBoard(player, second, BiomeType.Tundra) && second.UntapCard() && second.IsCamoActive() &&
            !second.IsTapped() && second.IsCamoActive(),
            "An undeclared Camo attacker should remain active while another dinosaur attacks.");
    }

    private static void CamoAttackFailureSmoke()
    {
        CamoCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out _);
        attacker.TapCard();
        Check(!DeclareCamoAttack(resolver, attackerPlayer, attacker, out _),
            "A tapped Camo attacker should fail declaration.");
        Check(attacker.IsCamoActive(), "A failed tapped attack should preserve Camo.");

        var cold = CamoDinosaur(50607, traits: new List<string> { Traits.Ectotherm });
        Check(board.AddCardToBoard(attackerPlayer, cold, BiomeType.Tundra) &&
            cold.UntapCard(),
            "The cold-biome Camo attacker should enter the fixture.");
        var coldCombat = new CombatState();
        Check(!resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { cold }, attackerPlayer, coldCombat) &&
            cold.IsCamoActive(),
            "A cold-biome attack failure should preserve Camo.");

        var foreign = CamoDinosaur(50608);
        Check(board.AddCardToBoard(defenderPlayer, foreign, BiomeType.Tundra) && foreign.UntapCard(),
            "The foreign Camo attacker should enter under the opposing controller.");
        Check(!resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { foreign }, attackerPlayer, new CombatState()) &&
            foreign.IsCamoActive(),
            "An ownership failure should preserve Camo.");
    }

    private static void CamoBlockDeclarationSmoke()
    {
        CamoCombatFixture(out _, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.IsCamoActive() &&
            DeclareCamoBlock(resolver, attackerPlayer, defenderPlayer, attacker, blocker, out var combat) &&
            !blocker.IsCamoActive() && combat.Blockers[attacker].Contains(blocker),
            "A successful block declaration should break Camo for that blocker.");
    }

    private static void CamoBlockFailureSmoke()
    {
        CamoCombatFixture(out _, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker,
            attackerTraits: new List<string> { Traits.Flying });
        var flyingCombat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, flyingCombat) &&
            !resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, blocker, flyingCombat, 1) &&
            blocker.IsCamoActive(),
            "A Flying restriction failure should preserve blocker Camo.");

        CamoCombatFixture(out var aquaticBoard, out var aquaticResolver, out attackerPlayer,
            out defenderPlayer, out attacker, out blocker);
        var aquatic = CamoDinosaur(50609, traits: new List<string> { Traits.Aquatic });
        var aquaticBlocker = CamoDinosaur(50610);
        Check(aquaticBoard.AddCardToBoard(attackerPlayer, aquatic, BiomeType.Wetlands) &&
            aquaticBoard.AddCardToBoard(defenderPlayer, aquaticBlocker, BiomeType.Wetlands) &&
            aquatic.UntapCard() && aquaticBlocker.UntapCard(),
            "The Aquatic blocking fixture should enter Wetlands.");
        var aquaticCombat = new CombatState();
        Check(aquaticResolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { aquatic }, attackerPlayer, aquaticCombat) &&
            !aquaticResolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, aquatic, aquaticBlocker, aquaticCombat, 1) &&
            aquaticBlocker.IsCamoActive(),
            "An Aquatic restriction failure should preserve blocker Camo.");
    }

    private static void CamoBlockRestrictionFailuresSmoke()
    {
        CamoCombatFixture(out var apexBoard, out var apexResolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker,
            attackerKeywords: new List<KeywordType> { Keywords.Apex });
        attacker.ModifyCurrentSize(1);
        var apexCombat = new CombatState();
        Check(apexResolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, apexCombat) &&
            !apexResolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, blocker, apexCombat, 1) &&
            blocker.IsCamoActive(),
            "An Apex restriction failure should preserve blocker Camo.");

        CamoCombatFixture(out var intimidatedBoard, out var intimidatedResolver, out attackerPlayer,
            out defenderPlayer, out attacker, out blocker);
        Check(blocker.ExtendCannotBlockUntilTurn(1), "The blocker should receive Intimidate's blocking restriction.");
        var intimidatedCombat = new CombatState();
        Check(intimidatedResolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, intimidatedCombat) &&
            !intimidatedResolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, blocker, intimidatedCombat, 1) &&
            blocker.IsCamoActive(),
            "An Intimidate restriction failure should preserve blocker Camo.");

        CamoCombatFixture(out var tappedBoard, out var tappedResolver, out attackerPlayer,
            out defenderPlayer, out attacker, out blocker);
        blocker.TapCard();
        var tappedCombat = new CombatState();
        Check(tappedResolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, tappedCombat) &&
            !tappedResolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, blocker, tappedCombat, 1) &&
            blocker.IsCamoActive(),
            "A tapped-blocker failure should preserve Camo.");
    }

    private static void CamoFearsomeAndMultipleCombatantsSmoke()
    {
        CamoCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var firstBlocker,
            attackerKeywords: new List<KeywordType> { Keywords.Fearsome });
        var secondBlocker = CamoDinosaur(50611);
        Check(board.AddCardToBoard(defenderPlayer, secondBlocker, BiomeType.Tundra) && secondBlocker.UntapCard(),
            "The second Fearsome blocker should enter play.");
        var combat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, combat) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, firstBlocker, combat, 1) &&
            !firstBlocker.IsCamoActive() && secondBlocker.IsCamoActive() &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, secondBlocker, combat, 1) &&
            !secondBlocker.IsCamoActive() && combat.Blockers[attacker].Count == 2,
            "Each successfully declared Camo blocker should break independently in a Fearsome combat.");

        CamoCombatFixture(out _, out resolver, out attackerPlayer,
            out defenderPlayer, out attacker, out firstBlocker);
        attacker.AddKeyword(Keywords.Fearsome.Name, 1);
        var fearsomeCombat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, fearsomeCombat) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, firstBlocker, fearsomeCombat, 1) &&
            !resolver.FinishBlockerDeclaration(fearsomeCombat, attackerPlayer, 1) && !firstBlocker.IsCamoActive(),
            "A successfully declared blocker should break Camo even if the final Fearsome validation fails.");
    }

    private static void CamoLeavingCombatSmoke()
    {
        CamoCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker);
        var combat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, combat) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, blocker, combat, 1) &&
            !attacker.IsCamoActive() && !blocker.IsCamoActive(),
            "A Camo attacker and blocker should both break during the same combat.");
        combat.Attackers.Remove(attacker);
        combat.Blockers[attacker].Remove(blocker);
        Check(attacker.IsInPlay() && blocker.IsInPlay() && !attacker.IsCamoActive() && !blocker.IsCamoActive(),
            "Leaving combat without leaving play should not restore Camo.");
        Check(board.SendCardToTarpits(attacker) && attacker.IsCamoActive(),
            "A declared Camo dinosaur should regain Camo after leaving play and being reset.");
    }

    private static void CamoReplaySmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var camo = CamoDinosaur(50612);
        Check(board.AddCardToBoard(player, camo, BiomeType.Tundra) && camo.BreakCamo() &&
            board.SendCardToTarpits(camo) && board.AddCardToBoard(player, camo, BiomeType.Tundra) &&
            camo.IsCamoActive(),
            "A Camo dinosaur should regain Camo when it leaves play and is replayed.");
    }
}
