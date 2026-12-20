internal static partial class SmokeTests
{
    private static CardInstance DevastatePhenomenon(long id)
    {
        return new CardInstance(
            new EffectCardData($"Devastate Phenomenon {id}", TestCardIDs.FromInt((int)id), 0, 990, CardType.Phenomenon),
            id);
    }

    private static CardInstance InstantCard(long id)
    {
        return new CardInstance(
            new EffectCardData($"Instant {id}", TestCardIDs.FromInt((int)id), 0, 991, CardType.Instant),
            id);
    }

    private static CombatState DevastateCombat(
        BoardState board,
        PlayerState attackerPlayer,
        CardInstance attacker,
        CardInstance? target = null)
    {
        var resolver = new CombatResolver(board);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Plains),
            "The Devastate attacker should enter play.");
        Check(attacker.UntapCard(),
            "The direct combat attacker should be untapped before declaration.");
        var combat = new CombatState();
        combat.BeginCombat();
        var targets = target == null
            ? null
            : new Dictionary<CardInstance, CardInstance> { [attacker] = target };
        Check(resolver.DeclareAttackers(
                attackerPlayer,
                new List<CardInstance> { attacker },
                attackerPlayer,
                combat,
                targets),
            "The attacker declaration should succeed.");
        return combat;
    }

    private static void DevastateBasicSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var phenomenonOwner = new PlayerState(new Deck());
        var attacker = Instance(60000, keywords: new List<KeywordType> { Keywords.Devastate });
        var phenomenon = DevastatePhenomenon(60001);

        Check(board.AddPhenomenonToBoard(phenomenonOwner, phenomenon),
            "The target Phenomenon should become current.");
        var combat = DevastateCombat(board, attackerPlayer, attacker, phenomenon);
        Check(combat.Attackers.Contains(attacker) && attacker.IsTapped(),
            "A Devastate attacker should remain in combat and tap normally.");
        Check(phenomenon.GetCurrentZoneName() == CardZones.Tarpits &&
            phenomenonOwner.Tarpits.Contains(phenomenon) &&
            board.CurrentPhenomenon != phenomenon &&
            !board.IsCurrentPhenomenon(phenomenon) &&
            board.GetController(phenomenon) == null,
            "Devastate should destroy the current Phenomenon and clear its board state.");

        var ordinary = Instance(60002);
        Check(board.AddCardToBoard(attackerPlayer, ordinary, BiomeType.Plains) &&
            ordinary.UntapCard(),
            "A normal Dinosaur should enter play.");
        var ordinaryCombat = new CombatState();
        ordinaryCombat.BeginCombat();
        Check(new CombatResolver(board).DeclareAttackers(
                attackerPlayer, new List<CardInstance> { ordinary }, attackerPlayer, ordinaryCombat),
            "A Dinosaur without Devastate should attack normally.");
    }

    private static void DevastateTargetValidationSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var owner = new PlayerState(new Deck());
        var source = Instance(60010, keywords: new List<KeywordType> { Keywords.Devastate });
        var current = DevastatePhenomenon(60011);
        var otherPhenomenon = DevastatePhenomenon(60012);
        var dinosaur = Instance(60013);
        var instant = InstantCard(60014);
        var adaptation = new CardInstance(
            new EffectCardData("Adaptation", TestCardIDs.FromInt(60015), 0, 992, CardType.Adaptation), 60015);

        Check(board.AddPhenomenonToBoard(owner, current) &&
            board.AddCardToBoard(player, source, BiomeType.Plains),
            "The validation fixture should enter the source and current Phenomenon.");
        Check(!board.ResolveDevastate(source, null!) &&
            !board.ResolveDevastate(source, dinosaur) &&
            !board.ResolveDevastate(source, instant) &&
            !board.ResolveDevastate(source, adaptation) &&
            !board.ResolveDevastate(source, otherPhenomenon),
            "Null, non-Phenomenon, non-current, and non-play targets should be rejected.");
        Check(board.CurrentPhenomenon == current && current.GetCurrentZoneName() == CardZones.InPlay,
            "Rejected Devastate targets should leave the current Phenomenon unchanged.");

        Check(current.SendToHand() && owner.Hand.Push(current),
            "The current Phenomenon should be movable for hand validation.");
        Check(!board.ResolveDevastate(source, current),
            "A Phenomenon no longer in play should not be a valid Devastate target.");

        var nonDevastate = Instance(60016);
        Check(board.AddCardToBoard(player, nonDevastate, BiomeType.Plains) &&
            !board.ResolveDevastate(nonDevastate, otherPhenomenon),
            "A Dinosaur without Devastate should not resolve it through BoardState.");
        Check(!board.ResolveDevastate(Instance(60017, keywords: new List<KeywordType> { Keywords.Devastate }), otherPhenomenon),
            "A Devastate source outside play should be rejected.");
    }

    private static void DevastateFailedTargetSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var owner = new PlayerState(new Deck());
        var source = Instance(60020, keywords: new List<KeywordType> { Keywords.Devastate });
        var phenomenon = DevastatePhenomenon(60021);
        Check(board.AddPhenomenonToBoard(owner, phenomenon),
            "The failed-target fixture should have a current Phenomenon.");
        var combat = DevastateCombat(board, player, source, Instance(60022));
        Check(combat.Attackers.Contains(source) &&
            board.CurrentPhenomenon == phenomenon &&
            phenomenon.GetCurrentZoneName() == CardZones.InPlay,
            "An invalid target should not cancel the attack or alter the Phenomenon.");

        var leavingTarget = DevastatePhenomenon(60023);
        Check(leavingTarget.SendToHand() && owner.Hand.Push(leavingTarget) &&
            !board.ResolveDevastate(source, leavingTarget),
            "A target that left play before resolution should fail cleanly.");
    }

    private static void DevastateMultipleAttackersSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var owner = new PlayerState(new Deck());
        var first = Instance(60030, keywords: new List<KeywordType> { Keywords.Devastate });
        var second = Instance(60031, keywords: new List<KeywordType> { Keywords.Devastate });
        var ordinary = Instance(60032);
        var phenomenon = DevastatePhenomenon(60033);
        Check(board.AddPhenomenonToBoard(owner, phenomenon) &&
            board.AddCardToBoard(player, first, BiomeType.Plains) &&
            board.AddCardToBoard(player, second, BiomeType.Plains) &&
            board.AddCardToBoard(player, ordinary, BiomeType.Plains) &&
            first.UntapCard() && second.UntapCard() && ordinary.UntapCard(),
            "The multiple-attacker fixture should enter play.");

        var resolver = new CombatResolver(board);
        var combat = new CombatState();
        combat.BeginCombat();
        var targets = new Dictionary<CardInstance, CardInstance>
        {
            [first] = phenomenon,
            [second] = phenomenon,
            [ordinary] = phenomenon,
            [Instance(60034, keywords: new List<KeywordType> { Keywords.Devastate })] = phenomenon
        };
        Check(resolver.DeclareAttackers(
                player,
                new List<CardInstance> { first, second, ordinary },
                player,
                combat,
                targets),
            "Multiple attackers should declare even when some Devastate targets fail.");
        Check(combat.Attackers.Count == 3 &&
            phenomenon.GetCurrentZoneName() == CardZones.Tarpits &&
            board.CurrentPhenomenon != phenomenon,
            "Only the first valid Devastate resolution should destroy the Phenomenon.");
    }

    private static void DevastateTimingSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var owner = new PlayerState(new Deck());
        var source = Instance(60040, keywords: new List<KeywordType> { Keywords.Devastate });
        var phenomenon = DevastatePhenomenon(60041);
        Check(board.AddPhenomenonToBoard(owner, phenomenon) &&
            board.AddCardToBoard(player, source, BiomeType.Plains),
            "The timing fixture should enter play.");
        Check(board.CurrentPhenomenon == phenomenon,
            "Entering play should not resolve Devastate.");
        Check(source.IsTapped() && board.CurrentPhenomenon == phenomenon,
            "Tapping alone should not resolve Devastate.");
        Check(source.UntapCard(), "The timing source should be untapped for combat.");

        var combat = new CombatState();
        combat.BeginCombat();
        var resolver = new CombatResolver(board);
        Check(resolver.DeclareAttackers(player, new List<CardInstance> { source }, player, combat,
                new Dictionary<CardInstance, CardInstance> { [source] = phenomenon }) &&
            board.CurrentPhenomenon != phenomenon,
            "Devastate should resolve during attacker declaration.");
    }

    private static void DevastateCombatContinuationSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var owner = new PlayerState(new Deck());
        var source = Instance(60050, keywords: new List<KeywordType> { Keywords.Devastate });
        var phenomenon = DevastatePhenomenon(60051);
        Check(board.AddPhenomenonToBoard(owner, phenomenon),
            "The combat continuation fixture should enter play.");
        var combat = DevastateCombat(board, player, source, phenomenon);
        var defender = new PlayerState(new Deck());
        var pending = new CombatResolver(board).ResolveFirstCombatHit(defender, combat);
        Check(pending.Count == 0 && defender.GetHealth() == 37,
            "Devastate should not deal extra combat damage; normal attack damage should still resolve.");
    }
}
