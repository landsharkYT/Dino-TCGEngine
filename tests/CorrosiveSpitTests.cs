internal static partial class SmokeTests
{
    private static CardInstance CorrosiveDinosaur(
        long id,
        bool attacker = false,
        List<string>? traits = null,
        List<KeywordType>? keywords = null)
    {
        return Instance(
            id,
            traits: traits ?? new List<string> { attacker ? Traits.Carnivore : Traits.Herbivore },
            keywords: keywords ?? new List<KeywordType>());
    }

    private static void CorrosiveCombatFixture(
        out BoardState board,
        out CombatResolver resolver,
        out PlayerState attackerPlayer,
        out PlayerState defenderPlayer,
        out CardInstance attacker,
        out CardInstance blocker,
        bool attackerSpit = true,
        bool blockerSpit = false,
        List<string>? attackerTraits = null)
    {
        board = new BoardState();
        resolver = new CombatResolver(board);
        attackerPlayer = new PlayerState(new Deck());
        defenderPlayer = new PlayerState(new Deck());
        attacker = CorrosiveDinosaur(50500, true, attackerTraits,
            attackerSpit ? new List<KeywordType> { Keywords.CorrosiveSpit } : new List<KeywordType>());
        blocker = CorrosiveDinosaur(50501, false, null,
            blockerSpit ? new List<KeywordType> { Keywords.CorrosiveSpit } : new List<KeywordType>());
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra) &&
            attacker.UntapCard() && blocker.UntapCard(),
            "The Corrosive Spit combat fixture should contain untapped combatants.");
    }

    private static CardInstance AttachTestAdaptation(BoardState board, PlayerState owner, CardInstance host, long id)
    {
        var adaptation = new CardInstance(
            new EffectCardData($"Corrosive Adaptation {id}", TestCardIDs.FromInt(1), 1, 1, CardType.Adaptation),
            id);
        Check(adaptation.SendToHand() && owner.Hand.Push(adaptation) &&
            board.AttachAdaptation(owner, host, adaptation),
            "The Corrosive Spit test Adaptation should attach through BoardState.");
        return adaptation;
    }

    private static bool DeclareCorrosiveBlock(
        BoardState board,
        CombatResolver resolver,
        PlayerState attackerPlayer,
        PlayerState defenderPlayer,
        CardInstance attacker,
        CardInstance blocker,
        out CombatState combat,
        int turn = 1)
    {
        combat = new CombatState();
        return resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, combat) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, blocker, combat, turn);
    }

    private static void CorrosiveSpitAttackerSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker);
        var adaptation = AttachTestAdaptation(board, defenderPlayer, blocker, 50502);
        Check(DeclareCorrosiveBlock(board, resolver, attackerPlayer, defenderPlayer, attacker, blocker,
                out var combat) &&
            adaptation.IsInTarpits() && blocker.GetAttachedCards().Count == 0 &&
            combat.Blockers[attacker].Contains(blocker),
            "An attacking Corrosive Spit dinosaur should destroy the blocker’s Adaptations before combat damage.");
    }

    private static void CorrosiveSpitBlockerSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker, attackerSpit: false, blockerSpit: true);
        var adaptation = AttachTestAdaptation(board, attackerPlayer, attacker, 50503);
        Check(DeclareCorrosiveBlock(board, resolver, attackerPlayer, defenderPlayer, attacker, blocker,
                out _) &&
            adaptation.IsInTarpits() && attacker.GetAttachedCards().Count == 0,
            "A blocking Corrosive Spit dinosaur should destroy the attacker’s Adaptations before combat damage.");
    }

    private static void CorrosiveSpitBothSidesSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker, attackerSpit: true, blockerSpit: true);
        var attackerAdaptation = AttachTestAdaptation(board, attackerPlayer, attacker, 50504);
        var blockerAdaptation = AttachTestAdaptation(board, defenderPlayer, blocker, 50505);
        Check(DeclareCorrosiveBlock(board, resolver, attackerPlayer, defenderPlayer, attacker, blocker,
                out _) && attackerAdaptation.IsInTarpits() && blockerAdaptation.IsInTarpits() &&
            attacker.GetAttachedCards().Count == 0 && blocker.GetAttachedCards().Count == 0,
            "Both Corrosive Spit dinosaurs should destroy the opposing Adaptations in one block declaration.");
    }

    private static void CorrosiveSpitMultipleAndNonAdaptationSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker);
        var first = AttachTestAdaptation(board, defenderPlayer, blocker, 50506);
        var second = AttachTestAdaptation(board, defenderPlayer, blocker, 50507);
        var instant = new CardInstance(
            new EffectCardData("Attached Instant", TestCardIDs.FromInt(1), 1, 1, CardType.Instant),
            50508);
        Check(instant.SendToHand() && defenderPlayer.Hand.Push(instant) && instant.SendToAttached() &&
            blocker.AttachCard(instant) &&
            DeclareCorrosiveBlock(board, resolver, attackerPlayer, defenderPlayer, attacker, blocker,
                out _) && first.IsInTarpits() && second.IsInTarpits() &&
            blocker.FindAttachedCard(instant.GetInstanceID()) == instant &&
            instant.GetCurrentZoneName() == CardZones.Attached,
            "Corrosive Spit should destroy multiple Adaptations while preserving non-Adaptation attachments.");
    }

    private static void CorrosiveSpitNoKeywordSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker,
            attackerSpit: false, blockerSpit: false);
        var adaptation = AttachTestAdaptation(board, defenderPlayer, blocker, 50509);
        Check(DeclareCorrosiveBlock(board, resolver, attackerPlayer, defenderPlayer, attacker, blocker,
                out _) && adaptation.GetCurrentZoneName() == CardZones.Attached &&
            blocker.FindAttachedCard(adaptation.GetInstanceID()) == adaptation,
            "A dinosaur without Corrosive Spit should not destroy Adaptations.");
    }

    private static void CorrosiveSpitNoAdaptationSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker);
        Check(DeclareCorrosiveBlock(board, resolver, attackerPlayer, defenderPlayer, attacker, blocker,
                out var combat) && combat.Blockers[attacker].Contains(blocker),
            "Corrosive Spit should allow a block to proceed when the opposing dinosaur has no Adaptations.");
    }

    private static void CorrosiveSpitBeforeDamageSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.CorrosiveSpit.Name, 1) && blocker.AddKeyword(Keywords.Spiked.Name, 1), "The attacker should have Corrosive Spit and the blocker should have Spiked.");
        var adaptation = AttachTestAdaptation(game.Board, defenderPlayer, blocker, 50515);
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Corrosive Spit attacker and Spiked blocker should be declared.");
        Check(adaptation.IsInTarpits() && attacker.GetCurrentHealth() == 5, "Corrosive Spit should destroy the Adaptation while Spiked is still held.");
        Check(game.FinishBlockerDeclaration(), "Finishing blocker declaration should queue Spiked damage.");
        BeachedTestFixtures.ResolveTopEffect(game);
        Check(attacker.GetCurrentHealth() == 3, "Spiked should deal damage after Corrosive Spit cleanup and before combat damage.");
    }

    private static void CorrosiveSpitInvalidBlockSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker,
            attackerSpit: true, blockerSpit: true, attackerTraits: new List<string> { Traits.Flying });
        var adaptation = AttachTestAdaptation(board, defenderPlayer, blocker, 50510);
        var combat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, combat) &&
            !resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, blocker, combat, 1) &&
            adaptation.GetCurrentZoneName() == CardZones.Attached &&
            !combat.Blockers[attacker].Contains(blocker),
            "An invalid block should not trigger Corrosive Spit cleanup.");
    }

    private static void CorrosiveSpitDoubleStrikeSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker);
        attacker.AddKeyword(Keywords.DoubleStrike.Name, 1);
        var adaptation = AttachTestAdaptation(board, defenderPlayer, blocker, 50511);
        Check(DeclareCorrosiveBlock(board, resolver, attackerPlayer, defenderPlayer, attacker, blocker,
                out var combat) && resolver.FinishBlockerDeclaration(combat, attackerPlayer, 1) &&
            adaptation.IsInTarpits() && defenderPlayer.Tarpits.Size() == 1,
            "Corrosive Spit should destroy an Adaptation once at declaration, not once per Double Strike hit.");
    }

    private static void CorrosiveSpitMissingOwnerSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker);
        var adaptation = new CardInstance(
            new EffectCardData("Ownerless Adaptation", TestCardIDs.FromInt(1), 1, 1, CardType.Adaptation),
            50512);
        Check(adaptation.SendToHand() && defenderPlayer.Hand.Push(adaptation) &&
            adaptation.SendToAttached() && blocker.AttachCard(adaptation) &&
            !DeclareCorrosiveBlock(board, resolver, attackerPlayer, defenderPlayer, attacker, blocker,
                out _) && adaptation.GetCurrentZoneName() == CardZones.Attached &&
            blocker.FindAttachedCard(adaptation.GetInstanceID()) == adaptation,
            "A missing Adaptation owner should reject Corrosive Spit safely without partial cleanup.");
    }

    private static void CorrosiveSpitAtomicMissingOwnerSmoke()
    {
        CorrosiveCombatFixture(out var board, out var resolver, out var attackerPlayer,
            out var defenderPlayer, out var attacker, out var blocker,
            attackerSpit: true, blockerSpit: true);
        var ownedAttackerAdaptation = AttachTestAdaptation(board, attackerPlayer, attacker, 50517);
        var ownerlessBlockerAdaptation = new CardInstance(
            new EffectCardData("Ownerless Blocker Adaptation", TestCardIDs.FromInt(1), 1, 1, CardType.Adaptation),
            50518);
        Check(ownerlessBlockerAdaptation.SendToHand() && defenderPlayer.Hand.Push(ownerlessBlockerAdaptation) &&
            ownerlessBlockerAdaptation.SendToAttached() && blocker.AttachCard(ownerlessBlockerAdaptation),
            "The blocker should receive an attached Adaptation without an owner mapping.");

        var combat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }, attackerPlayer, combat) &&
            !resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, attacker, blocker, combat, 1) &&
            attacker.FindAttachedCard(ownedAttackerAdaptation.GetInstanceID()) == ownedAttackerAdaptation &&
            ownedAttackerAdaptation.GetCurrentZoneName() == CardZones.Attached &&
            blocker.FindAttachedCard(ownerlessBlockerAdaptation.GetInstanceID()) == ownerlessBlockerAdaptation &&
            ownerlessBlockerAdaptation.GetCurrentZoneName() == CardZones.Attached &&
            !combat.Blockers[attacker].Contains(blocker),
            "An ownerless Adaptation should fail both Corrosive Spit cleanups atomically without adding the blocker to combat.");
    }

    private static void CorrosiveSpitRepeatedCleanupSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Instance(50513);
        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra),
            "The repeated-cleanup host should enter play.");
        var adaptation = AttachTestAdaptation(board, owner, host, 50514);
        Check(board.DestroyAttachedAdaptations(host) &&
            board.DestroyAttachedAdaptations(host) &&
            adaptation.IsInTarpits() && owner.Tarpits.Size() == 1,
            "Repeated Corrosive Spit cleanup should not duplicate Tarpit transfers.");
    }
}
