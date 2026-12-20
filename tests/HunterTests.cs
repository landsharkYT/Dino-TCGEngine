internal static partial class SmokeTests
{
    private static CardInstance HunterDinosaur(long id, int size = 4, List<KeywordType>? keywords = null)
    {
        var allKeywords = new List<KeywordType> { Keywords.Hunter };
        if (keywords != null) allKeywords.AddRange(keywords);
        return new CardInstance(
            new DinoCardData("Hunter", TestCardIDs.FromInt(1), 2, 5, 3, 2, size, 7, "species-12", (int)TribeType.Tyrannosaurs,
                new List<string> { Traits.Carnivore }, allKeywords), id);
    }

    private static CardInstance HunterTarget(long id, int size = 2, List<string>? traits = null, List<KeywordType>? keywords = null)
    {
        return new CardInstance(
            new DinoCardData("Hunter Target", TestCardIDs.FromInt(1), 2, 5, 3, 2, size, 7, "species-12", (int)TribeType.Tyrannosaurs,
                traits ?? new List<string> { Traits.Herbivore }, keywords ?? new List<KeywordType>()), id);
    }

    private static void PutUntapped(BoardState board, PlayerState owner, CardInstance card, BiomeType biome)
    {
        Check(board.AddCardToBoard(owner, card, biome) && card.UntapCard(),
            "Hunter fixture cards should enter play and be untapped before combat.");
    }

    private static void HunterSelectionValidationSmoke()
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var hunter = HunterDinosaur(50700);
        var legal = HunterTarget(50701);
        var friendly = HunterTarget(50702);
        var otherBiome = HunterTarget(50703);
        var tapped = HunterTarget(50704);
        var flying = HunterTarget(50705, traits: new List<string> { Traits.Flying });
        var aquatic = HunterTarget(50706, traits: new List<string> { Traits.Aquatic });
        var apex = HunterTarget(50707, size: 1, keywords: new List<KeywordType> { Keywords.Apex });

        PutUntapped(board, attackerPlayer, hunter, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, legal, BiomeType.Tundra);
        PutUntapped(board, attackerPlayer, friendly, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, otherBiome, BiomeType.Wetlands);
        PutUntapped(board, defenderPlayer, tapped, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, flying, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, aquatic, BiomeType.Wetlands);
        PutUntapped(board, defenderPlayer, apex, BiomeType.Tundra);
        Check(tapped.TapCard(), "The tapped Hunter target fixture should be tapped.");

        var combat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { hunter }, attackerPlayer, combat, 1,
                hunterTargets: new Dictionary<CardInstance, CardInstance> { [hunter] = legal }) &&
            combat.HunterTargets[hunter] == legal,
            "Hunter should accept a legal opposing blocker in the same biome.");

        Check(!resolver.CanBlock(friendly, hunter, attackerPlayer, 1) &&
            !resolver.CanBlock(otherBiome, hunter, attackerPlayer, 1) &&
            !resolver.CanBlock(tapped, hunter, attackerPlayer, 1),
            "Hunter targets must be opposing, same-biome, and untapped.");

        var flyingAttacker = new CardInstance(
            new DinoCardData("Flying Hunter", TestCardIDs.FromInt(1), 2, 5, 3, 2, 4, 7, "species-12", (int)TribeType.Tyrannosaurs,
                new List<string> { Traits.Carnivore, Traits.Flying }, new List<KeywordType> { Keywords.Hunter }), 50708);
        var aquaticAttacker = new CardInstance(
            new DinoCardData("Aquatic Hunter", TestCardIDs.FromInt(1), 2, 5, 3, 2, 4, 7, "species-12", (int)TribeType.Tyrannosaurs,
                new List<string> { Traits.Carnivore, Traits.Aquatic }, new List<KeywordType> { Keywords.Hunter }), 50709);
        var apexAttacker = HunterDinosaur(50710, size: 3, keywords: new List<KeywordType> { Keywords.Apex });
        PutUntapped(board, attackerPlayer, flyingAttacker, BiomeType.Tundra);
        PutUntapped(board, attackerPlayer, aquaticAttacker, BiomeType.Wetlands);
        PutUntapped(board, attackerPlayer, apexAttacker, BiomeType.Tundra);

        Check(!resolver.CanBlock(legal, flyingAttacker, attackerPlayer, 1) &&
            !resolver.CanBlock(legal, aquaticAttacker, attackerPlayer, 1) &&
            !resolver.CanBlock(apex, apexAttacker, attackerPlayer, 1),
            "Hunter selection should reject illegal Flying, Aquatic, and Apex matchups.");

        var intimidated = HunterTarget(50711);
        PutUntapped(board, defenderPlayer, intimidated, BiomeType.Tundra);
        Check(intimidated.ExtendCannotBlockUntilTurn(1) &&
            !resolver.CanBlock(intimidated, hunter, attackerPlayer, 1),
            "Hunter should reject a target restricted by Intimidate.");

        var nonHunter = HunterTarget(50712);
        PutUntapped(board, attackerPlayer, nonHunter, BiomeType.Tundra);
        var nonHunterCombat = new CombatState();
        Check(!resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { nonHunter }, attackerPlayer,
                nonHunterCombat, 1, hunterTargets: new Dictionary<CardInstance, CardInstance> { [nonHunter] = legal }),
            "A non-Hunter attacker should not submit a Hunter target.");
    }

    private static void HunterForcedBlockingSmoke()
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var hunter = HunterDinosaur(50720);
        var selected = HunterTarget(50721);
        var alternate = HunterTarget(50722);
        PutUntapped(board, attackerPlayer, hunter, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, selected, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, alternate, BiomeType.Tundra);

        var failedCombat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { hunter }, attackerPlayer, failedCombat, 1,
                hunterTargets: new Dictionary<CardInstance, CardInstance> { [hunter] = selected }) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, hunter, alternate, failedCombat, 1) &&
            !resolver.FinishBlockerDeclaration(failedCombat, attackerPlayer, 1) &&
            failedCombat.Blockers[hunter].Contains(alternate),
            "A different blocker should fail completion when the legal Hunter target was omitted.");

        var successHunter = HunterDinosaur(50723);
        var successTarget = HunterTarget(50724);
        PutUntapped(board, attackerPlayer, successHunter, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, successTarget, BiomeType.Tundra);
        var successCombat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { successHunter }, attackerPlayer, successCombat, 1,
                hunterTargets: new Dictionary<CardInstance, CardInstance> { [successHunter] = successTarget }) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, successHunter, successTarget, successCombat, 1) &&
            resolver.FinishBlockerDeclaration(successCombat, attackerPlayer, 1) &&
            successCombat.Blockers[successHunter].Contains(successTarget),
            "Hunter should succeed when its selected target is declared.");

        var unavailableHunter = HunterDinosaur(50725);
        var unavailableTarget = HunterTarget(50726);
        var otherBlocker = HunterTarget(50727);
        PutUntapped(board, attackerPlayer, unavailableHunter, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, unavailableTarget, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, otherBlocker, BiomeType.Tundra);
        var unavailableCombat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { unavailableHunter }, attackerPlayer, unavailableCombat, 1,
                hunterTargets: new Dictionary<CardInstance, CardInstance> { [unavailableHunter] = unavailableTarget }) &&
            board.SendCardToTarpits(unavailableTarget) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, unavailableHunter, otherBlocker, unavailableCombat, 1) &&
            resolver.FinishBlockerDeclaration(unavailableCombat, attackerPlayer, 1),
            "Hunter should not force a target that left play.");
    }

    private static void HunterFearsomeSmoke()
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var hunter = HunterDinosaur(50730, keywords: new List<KeywordType> { Keywords.Fearsome });
        var target = HunterTarget(50731);
        var second = HunterTarget(50732);
        PutUntapped(board, attackerPlayer, hunter, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, target, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, second, BiomeType.Tundra);

        var tooFew = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { hunter }, attackerPlayer, tooFew, 1,
                hunterTargets: new Dictionary<CardInstance, CardInstance> { [hunter] = target }) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, hunter, target, tooFew, 1) &&
            !resolver.FinishBlockerDeclaration(tooFew, attackerPlayer, 1),
            "Fearsome Hunter should still require two blockers.");

        target.UntapCard();
        second.UntapCard();
        hunter.UntapCard();
        var enough = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { hunter }, attackerPlayer, enough, 2,
                hunterTargets: new Dictionary<CardInstance, CardInstance> { [hunter] = target }) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, hunter, second, enough, 2) &&
            !resolver.FinishBlockerDeclaration(enough, attackerPlayer, 2),
            "Fearsome Hunter should fail when two blockers are present but the Hunter target is omitted.");

        target.UntapCard();
        second.UntapCard();
        hunter.UntapCard();
        var included = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { hunter }, attackerPlayer, included, 3,
                hunterTargets: new Dictionary<CardInstance, CardInstance> { [hunter] = target }) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, hunter, target, included, 3) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, hunter, second, included, 3) &&
            resolver.FinishBlockerDeclaration(included, attackerPlayer, 3),
            "Fearsome Hunter should succeed with two legal blockers including its target.");
    }

    private static void HunterCombatSafetySmoke()
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var hunter = HunterDinosaur(50740, keywords: new List<KeywordType> { Keywords.DoubleStrike, Keywords.Puncture });
        hunter.ModifyCurrentAttack(2);
        var target = HunterTarget(50741, keywords: new List<KeywordType> { Keywords.DoubleStrike });
        target.ModifyCurrentAttack(2);
        PutUntapped(board, attackerPlayer, hunter, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, target, BiomeType.Tundra);
        var combat = new CombatState();
        Check(resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { hunter }, attackerPlayer, combat, 1,
                hunterTargets: new Dictionary<CardInstance, CardInstance> { [hunter] = target }) &&
            resolver.DeclareBlocker(defenderPlayer, defenderPlayer, attackerPlayer, hunter, target, combat, 1) &&
            resolver.FinishBlockerDeclaration(combat, attackerPlayer, 1) &&
            resolver.ResolveFirstCombatHit(defenderPlayer, combat).Count > 0 &&
            resolver.ResolveSecondCombatHit(defenderPlayer, combat).Count > 0 &&
            combat.Blockers[hunter].Contains(target),
            "A forced Hunter block should preserve normal Double Strike combat resolution and damage assignment.");

        var invalidHunter = HunterDinosaur(50742);
        var invalidTarget = HunterTarget(50743);
        PutUntapped(board, attackerPlayer, invalidHunter, BiomeType.Tundra);
        PutUntapped(board, defenderPlayer, invalidTarget, BiomeType.Wetlands);
        var invalidCombat = new CombatState();
        Check(!resolver.DeclareAttackers(attackerPlayer, new List<CardInstance> { invalidHunter }, attackerPlayer, invalidCombat, 4,
                hunterTargets: new Dictionary<CardInstance, CardInstance> { [invalidHunter] = invalidTarget }) &&
            !invalidCombat.Attackers.Contains(invalidHunter) && !invalidHunter.IsTapped(),
            "Invalid Hunter input should not partially tap or add the attacker.");
    }
}
