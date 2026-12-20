internal static partial class SmokeTests
{
    private static CardInstance DeathThroesCard(long id)
    {
        return Instance(id, keywords: new List<KeywordType> { Keywords.DeathThroes });
    }

    private static void DeathThroesBlockerCombatSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            attacker.ModifyCurrentAttack(7),
            "The blocker should have Death Throes and the attacker should be lethal.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "Combat should resolve the Death Throes blocker.");
        Check(blocker.GetCurrentZoneName() == CardZones.Tarpits &&
            attacker.GetCurrentHealth() == 1,
            "A combat-lethal blocker should deal its printed ATK as Death Throes damage, ignoring the attacker's DEF.");
    }

    private static void DeathThroesUsesPrintedAttackSmoke()
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = Instance(27001);
        var blocker = DeathThroesCard(27002);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra) &&
            attacker.ModifyCurrentAttack(7),
            "The attacker should be able to kill the Death Throes blocker.");
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();
        var firstHit = resolver.ResolveFirstCombatHit(defenderPlayer, combat);
        Check(blocker.ModifyCurrentAttack(7),
            "The blocker should receive a current attack bonus after assignments are locked.");
        resolver.ApplyPendingCombatDamage(firstHit, combat);
        Check(blocker.GetCurrentZoneName() == CardZones.Tarpits &&
            blocker.GetCurrentAttack() == 10 &&
            attacker.GetCurrentHealth() == 1,
            "Death Throes should use printed ATK 3, not the modified current ATK 10.");
    }

    private static void DeathThroesAttackerCombatSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            attacker.ModifyCurrentHealth(-4, false),
            "The attacking Death Throes dinosaur should begin at lethal combat health.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "Combat should resolve the Death Throes attacker.");
        Check(attacker.GetCurrentZoneName() == CardZones.Tarpits &&
            blocker.GetCurrentHealth() == 1,
            "A combat-lethal attacker should damage the opposing blocker that contributed combat damage.");
    }

    private static void DeathThroesOnlyDamagesContributorSmoke()
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = DeathThroesCard(27003);
        var firstBlocker = Instance(27004);
        var secondBlocker = Instance(27005);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, firstBlocker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, secondBlocker, BiomeType.Tundra) &&
            attacker.UntapCard() &&
            firstBlocker.UntapCard() &&
            secondBlocker.UntapCard() &&
            attacker.ModifyCurrentHealthWithoutDeathResolution(-3, false) &&
            firstBlocker.ModifyCurrentAttack(7),
            "The Death Throes attacker and two legal blockers should be prepared for combat.");
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { firstBlocker, secondBlocker };
        combat.BeginDamageStep();
        var firstHit = resolver.ResolveFirstCombatHit(defenderPlayer, combat);
        resolver.ApplyPendingCombatDamage(firstHit, combat);
        Check(attacker.GetCurrentZoneName() == CardZones.Tarpits &&
            firstBlocker.GetCurrentHealth() == 1 &&
            secondBlocker.GetCurrentHealth() == 5,
            "Death Throes should damage only the blocker whose combat damage caused the death.");
    }

    private static void DeathThroesNonCombatExclusionsSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var manual = DeathThroesCard(27006);
        var spiked = DeathThroesCard(27007);
        var bleed = DeathThroesCard(27008);
        var poison = DeathThroesCard(27009);
        var target = Instance(27010);
        Check(board.AddCardToBoard(player, manual, BiomeType.Tundra) &&
            board.AddCardToBoard(player, spiked, BiomeType.Tundra) &&
            board.AddCardToBoard(player, bleed, BiomeType.Tundra) &&
            board.AddCardToBoard(player, poison, BiomeType.Tundra) &&
            board.AddCardToBoard(opponent, target, BiomeType.Tundra),
            "The Death Throes exclusion cards should enter play.");
        Check(manual.ModifyCurrentHealthWithoutDeathResolution(-5, false) &&
            board.ResolveLethalCard(manual) &&
            spiked.ModifyCurrentHealthWithoutDeathResolution(-5, false) &&
            spiked.AddKeyword(Keywords.Spiked.Name, 1) &&
            bleed.ModifyCurrentHealthWithoutDeathResolution(-4, false) &&
            bleed.AddCounter(Counters.Bleed.Name, 1) &&
            poison.AddCounter(Counters.Poison.Name, 3),
            "The non-combat Death Throes cases should be made lethal.");
        Check(spiked.SendToTarpits() &&
            bleed.SendToTarpits() &&
            poison.GetCurrentZoneName() == CardZones.Tarpits &&
            target.GetCurrentHealth() == 5,
            "Manual, Spiked, Bleed, and Poison deaths should not trigger Death Throes without combat damage.");
    }

    private static void DeathThroesSecondaryChainSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var attacker = DeathThroesCard(27011);
        var blocker = DeathThroesCard(27012);
        Check(board.AddCardToBoard(player, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(opponent, blocker, BiomeType.Tundra) &&
            attacker.ModifyCurrentHealthWithoutDeathResolution(-3, false) &&
            blocker.ModifyCurrentHealthWithoutDeathResolution(-2, false) &&
            attacker.ModifyCurrentAttack(2),
            "Both Death Throes combatants should be prepared for mutual lethal combat.");
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();
        var resolver = new CombatResolver(board);
        var firstHit = resolver.ResolveFirstCombatHit(opponent, combat);
        resolver.ApplyPendingCombatDamage(firstHit, combat);
        Check(attacker.GetCurrentZoneName() == CardZones.Tarpits &&
            blocker.GetCurrentZoneName() == CardZones.Tarpits,
            "A Death Throes chain should resolve both lethal combat deaths without resurrecting either card.");
    }

    private static void DeathThroesRegenerationSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(defenderPlayer.AddBiomass(2) &&
            blocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            blocker.AddKeyword(Keywords.Regeneration.Name, 1) &&
            attacker.ModifyCurrentAttack(7),
            "The blocker should have Death Throes, Regeneration, and a lethal attacker.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "Combat should resolve the regenerating Death Throes blocker.");
        Check(blocker.GetCurrentZoneName() == CardZones.InPlay &&
            blocker.GetCurrentHealth() == 5 &&
            blocker.IsTapped() &&
            attacker.GetCurrentHealth() == 4,
            "Regeneration should prevent Death Throes by keeping the dinosaur out of the Tarpits.");
    }

    private static void DeathThroesRejectsFriendlySourceSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var dead = DeathThroesCard(27013);
        var friendlySource = Instance(27014);
        Check(board.AddCardToBoard(player, dead, BiomeType.Tundra) &&
            board.AddCardToBoard(player, friendlySource, BiomeType.Tundra) &&
            dead.ModifyCurrentHealthWithoutDeathResolution(-5, false) &&
            board.ResolveLethalCard(dead, friendlySource),
            "A Death Throes dinosaur should still leave play when given a friendly source.");
        Check(dead.GetCurrentZoneName() == CardZones.Tarpits &&
            friendlySource.GetCurrentHealth() == 5,
            "Death Throes should not damage a friendly source.");
    }

    private static void DeathThroesDoesNotResolveTwiceSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var dead = DeathThroesCard(27015);
        var source = Instance(27016);
        Check(board.AddCardToBoard(player, dead, BiomeType.Tundra) &&
            board.AddCardToBoard(opponent, source, BiomeType.Tundra) &&
            dead.ModifyCurrentHealthWithoutDeathResolution(-5, false) &&
            board.ResolveLethalCard(dead, source) &&
            !board.ResolveLethalCard(dead, source),
            "A Death Throes death should not resolve again after the card leaves play.");
        Check(source.GetCurrentHealth() == 2,
            "The opposing source should receive exactly one printed-ATK Death Throes packet.");
    }

    private static void DeathThroesUnavailableSourceSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var dead = DeathThroesCard(27017);
        var source = Instance(27018);
        Check(board.AddCardToBoard(player, dead, BiomeType.Tundra) &&
            board.AddCardToBoard(opponent, source, BiomeType.Tundra) &&
            board.SendCardToTarpits(source) &&
            dead.ModifyCurrentHealthWithoutDeathResolution(-5, false) &&
            board.ResolveLethalCard(dead, source),
            "A Death Throes death should resolve even when its combat source has already left play.");
        Check(dead.GetCurrentZoneName() == CardZones.Tarpits &&
            source.GetCurrentHealth() == 5,
            "An unavailable combat source should not receive Death Throes damage.");
    }

    private static void DeathThroesDoubleStrikeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) &&
            blocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            attacker.ModifyCurrentAttack(7),
            "The Double Strike attacker should be able to kill the Death Throes blocker on hit one.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "Double Strike combat should resolve after the first hit kills the blocker.");
        Check(blocker.GetCurrentZoneName() == CardZones.Tarpits &&
            attacker.GetCurrentHealth() == 1,
            "Death Throes should trigger once, and a dead blocker should not participate in hit two.");
    }

    private static void DeathThroesZeroPrintedAttackSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var source = Instance(27019);
        var zeroData = new DinoCardData(
            "Zeroosaurus",
            TestCardIDs.FromInt(1),
            2,
            5,
            0,
            2,
            2,
            7,
            "species-12",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType> { Keywords.DeathThroes });
        var dead = new CardInstance(zeroData, 27020);
        Check(board.AddCardToBoard(player, dead, BiomeType.Tundra) &&
            board.AddCardToBoard(player, source, BiomeType.Tundra) &&
            dead.ModifyCurrentHealthWithoutDeathResolution(-5, false) &&
            board.ResolveLethalCard(dead, source),
            "A zero-ATK Death Throes dinosaur should still resolve its death event.");
        Check(dead.GetCurrentZoneName() == CardZones.Tarpits &&
            source.GetCurrentHealth() == 5,
            "Zero printed ATK should deal zero Death Throes damage.");
    }

    private static void DeathThroesThickHideSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            blocker.AddKeyword(Keywords.ThickHide.Name, 1) &&
            attacker.ModifyCurrentAttack(7),
            "Thick Hide should coexist with Death Throes on a lethal blocker.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "Thick Hide Death Throes combat should resolve.");
        Check(blocker.GetCurrentZoneName() == CardZones.Tarpits &&
            attacker.GetCurrentHealth() == 1,
            "Thick Hide should not suppress Death Throes.");
    }

    private static void DeathThroesDecomposeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            blocker.AddKeyword(Keywords.Decompose.Name, 1) &&
            attacker.ModifyCurrentAttack(7),
            "The blocker should have both Tarpits-triggered abilities.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "Death Throes and Decompose combat should resolve.");
        Check(blocker.GetCurrentZoneName() == CardZones.Tarpits &&
            defenderPlayer.GetCurrentBiomass() == 1 &&
            attacker.GetCurrentHealth() == 1,
            "Decompose should grant one Biomass while Death Throes deals one packet of damage.");
    }

    private static void DeathThroesGorgeOrderingSmoke()
    {
        var survivesGame = CreateCombatGame(out var survivesAttackerPlayer, out var survivesDefenderPlayer, out var survivesAttacker, out var survivesBlocker);
        Check(survivesAttacker.AddKeyword(Keywords.Gorge.Name, 1) &&
            survivesBlocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            survivesAttacker.ModifyCurrentAttack(7),
            "The surviving Gorge source should kill a Death Throes blocker.");
        Check(survivesGame.DeclareAttackers(survivesAttackerPlayer, new List<CardInstance> { survivesAttacker }) &&
            survivesGame.DeclareBlocker(survivesDefenderPlayer, survivesAttacker, survivesBlocker) &&
            survivesGame.FinishBlockerDeclaration() &&
            survivesGame.ResolveCombat() &&
            survivesBlocker.GetCurrentZoneName() == CardZones.Tarpits &&
            survivesAttacker.GetCurrentHealth() == 3,
            "Gorge should heal after Death Throes if its source remains in play.");

        var diesGame = CreateCombatGame(out var diesAttackerPlayer, out var diesDefenderPlayer, out var diesAttacker, out var diesBlocker);
        Check(diesAttacker.AddKeyword(Keywords.Gorge.Name, 1) &&
            diesBlocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            diesAttacker.ModifyCurrentAttack(7) &&
            diesAttacker.ModifyCurrentHealth(-2, false),
            "The second Gorge source should be vulnerable to Death Throes.");
        Check(diesGame.DeclareAttackers(diesAttackerPlayer, new List<CardInstance> { diesAttacker }) &&
            diesGame.DeclareBlocker(diesDefenderPlayer, diesAttacker, diesBlocker) &&
            diesGame.FinishBlockerDeclaration() &&
            diesGame.ResolveCombat() &&
            diesAttacker.GetCurrentZoneName() == CardZones.Tarpits,
            "Gorge should not heal a source killed by Death Throes.");
    }

    private static void DeathThroesStampedeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Stampede.Name, 1) &&
            blocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            attacker.ModifyCurrentAttack(7),
            "Stampede and Death Throes should be present for the blocked attack.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "Stampede Death Throes combat should resolve.");
        Check(blocker.GetCurrentZoneName() == CardZones.Tarpits &&
            attacker.GetCurrentHealth() == 1 &&
            defenderPlayer.GetHealth() == 37,
            "Death Throes should damage the attacker while Stampede separately deals excess damage to the player.");
    }

    private static void DeathThroesCombatModifierSmoke()
    {
        var punctureGame = CreateCombatGame(out var punctureAttackerPlayer, out var punctureDefenderPlayer, out var punctureAttacker, out var punctureBlocker);
        Check(punctureAttacker.AddKeyword(Keywords.Puncture.Name, 1) &&
            punctureBlocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            punctureAttacker.ModifyCurrentAttack(2),
            "Puncture should make the Death Throes blocker lethal with five attack.");
        Check(punctureGame.DeclareAttackers(punctureAttackerPlayer, new List<CardInstance> { punctureAttacker }) &&
            punctureGame.DeclareBlocker(punctureDefenderPlayer, punctureAttacker, punctureBlocker) &&
            punctureGame.FinishBlockerDeclaration() &&
            punctureGame.ResolveCombat() &&
            punctureBlocker.GetCurrentZoneName() == CardZones.Tarpits,
            "Puncture combat damage should still trigger Death Throes.");

        var crushGame = CreateCombatGame(out var crushAttackerPlayer, out var crushDefenderPlayer, out var crushAttacker, out var crushBlocker);
        Check(crushAttacker.AddKeyword(Keywords.Crush.Name, 1) &&
            crushBlocker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            crushAttacker.ModifyCurrentAttack(4),
            "Crush should reduce the blocker DEF before lethal combat damage.");
        Check(crushGame.DeclareAttackers(crushAttackerPlayer, new List<CardInstance> { crushAttacker }) &&
            crushGame.DeclareBlocker(crushDefenderPlayer, crushAttacker, crushBlocker) &&
            crushGame.FinishBlockerDeclaration() &&
            crushGame.ResolveCombat() &&
            crushBlocker.GetCurrentZoneName() == CardZones.Tarpits,
            "Crush combat damage should still trigger Death Throes.");

        var ambushBoard = new BoardState();
        var ambushAttackerPlayer = new PlayerState(new Deck());
        var ambushDefenderPlayer = new PlayerState(new Deck());
        var ambushAttacker = AquaticAmbushCard(27021);
        var ambushBlocker = DeathThroesCard(27022);
        Check(ambushBoard.AddCardToBoard(ambushAttackerPlayer, ambushAttacker, BiomeType.Wetlands) &&
            ambushAttacker.Migrate(BiomeType.Plains) &&
            ambushBoard.AddCardToBoard(ambushDefenderPlayer, ambushBlocker, BiomeType.Plains) &&
            ambushAttacker.ModifyCurrentAttack(2),
            "Aquatic Ambush should provide Puncture for the Death Throes combat.");
        var ambushCombat = CreateAquaticAmbushCombatState(ambushAttacker, ambushBlocker);
        var ambushResolver = new CombatResolver(ambushBoard);
        var ambushHit = ambushResolver.ResolveFirstCombatHit(ambushDefenderPlayer, ambushCombat);
        ambushResolver.ApplyPendingCombatDamage(ambushHit, ambushCombat);
        Check(ambushBlocker.GetCurrentZoneName() == CardZones.Tarpits &&
            ambushAttacker.GetCurrentHealth() == 1,
            "Aquatic Ambush Puncture should still trigger Death Throes.");
    }

    private static void DeathThroesSourceDamageTriggerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DeathThroes.Name, 1) &&
            attacker.AddKeyword(Keywords.Bleed.Name, 1) &&
            attacker.ModifyCurrentHealth(-4, false),
            "The attacker should be able to damage and then die during the same hit.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "The source-death combat should resolve.");
        Check(attacker.GetCurrentZoneName() == CardZones.Tarpits &&
            blocker.HasCounter(Counters.Bleed.Name),
            "A combat trigger created before the source dies should still resolve.");
    }

    private static void DeathThroesFearsomeChoiceSmoke()
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = DeathThroesCard(27023);
        var firstBlocker = Instance(27024);
        var chosenBlocker = Instance(27025);
        Check(attacker.AddKeyword(Keywords.Fearsome.Name, 1) &&
            board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, firstBlocker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, chosenBlocker, BiomeType.Tundra) &&
            attacker.ModifyCurrentAttack(11) &&
            attacker.ModifyCurrentHealthWithoutDeathResolution(-3, false),
            "The Fearsome Death Throes attacker and both blockers should enter a legal combat state.");

        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { firstBlocker, chosenBlocker };
        combat.BeginDamageStep();
        var pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, combat.Blockers[attacker], pendingDamage, combat);
        Check(pendingDamage.Any(eventData => eventData.source == firstBlocker && eventData.target == attacker && eventData.damage == 1) &&
            pendingDamage.Any(eventData => eventData.source == chosenBlocker && eventData.target == attacker && eventData.damage == 1),
            "Both Fearsome blockers should contribute combat damage to the Death Throes attacker.");

        Check(attacker.ModifyCurrentHealthWithoutDeathResolution(-2, false) &&
            board.ResolveLethalCard(attacker, chosenBlocker),
            "The Death Throes controller should be able to choose the second contributing blocker.");
        Check(attacker.GetCurrentZoneName() == CardZones.Tarpits &&
            firstBlocker.GetCurrentHealth() == 5 &&
            chosenBlocker.GetCurrentHealth() == 2,
            "Death Throes should damage only the chosen opposing contributor.");
    }
}
