internal static partial class SmokeTests
{
    private static void UnblockedCombatSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out _);
        Check(!attacker.IsTapped() && game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "An untapped controlled attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(attacker.IsTapped() && FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Unblocked combat should resolve.");
        Check(defenderPlayer.GetHealth() == 37 && game.AdvancePhase(), "Unblocked attack should damage the player and advance.");
    }
    private static void BlockedCombatSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The defender should declare a legal blocker.");
        Check(blocker.IsTapped() && FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Blocked combat should resolve.");
        Check(attacker.GetCurrentHealth() == 4 && blocker.GetCurrentHealth() == 4, "Combat damage should apply ATK minus DEF.");
        Check(defenderPlayer.GetHealth() == 40, "A blocked attacker should not damage the player without Stampede.");
    }
    private static void CombatRejectionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(!game.DeclareAttackers(defenderPlayer, new List<CardInstance> { attacker }), "The defender should not declare attackers.");
        Check(!game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker, attacker }), "Duplicate attackers should be rejected.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "A legal attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!game.DeclareAttackers(attackerPlayer, new List<CardInstance>()), "A second attacker declaration should fail.");
        Check(!game.AdvancePhase() && !game.DeclareBlocker(attackerPlayer, attacker, blocker), "Combat should reject premature advance and attacker blockers.");
        Check(game.FinishBlockerDeclaration() && !game.AdvancePhase(), "Combat should wait for damage resolution.");
        Check(game.IsResponseWindowOpen() && !game.HasPendingEffects() && game.GetPriorityPlayer() == attackerPlayer, "The attacker should receive priority after blockers are finalized.");
        Check(!game.ResolveCombat() && defenderPlayer.GetHealth() == 40, "An empty response window should still prevent combat damage.");
        Check(game.PassPriority(attackerPlayer) && game.GetPriorityPlayer() == defenderPlayer, "The defender should receive priority after the attacker passes.");
        Check(!game.ResolveCombat() && defenderPlayer.GetHealth() == 40, "Combat damage should still wait after one pass.");
        Check(game.PassPriority(defenderPlayer) && !game.IsResponseWindowOpen(), "The second pass should close the response window.");
        Check(!game.FinishBlockerDeclaration() && game.ResolveCombat() && !game.ResolveCombat(), "Combat should resolve exactly once.");
    }
    private static void CombatDamageSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.ModifyCurrentAttack(10) && blocker.ModifyCurrentAttack(10), "Test combatants should receive lethal attack bonuses.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "Lethal combatants should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Lethal combat should resolve.");
        Check(attacker.GetCurrentZoneName() == "tarpits" && blocker.GetCurrentZoneName() == "tarpits", "Lethal combat should send both dinosaurs to tarpits.");
        Check(attackerPlayer.Tarpits.Size() == 1 && defenderPlayer.Tarpits.Size() == 1, "Combat cleanup should collect dead cards.");
    }
    private static void CombatAttackLegalitySmoke()
    {
        var coldGame = CreateCombatGame(out var coldPlayer, out _, out var coldAttacker, out _);
        Check(coldAttacker.AddTrait(Traits.Ectotherm) && !coldGame.DeclareAttackers(coldPlayer, new List<CardInstance> { coldAttacker }), "Ectotherm should not attack from a cold biome.");
        var hasteGame = NewStartedGame(out var hastePlayer, out _); AdvanceToMain(hasteGame); var haste = hastePlayer.Hand.Peek();
        Check(haste.AddKeyword("haste", 1) && hastePlayer.AddBiomass(10) && hasteGame.PlayCard(hastePlayer, haste, BiomeType.Tundra), "Haste should enter play.");
        GameTestSetup.CloseEmptyResponseWindow(hasteGame);
        Check(!haste.IsTapped() && AdvanceToCombatAndDeclare(hasteGame, hastePlayer, haste), "Haste should attack on entry turn.");
    }
    private static void CombatEctothermHotSmoke()
    {
        var hotBoard = new BoardState();
        var hotPlayer = new PlayerState(new Deck());
        var hotEctotherm = Instance(700, traits: new List<string> { Traits.Ectotherm });
        Check(hotBoard.AddCardToBoard(hotPlayer, hotEctotherm, BiomeType.Scorched_Earth, 1), "An Ectotherm should enter Scorched Earth for temperature testing.");
        Check(hotEctotherm.GetCurrentAttack() == 3, "An Ectotherm should retain its raw printed ATK.");
        Check(hotBoard.GetEffectiveAttack(hotEctotherm) == 5, "An Ectotherm should gain +2 effective ATK in a hot biome.");
        Check(hotBoard.GetBiomeTemperature(BiomeType.Scorched_Earth) == BiomeTemperature.Hot, "Scorched Earth should currently be hot.");
    }
    private static void CombatEctothermMigrationTemperatureSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var ectotherm = Instance(704, traits: new List<string> { Traits.Ectotherm });
        Check(board.AddCardToBoard(player, ectotherm, BiomeType.Scorched_Earth, 1) && board.GetEffectiveAttack(ectotherm) == 5, "An Ectotherm should have effective ATK 5 in Scorched Earth.");
        Check(ectotherm.Migrate(BiomeType.Plains) && board.GetEffectiveAttack(ectotherm) == 3, "An Ectotherm should lose its hot-biome bonus after migrating to Plains.");
    }
    private static void CombatTemperatureEdgeCasesSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var ectotherm = Instance(706, traits: new List<string> { Traits.Ectotherm });
        Check(board.AddCardToBoard(player, ectotherm, BiomeType.Scorched_Earth, 1) && board.GetEffectiveAttack(ectotherm) == 5 && board.GetEffectiveAttack(ectotherm) == 5, "Repeated effective-attack checks should not stack the hot-biome bonus.");
        Check(ectotherm.ModifyCurrentAttack(3) && ectotherm.GetCurrentAttack() == 6 && board.GetEffectiveAttack(ectotherm) == 8, "Explicit ATK modifiers should compose with the +2 hot-biome bonus.");
        Check(!ectotherm.Migrate(BiomeType.Tundra) && ectotherm.GetCurrentBiome() == BiomeType.Scorched_Earth && board.GetEffectiveAttack(ectotherm) == 8, "A failed migration should preserve the hot biome and effective ATK.");

        var ordinary = Instance(707);
        Check(board.AddCardToBoard(player, ordinary, BiomeType.Scorched_Earth, 1) && board.GetEffectiveAttack(ordinary) == 3, "A non-Ectotherm should receive no hot-biome ATK bonus.");

        var neutralBoard = new BoardState();
        var neutralPlayer = new PlayerState(new Deck());
        var neutralEctotherm = Instance(708, traits: new List<string> { Traits.Ectotherm });
        Check(neutralBoard.AddCardToBoard(neutralPlayer, neutralEctotherm, BiomeType.Plains, 1) && neutralBoard.GetEffectiveAttack(neutralEctotherm) == 3 && neutralEctotherm.Migrate(BiomeType.Scorched_Earth) && neutralBoard.GetEffectiveAttack(neutralEctotherm) == 5, "An Ectotherm should gain its bonus when migrating from neutral to hot.");
    }
    private static void CombatHotBiomeEffectiveDamageSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var hotEctotherm = Instance(705, traits: new List<string> { Traits.Ectotherm });
        Check(board.AddCardToBoard(attackerPlayer, hotEctotherm, BiomeType.Scorched_Earth, 1), "The hot-biome attacker should enter play.");
        var resolver = new CombatResolver(board);
        resolver.ResolveUnblockedAttack(defenderPlayer, hotEctotherm);
        Check(defenderPlayer.GetHealth() == 35, "Hot-biome combat damage should use effective ATK 5 instead of raw ATK 3.");
    }
    private static void CombatHotBiomeDoubleStrikeSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var defender = new PlayerState(new Deck());
        var attacker = Instance(709, traits: new List<string> { Traits.Ectotherm }, keywords: new List<KeywordType> { Keywords.DoubleStrike });
        var combatState = new CombatState();
        Check(board.AddCardToBoard(player, attacker, BiomeType.Scorched_Earth, 1), "The hot-biome Double Strike attacker should enter play.");
        combatState.BeginCombat();
        combatState.Attackers.Add(attacker);
        combatState.Blockers[attacker] = new List<CardInstance>();
        combatState.BeginDamageStep();
        var resolver = new CombatResolver(board);
        Check(resolver.ResolveFirstCombatHit(defender, combatState).Count == 0 && defender.GetHealth() == 35, "The first unblocked Double Strike hit should use effective ATK 5.");
        Check(resolver.ResolveSecondCombatHit(defender, combatState).Count == 0 && defender.GetHealth() == 30, "The second unblocked Double Strike hit should use effective ATK 5.");
    }
    private static void CombatHotBiomeStampedeSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = Instance(710, traits: new List<string> { Traits.Ectotherm });
        var blocker = Instance(711);
        var combatState = new CombatState();
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Scorched_Earth, 1) && board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Scorched_Earth, 1) && attacker.AddKeyword(Keywords.Stampede.Name, 1) && attacker.ModifyCurrentAttack(5), "The hot-biome Stampede combatants should enter play.");
        combatState.BeginCombat();
        combatState.Attackers.Add(attacker);
        combatState.Blockers[attacker] = new List<CardInstance> { blocker };
        combatState.BeginDamageStep();
        var resolver = new CombatResolver(board);
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, new List<CardInstance> { blocker }, new List<(CardInstance source, CardInstance target, int damage)>(), combatState);
        Check(defenderPlayer.GetHealth() == 37, "Hot-biome Stampede should use effective ATK 10 and deal 3 excess damage.");
    }
    private static void CombatHotBiomePunctureSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = Instance(712, traits: new List<string> { Traits.Ectotherm }, keywords: new List<KeywordType> { Keywords.Puncture });
        var blocker = Instance(713);
        var combatState = new CombatState();
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Scorched_Earth, 1) && board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Scorched_Earth, 1), "The hot-biome Puncture combatants should enter play.");
        combatState.BeginCombat();
        combatState.Attackers.Add(attacker);
        combatState.Blockers[attacker] = new List<CardInstance> { blocker };
        combatState.BeginDamageStep();
        var pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        var resolver = new CombatResolver(board);
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, new List<CardInstance> { blocker }, pendingDamage, combatState);
        Check(pendingDamage.Any(eventData => eventData.source == attacker && eventData.target == blocker && eventData.damage == 5), "Hot-biome Puncture should assign effective ATK 5 before applying damage.");
    }
    private static void CombatEctothermNeutralBiomesSmoke()
    {
        var wetlandsBoard = new BoardState();
        var wetlandsPlayer = new PlayerState(new Deck());
        var wetlandsEctotherm = Instance(701, traits: new List<string> { Traits.Ectotherm });
        Check(wetlandsBoard.AddCardToBoard(wetlandsPlayer, wetlandsEctotherm, BiomeType.Wetlands, 1) && wetlandsBoard.GetEffectiveAttack(wetlandsEctotherm) == 3, "An Ectotherm in Wetlands should receive no hot-biome ATK bonus.");

        var plainsBoard = new BoardState();
        var plainsPlayer = new PlayerState(new Deck());
        var plainsEctotherm = Instance(702, traits: new List<string> { Traits.Ectotherm });
        Check(plainsBoard.AddCardToBoard(plainsPlayer, plainsEctotherm, BiomeType.Plains, 1) && plainsBoard.GetEffectiveAttack(plainsEctotherm) == 3, "An Ectotherm in Jungle/Plains should receive no hot-biome ATK bonus.");
    }
    private static void CombatEndothermSmoke()
    {
        var endothermGame = CreateCombatGame(out var endothermPlayer, out _, out var endotherm, out _);
        Check(endotherm.AddTrait(Traits.Ectotherm) && endotherm.AddTrait(Traits.Endotherm) && endothermGame.DeclareAttackers(endothermPlayer, new List<CardInstance> { endotherm }), "Endotherm should override the Ectotherm cold attack restriction in Tundra.");
    }
    private static void CombatPunctureSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword("puncture", 1) && game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "Puncture attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker) && FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Puncture combat should resolve.");
        Check(blocker.GetCurrentHealth() == 2, "Puncture should ignore DEF.");
    }
    private static void CombatStampedeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword("stampede", 1) && attacker.ModifyCurrentAttack(7), "Stampede attacker should be strengthened.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "Stampede combatants should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Stampede combat should resolve.");
        Check(defenderPlayer.GetHealth() == 37, "Stampede should deal only excess attack to the player.");
    }
    private static void CombatFearsomeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker);
        Check(attacker.AddKeyword("fearsome", 1), "Fearsome attacker should gain Fearsome.");
        EndEmptyCombatTurn(game); AdvanceToMain(game); var secondBlocker = defenderPlayer.Hand.Peek();
        Check(defenderPlayer.AddBiomass(10) && game.PlayCard(defenderPlayer, secondBlocker, BiomeType.Tundra), "Second blocker should enter play.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!secondBlocker.IsTapped(), "The second blocker should be untapped before the focused combat.");
        AdvanceToCombat(game); EndEmptyCombatTurn(game); AdvanceToMain(game); AdvanceToCombat(game);
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "Fearsome attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, firstBlocker) && game.DeclareBlocker(defenderPlayer, attacker, secondBlocker), "Fearsome should allow two blockers.");
    }
    private static void CombatCrushOneSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker);
        Check(attacker.AddKeyword("crush", 1) && attacker.AddKeyword("fearsome", 1), "The attacker should have Crush 1 and Fearsome.");

        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        var zeroDefenseBlocker = defenderPlayer.Hand.Peek();
        Check(zeroDefenseBlocker.ModifyCurrentDefense(-2, false), "The second blocker should start at zero DEF.");
        Check(defenderPlayer.AddBiomass(10) && game.PlayCard(defenderPlayer, zeroDefenseBlocker, BiomeType.Tundra), "The zero-DEF blocker should enter play.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!zeroDefenseBlocker.IsTapped(), "The zero-DEF blocker should be untapped before the focused combat.");
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        AdvanceToCombat(game);

        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Crush attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, firstBlocker), "The 2-DEF blocker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, zeroDefenseBlocker), "The 0-DEF blocker should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Crush combat should resolve.");

        Check(firstBlocker.GetCurrentDefense() == 1, "Crush 1 should reduce 2 DEF to 1 DEF.");
        Check(zeroDefenseBlocker.GetCurrentDefense() == 0, "Crush 1 should not reduce DEF below zero.");
        Check(firstBlocker.GetCurrentHealth() == 3, "Combat damage should use the reduced DEF.");

        Check(game.AdvancePhase() && game.AdvancePhase(), "The combat turn should reach Cleanup.");
        GameTestSetup.DiscardDownToNine(game);
        Check(game.AdvancePhase(), "The combat turn should end.");
        Check(game.AdvancePhase(), "The next Untap phase should resolve.");
        Check(firstBlocker.GetCurrentDefense() == 1, "Reduced DEF should persist after the turn and ResolveUntap.");
    }
    private static void CombatCrushFiveSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword("crush", 5), "The attacker should have Crush 5.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Crush 5 attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The blocker should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Crush 5 combat should resolve.");
        Check(blocker.GetCurrentDefense() == 0, "Crush 5 should reduce a 2-DEF blocker to zero.");
        Check(blocker.GetCurrentHealth() == 2, "Combat damage should use the zero DEF produced by Crush 5.");
    }
    private static void CombatFlyingRestrictionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddTrait(Traits.Flying), "The attacker should gain Flying.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Flying attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "A normal dinosaur should not block Flying.");
    }
    private static void CombatReachSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddTrait(Traits.Flying) && blocker.AddKeyword(Keywords.Reach.Name, 1), "The attacker should have Flying and the blocker should have Reach.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Flying attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "Reach should allow the blocker to block Flying.");
    }
    private static void CombatFlyingBlockerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddTrait(Traits.Flying) && blocker.AddTrait(Traits.Flying), "Both dinosaurs should have Flying.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "A Flying dinosaur should block another Flying dinosaur.");
    }
    private static void CombatReachBiomeBoundarySmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddTrait(Traits.Flying) && blocker.AddKeyword(Keywords.Reach.Name, 1), "The attacker should have Flying and the blocker should have Reach.");
        Check(blocker.Migrate(BiomeType.Wetlands), "The Reach blocker should move to another biome.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Flying attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "Reach should not permit blocking across biomes.");
    }
    private static void CombatAquaticBlockingSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddTrait(Traits.Aquatic), "The attacker should gain Aquatic.");
        Check(attacker.Migrate(BiomeType.Wetlands) && blocker.Migrate(BiomeType.Wetlands), "Both dinosaurs should enter Wetlands.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Aquatic attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "A grounded non-Aquatic dinosaur should not block an Aquatic dinosaur in Wetlands.");
    }
    private static void CombatAquaticOutsideWetlandsSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddTrait(Traits.Aquatic), "The blocker should gain Aquatic.");
        Check(game.Board.IsBeached(blocker), "The Aquatic blocker should be Beached in Tundra.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The grounded attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "Aquatic restrictions should not apply outside Wetlands.");
    }
    private static void CombatAmphibiousOverrideSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddTrait(Traits.Aquatic) && blocker.AddKeyword(Keywords.Amphibious.Name, 1), "The attacker should be Aquatic and the blocker should have Amphibious.");
        Check(attacker.Migrate(BiomeType.Wetlands) && blocker.Migrate(BiomeType.Wetlands), "Both dinosaurs should enter Wetlands.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Aquatic attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "Amphibious should override the Aquatic restriction.");
    }
    private static void CombatSpikedDeclarationDamageSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddKeyword(Keywords.Spiked.Name, 1), "The blocker should gain Spiked.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Spiked blocker should be declared.");
        Check(attacker.GetCurrentHealth() == 5 && !game.IsResponseWindowOpen(), "Spiked should wait until blockers are finalized.");
        Check(game.FinishBlockerDeclaration() && !game.ResolveCombat(), "Spiked should open a response window before combat damage.");
        BeachedTestFixtures.ResolveTopEffect(game);
        Check(attacker.GetCurrentHealth() == 3, "Spiked should deal 2 damage, ignoring the attacker's DEF.");
    }
    private static void CombatSpikedKillsBeforeCombatDamageSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.ModifyCurrentHealth(-3, false), "The attacker should be reduced to 2 HP for the lethal Spiked case.");
        Check(blocker.AddKeyword(Keywords.Spiked.Name, 1), "The blocker should gain Spiked.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Spiked blocker should be declared.");
        Check(game.FinishBlockerDeclaration(), "Finishing blocker declaration should queue lethal Spiked damage.");
        BeachedTestFixtures.ResolveTopEffect(game);
        Check(attacker.GetCurrentZoneName() == "tarpits", "Lethal Spiked damage should remove the attacker before combat damage.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.ResolveCombat(), "Combat should resolve after the attacker dies to Spiked.");
        Check(blocker.GetCurrentHealth() == 5, "An attacker killed by Spiked should deal no normal combat damage.");
    }
    private static void CombatBleedTriggerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Bleed.Name, 1), "The attacker should gain Bleed.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "Bleed combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Bleed combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && blocker.HasCounter("bleed"), "Bleed should apply when combat damage reduces a blocker's HP.");
    }
    private static void CombatBleedDefenseAbsorptionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Bleed.Name, 1) && attacker.ModifyCurrentAttack(-1), "The Bleed attacker should deal exactly enough damage for the blocker's DEF to absorb it.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The DEF absorption combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The DEF absorption combat should resolve.");
        Check(blocker.GetCurrentHealth() == 5 && !blocker.HasCounter("bleed"), "Bleed should not trigger when DEF prevents HP damage.");
    }
    private static void CombatBleedDoesNotStackSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Bleed.Name, 1), "The attacker should gain Bleed.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The first Bleed combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The first Bleed combat should resolve.");
        Check(blocker.AddCounter("bleed", 1), "A second Bleed application should be attempted.");
        Check(blocker.RemoveCounter("bleed", 1) && !blocker.HasCounter("bleed"), "Repeated Bleed triggers should leave only one Bleed counter.");
    }
    private static void CombatBleedLethalTargetCleanupSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Bleed.Name, 1) && attacker.ModifyCurrentAttack(7), "The Bleed attacker should be lethal.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The lethal Bleed combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The lethal Bleed combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits" && !blocker.HasCounter("bleed"), "A blocker that leaves play should not retain a Bleed counter.");
    }
    private static void CombatBleedBlockerDirectionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddKeyword(Keywords.Bleed.Name, 1), "The blocker should gain Bleed.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Bleed blocker combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Bleed blocker combat should resolve.");
        Check(!attacker.HasCounter("bleed"), "A Bleed blocker should not make the attacking dinosaur Bleeding.");
    }
    private static void CombatVenomousTriggerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Venomous.Name, 1), "The attacker should gain Venomous 1.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Venomous combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Venomous combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && blocker.HasCounter("poison"), "Venomous should poison a target whose HP was reduced by combat damage.");
    }
    private static void CombatVenomousDefenseAbsorptionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Venomous.Name, 1) && attacker.ModifyCurrentAttack(-1), "The Venomous attacker should deal damage fully absorbed by DEF.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The DEF absorption combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The DEF absorption combat should resolve.");
        Check(blocker.GetCurrentHealth() == 5 && !blocker.HasCounter("poison"), "Venomous should not trigger when DEF prevents HP damage.");
    }
    private static void CombatVenomousLevelSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Venomous.Name, 2), "The attacker should gain Venomous 2.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Venomous 2 combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Venomous 2 combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "inplay" && blocker.HasCounter("poison"), "Venomous 2 should place two Poison counters without killing a five-HP blocker.");
        Check(blocker.RemoveCounter("poison", 1) && blocker.HasCounter("poison") && blocker.RemoveCounter("poison", 1) && !blocker.HasCounter("poison"), "Venomous 2 should leave exactly two removable Poison counters.");
    }
    private static void CombatPoisonousTraitGateSmoke()
    {
        var carnivoreGame = CreateCombatGame(out var carnivorePlayer, out var carnivoreDefender, out var carnivore, out var carnivoreBlocker);
        Check(carnivore.AddTrait(Traits.Carnivore) && carnivoreBlocker.AddKeyword(Keywords.Poisonous.Name, 1), "A Carnivore should fight a Poisonous blocker.");
        Check(DeclareAttackersAndPassPriority(carnivoreGame, carnivorePlayer, new List<CardInstance> { carnivore }) && carnivoreGame.DeclareBlocker(carnivoreDefender, carnivore, carnivoreBlocker), "The Carnivore Poisonous combat should be declared.");
        Check(FinishBlockersAndPassPriority(carnivoreGame) && carnivoreGame.ResolveCombat(), "The Carnivore Poisonous combat should resolve.");
        Check(carnivore.HasCounter("poison"), "Poisonous should poison a Carnivore that deals combat damage.");

        var omnivoreGame = CreateCombatGame(out var omnivorePlayer, out var omnivoreDefender, out var omnivore, out var omnivoreBlocker);
        Check(omnivore.AddTrait(Traits.Omnivore) && omnivoreBlocker.AddKeyword(Keywords.Poisonous.Name, 1), "An Omnivore should fight a Poisonous blocker.");
        Check(DeclareAttackersAndPassPriority(omnivoreGame, omnivorePlayer, new List<CardInstance> { omnivore }) && omnivoreGame.DeclareBlocker(omnivoreDefender, omnivore, omnivoreBlocker), "The Omnivore Poisonous combat should be declared.");
        Check(FinishBlockersAndPassPriority(omnivoreGame) && omnivoreGame.ResolveCombat(), "The Omnivore Poisonous combat should resolve.");
        Check(omnivore.HasCounter("poison"), "Poisonous should poison an Omnivore that deals combat damage.");
    }
    private static void CombatPoisonousNonCarnivoreSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddTrait(Traits.Herbivore) && blocker.AddKeyword(Keywords.Poisonous.Name, 1), "A Herbivore should fight a Poisonous blocker.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Herbivore Poisonous combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Herbivore Poisonous combat should resolve.");
        Check(!attacker.HasCounter("poison"), "Poisonous should not poison a non-Carnivore, non-Omnivore source.");
    }
    private static void CombatPoisonousLevelSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddTrait(Traits.Carnivore) && blocker.AddKeyword(Keywords.Poisonous.Name, 2), "A Carnivore should fight a Poisonous 2 blocker.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Poisonous 2 combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Poisonous 2 combat should resolve.");
        Check(attacker.HasCounter("poison") && attacker.RemoveCounter("poison", 1) && attacker.HasCounter("poison") && attacker.RemoveCounter("poison", 1) && !attacker.HasCounter("poison"), "Poisonous 2 should place two Poison counters on the damage source.");
    }
    private static void CombatPoisonImmuneSmoke()
    {
        var venomousGame = CreateCombatGame(out var venomousPlayer, out var venomousDefender, out var venomous, out var immuneBlocker);
        Check(venomous.AddKeyword(Keywords.Venomous.Name, 1) && immuneBlocker.AddKeyword(Keywords.Immune.Name, 1), "The Venomous target should be Immune.");
        Check(DeclareAttackersAndPassPriority(venomousGame, venomousPlayer, new List<CardInstance> { venomous }) && venomousGame.DeclareBlocker(venomousDefender, venomous, immuneBlocker), "The Immune Venomous combat should be declared.");
        Check(FinishBlockersAndPassPriority(venomousGame) && venomousGame.ResolveCombat(), "The Immune Venomous combat should resolve.");
        Check(!immuneBlocker.HasCounter("poison"), "Immune should prevent Venomous Poison.");

        var poisonousGame = CreateCombatGame(out var poisonousPlayer, out var poisonousDefender, out var immuneAttacker, out var poisonousBlocker);
        Check(immuneAttacker.AddTrait(Traits.Carnivore) && immuneAttacker.AddKeyword(Keywords.Immune.Name, 1) && poisonousBlocker.AddKeyword(Keywords.Poisonous.Name, 1), "The Carnivore source should be Immune against a Poisonous blocker.");
        Check(DeclareAttackersAndPassPriority(poisonousGame, poisonousPlayer, new List<CardInstance> { immuneAttacker }) && poisonousGame.DeclareBlocker(poisonousDefender, immuneAttacker, poisonousBlocker), "The Immune Poisonous combat should be declared.");
        Check(FinishBlockersAndPassPriority(poisonousGame) && poisonousGame.ResolveCombat(), "The Immune Poisonous combat should resolve.");
        Check(!immuneAttacker.HasCounter("poison"), "Immune should prevent Poisonous Poison.");
    }
    private static void CombatPoisonThresholdSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Venomous.Name, 1) && blocker.AddCounter("poison", 1) && blocker.AddCounter("poison", 1), "The blocker should begin with two Poison counters.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Poison threshold combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Poison threshold combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits", "The third Poison counter should send the dinosaur to the tarpits immediately.");
    }
    private static void CombatThickHideBleedSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Bleed.Name, 1) && blocker.AddKeyword(Keywords.ThickHide.Name, 1), "The attacker should have Bleed and the blocker should have Thick Hide.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Thick Hide Bleed combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Thick Hide Bleed combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && !blocker.HasCounter("bleed"), "Thick Hide should prevent Bleed caused by combat damage reducing the blocker.");
    }
    private static void CombatThickHideVenomousTargetSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Venomous.Name, 1) && blocker.AddKeyword(Keywords.ThickHide.Name, 1), "The attacker should have Venomous and the blocker should have Thick Hide.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Thick Hide Venomous combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Thick Hide Venomous combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && !blocker.HasCounter("poison"), "Thick Hide should prevent Venomous Poison caused by combat damage reducing the blocker.");
    }
    private static void CombatThickHideVenomousAttackerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.ThickHide.Name, 1) && attacker.AddKeyword(Keywords.Venomous.Name, 1), "The attacker should have Thick Hide and Venomous.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Thick Hide attacker combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Thick Hide attacker combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && blocker.HasCounter("poison"), "Thick Hide should not suppress Venomous when the attacker reduces another dinosaur's HP.");
    }
    private static void CombatGorgeAttackerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Gorge.Name, 1) && attacker.ModifyCurrentAttack(7) && attacker.ModifyCurrentHealth(-2, false), "The attacker should have Gorge, 10 ATK and 3 HP.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The attacking Gorge combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The attacking Gorge combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits" && attacker.GetCurrentHealth() == 4, "An attacking Gorge dinosaur should heal 2 HP when its combat damage kills a blocker.");
    }
    private static void CombatGorgeBlockerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddKeyword(Keywords.Gorge.Name, 1) && blocker.ModifyCurrentAttack(7) && blocker.ModifyCurrentHealth(-2, false), "The blocker should have Gorge, 10 ATK and 3 HP.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The blocking Gorge combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The blocking Gorge combat should resolve.");
        Check(attacker.GetCurrentZoneName() == "tarpits" && blocker.GetCurrentHealth() == 4, "A blocking Gorge dinosaur should heal 2 HP when its combat damage kills the attacker.");
    }
    private static void CombatGorgeMaximumHealthSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Gorge.Name, 1) && attacker.ModifyCurrentAttack(7), "The attacker should have Gorge and 10 ATK.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The maximum-health Gorge combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The maximum-health Gorge combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits" && attacker.GetCurrentHealth() == 5, "Gorge should not heal above maximum HP.");
    }
    private static void CombatGorgeNonlethalSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Gorge.Name, 1) && attacker.ModifyCurrentHealth(-2, false), "The attacker should have Gorge and 3 HP.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The nonlethal Gorge combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The nonlethal Gorge combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && attacker.GetCurrentHealth() == 2, "Gorge should not heal when combat damage only reduces an enemy's HP.");
    }
    private static void CombatGorgeUnblockedSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out _);
        Check(attacker.AddKeyword(Keywords.Gorge.Name, 1) && attacker.ModifyCurrentHealth(-2, false), "The unblocked attacker should have Gorge and 3 HP.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The unblocked Gorge combat should resolve.");
        Check(defenderPlayer.GetHealth() == 37 && attacker.GetCurrentHealth() == 3, "Gorge should not trigger from combat damage dealt to a player.");
    }
    private static void CombatGorgeMultipleKillsSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker);
        Check(attacker.AddKeyword(Keywords.Gorge.Name, 1) && attacker.AddKeyword(Keywords.Fearsome.Name, 1) && attacker.ModifyCurrentAttack(14) && attacker.ModifyCurrentHealth(-3, false), "The Fearsome Gorge attacker should have 17 ATK and 2 HP.");
        Check(firstBlocker.ModifyCurrentAttack(-3), "The first blocker should deal no combat damage.");

        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        var secondBlocker = defenderPlayer.Hand.Peek();
        Check(defenderPlayer.AddBiomass(10) && game.PlayCard(defenderPlayer, secondBlocker, BiomeType.Tundra), "The second blocker should enter play.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!secondBlocker.IsTapped() && secondBlocker.ModifyCurrentAttack(-3), "The second blocker should be untapped and deal no combat damage.");
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        AdvanceToCombat(game);

        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, firstBlocker) && game.DeclareBlocker(defenderPlayer, attacker, secondBlocker), "The multiple-kill Gorge combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The multiple-kill Gorge combat should resolve.");
        Check(firstBlocker.GetCurrentZoneName() == "tarpits" && secondBlocker.GetCurrentZoneName() == "tarpits" && attacker.GetCurrentHealth() == 5, "Gorge should heal 2 HP for each enemy blocker it kills.");
    }
    private static void CombatGorgeThickHideSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Gorge.Name, 1) && attacker.AddKeyword(Keywords.ThickHide.Name, 1) && attacker.ModifyCurrentAttack(7) && attacker.ModifyCurrentHealth(-2, false), "The attacker should have Gorge, Thick Hide, 10 ATK and 3 HP.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Thick Hide Gorge combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Thick Hide Gorge combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits" && attacker.GetCurrentHealth() == 4, "Thick Hide should not suppress Gorge triggered by its dinosaur killing another dinosaur.");
    }
    private static void CombatGorgeMutualLethalSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.Gorge.Name, 1) && attacker.ModifyCurrentAttack(7) && blocker.ModifyCurrentAttack(7), "Both combatants should be lethal and the attacker should have Gorge.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The mutual-lethal Gorge combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The mutual-lethal Gorge combat should resolve.");
        Check(attacker.GetCurrentZoneName() == "tarpits" && blocker.GetCurrentZoneName() == "tarpits", "A Gorge trigger should not resurrect its source after simultaneous lethal combat damage.");
    }
    private static void CombatDoubleStrikeAttackerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out _);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1), "The attacker should gain Double Strike.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The unblocked Double Strike combat should resolve.");
        Check(defenderPlayer.GetHealth() == 34, "An unblocked Double Strike attacker should hit the defending player twice.");
    }
    private static void CombatDoubleStrikeNormalAttackerOnceSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out _);
        Check(!attacker.HasKeyword(Keywords.DoubleStrike.Name), "The control attacker should not have Double Strike.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The normal attacker combat should resolve.");
        Check(defenderPlayer.GetHealth() == 37, "A non-Double Strike attacker should hit the defending player once.");
    }
    private static void CombatDoubleStrikeAttackerDiesAfterFirstHitSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.ModifyCurrentHealth(-4, false), "The Double Strike attacker should begin at 1 HP.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The first-hit death combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The first-hit death combat should resolve.");
        Check(attacker.GetCurrentZoneName() == "tarpits" && blocker.GetCurrentHealth() == 4, "A Double Strike attacker that dies after hit one should not deal hit two.");
    }
    private static void CombatDoubleStrikeBlockerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddKeyword(Keywords.DoubleStrike.Name, 1) && blocker.AddKeyword(Keywords.Venomous.Name, 1) && blocker.ModifyCurrentAttack(2), "The blocker should have Double Strike, Venomous and 5 ATK.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Double Strike blocker combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Double Strike blocker combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && attacker.GetCurrentHealth() == 2, "A surviving Double Strike blocker should deal both hits.");
        Check(attacker.RemoveCounter("poison", 1) && attacker.HasCounter("poison") && attacker.RemoveCounter("poison", 1) && !attacker.HasCounter("poison"), "A surviving Double Strike blocker should trigger Venomous twice.");
    }
    private static void CombatDoubleStrikeRoundingSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.AddKeyword(Keywords.Venomous.Name, 1) && attacker.ModifyCurrentAttack(2), "The attacker should have Double Strike, Venomous and 5 ATK.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The rounding combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The rounding combat should resolve.");
        Check(blocker.GetCurrentHealth() == 2, "Three damage after DEF should be split as 2 on the first hit and 1 on the second hit.");
        Check(blocker.RemoveCounter("poison", 1) && blocker.HasCounter("poison") && blocker.RemoveCounter("poison", 1) && !blocker.HasCounter("poison"), "Rounding should still produce two separate damage-trigger opportunities.");
    }
    private static void CombatDoubleStrikeDamageTriggersSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.AddKeyword(Keywords.Venomous.Name, 1) && attacker.ModifyCurrentAttack(2), "The attacker should have Double Strike, Venomous and 5 ATK.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The per-hit trigger combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The per-hit trigger combat should resolve.");
        Check(blocker.RemoveCounter("poison", 1) && blocker.HasCounter("poison") && blocker.RemoveCounter("poison", 1) && !blocker.HasCounter("poison"), "Venomous should trigger separately for each Double Strike hit.");
    }
    private static void CombatDoubleStrikeLockedAssignmentsSmoke()
    {
        var combatState = CreateDirectCombatState(out var board, out var resolver, out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker, out var secondBlocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.AddKeyword(Keywords.Fearsome.Name, 1) && attacker.ModifyCurrentAttack(7), "The Fearsome Double Strike attacker should have 10 ATK.");

        var firstHit = resolver.ResolveFirstCombatHit(defenderPlayer, combatState);
        resolver.ApplyPendingCombatDamage(firstHit, combatState);
        board.CollectCardsSentToTarpits();
        Check(firstBlocker.GetCurrentHealth() == 2 && secondBlocker.GetCurrentHealth() == 4, "The first hit should use DEF and leave both blockers in their first-hit states.");

        var secondHit = resolver.ResolveSecondCombatHit(defenderPlayer, combatState);
        resolver.ApplyPendingCombatDamage(secondHit, combatState);
        board.CollectCardsSentToTarpits();
        Check(firstBlocker.GetCurrentZoneName() == "tarpits" && secondBlocker.GetCurrentHealth() == 4, "The second hit should finish the first blocker without reassigning damage to the second blocker.");
    }
    private static void CombatDoubleStrikeZeroSecondHitSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.AddKeyword(Keywords.Venomous.Name, 1), "The attacker should have Double Strike and Venomous.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The zero-second-hit combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The zero-second-hit combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && blocker.RemoveCounter("poison", 1) && !blocker.HasCounter("poison") && !blocker.RemoveCounter("poison", 1), "A total damage of 1 should deal only on hit one and should not trigger hit-two damage effects.");
    }
    private static void CombatDoubleStrikeDeadBlockerNotReassignedSmoke()
    {
        var combatState = CreateDirectCombatState(out var board, out var resolver, out _, out var defenderPlayer, out var attacker, out var firstBlocker, out var secondBlocker);
        firstBlocker = new CardInstance(Dino(health: 1, defense: 0), 1010);
        Check(board.AddCardToBoard(defenderPlayer, firstBlocker, BiomeType.Tundra, 1), "The replacement first blocker should enter play.");
        combatState.Blockers[attacker][0] = firstBlocker;
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.AddKeyword(Keywords.Fearsome.Name, 1) && attacker.ModifyCurrentAttack(1), "The attacker should have Double Strike, Fearsome and 4 ATK.");

        var firstHit = resolver.ResolveFirstCombatHit(defenderPlayer, combatState);
        resolver.ApplyPendingCombatDamage(firstHit, combatState);
        board.CollectCardsSentToTarpits();
        Check(firstBlocker.GetCurrentZoneName() == "tarpits" && secondBlocker.GetCurrentHealth() == 4, "The first hit should kill the first blocker and damage the second blocker.");

        var secondHit = resolver.ResolveSecondCombatHit(defenderPlayer, combatState);
        Check(secondHit.Count == 0, "A dead first blocker should not have its locked second hit reassigned to another blocker.");
    }
    private static void CombatDoubleStrikeDeadAttackerSecondHitSmoke()
    {
        var combatState = CreateDirectCombatState(out var board, out var resolver, out _, out var defenderPlayer, out var attacker, out var firstBlocker, out _);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.ModifyCurrentHealth(-4, false) && firstBlocker.ModifyCurrentAttack(2), "The Double Strike attacker should begin at 1 HP and face a 5-ATK blocker.");
        combatState.Blockers[attacker] = new List<CardInstance> { firstBlocker };

        var firstHit = resolver.ResolveFirstCombatHit(defenderPlayer, combatState);
        resolver.ApplyPendingCombatDamage(firstHit, combatState);
        board.CollectCardsSentToTarpits();
        Check(attacker.GetCurrentZoneName() == "tarpits", "The attacker should leave play during the first hit.");
        Check(resolver.ResolveSecondCombatHit(defenderPlayer, combatState).Count == 0, "A Double Strike attacker that left play should be skipped on hit two.");
    }
    private static void CombatDoubleStrikeSecondHitIdempotenceSmoke()
    {
        var combatState = CreateDirectCombatState(out var board, out var resolver, out _, out var defenderPlayer, out var attacker, out var firstBlocker, out _);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1), "The attacker should have Double Strike.");
        combatState.Blockers[attacker] = new List<CardInstance> { firstBlocker };

        var firstHit = resolver.ResolveFirstCombatHit(defenderPlayer, combatState);
        resolver.ApplyPendingCombatDamage(firstHit, combatState);
        board.CollectCardsSentToTarpits();
        var secondHit = resolver.ResolveSecondCombatHit(defenderPlayer, combatState);
        resolver.ApplyPendingCombatDamage(secondHit, combatState);
        var healthAfterSecondHit = firstBlocker.GetCurrentHealth();
        var repeatedSecondHit = resolver.ResolveSecondCombatHit(defenderPlayer, combatState);
        resolver.ApplyPendingCombatDamage(repeatedSecondHit, combatState);
        Check(repeatedSecondHit.Count == 0 && firstBlocker.GetCurrentHealth() == healthAfterSecondHit, "Resolving the second hit again should not deal additional damage.");
    }
    private static void CombatDoubleStrikePunctureSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.AddKeyword(Keywords.Puncture.Name, 1) && attacker.AddKeyword(Keywords.Venomous.Name, 1), "The attacker should have Double Strike, Puncture and Venomous.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Double Strike Puncture combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Double Strike Puncture combat should resolve.");
        Check(blocker.GetCurrentHealth() == 2, "Double Strike Puncture should ignore the blocker's DEF before splitting damage.");
        Check(blocker.RemoveCounter("poison", 1) && blocker.HasCounter("poison") && blocker.RemoveCounter("poison", 1) && !blocker.HasCounter("poison"), "Double Strike Puncture should trigger on both hits.");
    }
    private static void CombatDoubleStrikeCrushSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.AddKeyword(Keywords.Crush.Name, 1) && attacker.AddKeyword(Keywords.Venomous.Name, 1), "The attacker should have Double Strike, Crush 1 and Venomous.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Double Strike Crush combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Double Strike Crush combat should resolve.");
        Check(blocker.GetCurrentDefense() == 1 && blocker.GetCurrentHealth() == 3, "Crush should reduce DEF before Double Strike damage is calculated and split.");
        Check(blocker.RemoveCounter("poison", 1) && blocker.HasCounter("poison") && blocker.RemoveCounter("poison", 1) && !blocker.HasCounter("poison"), "Double Strike Crush should trigger on both hits.");
    }
    private static void CombatDoubleStrikeSpikedSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.ModifyCurrentHealth(-3, false) && blocker.AddKeyword(Keywords.Spiked.Name, 1), "The attacker should be a 2-HP Double Strike dinosaur and the blocker should have Spiked.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Double Strike attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Spiked blocker should be declared.");
        Check(game.FinishBlockerDeclaration(), "Finishing blocker declaration should queue Spiked before either Double Strike hit.");
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(attacker.GetCurrentZoneName() == "tarpits" && game.ResolveCombat(), "Spiked should resolve before either Double Strike hit.");
        Check(blocker.GetCurrentHealth() == 5, "A Double Strike attacker killed by Spiked should deal no combat damage.");
    }
    private static void CombatDoubleStrikeVsDoubleStrikeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && attacker.AddKeyword(Keywords.Venomous.Name, 1) && blocker.AddKeyword(Keywords.DoubleStrike.Name, 1) && blocker.AddKeyword(Keywords.Venomous.Name, 1) && attacker.ModifyCurrentAttack(2) && blocker.ModifyCurrentAttack(2), "Both combatants should have Double Strike, Venomous and 5 ATK.");
        Check(DeclareAttackersAndPassPriority(game, attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Double Strike versus Double Strike combat should be declared.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Double Strike versus Double Strike combat should resolve.");
        Check(attacker.GetCurrentHealth() == 2 && blocker.GetCurrentHealth() == 2, "Both Double Strike combatants should deal first hits simultaneously, then surviving second hits.");
        Check(attacker.RemoveCounter("poison", 1) && attacker.HasCounter("poison") && attacker.RemoveCounter("poison", 1) && !attacker.HasCounter("poison"), "The Double Strike blocker should trigger twice.");
        Check(blocker.RemoveCounter("poison", 1) && blocker.HasCounter("poison") && blocker.RemoveCounter("poison", 1) && !blocker.HasCounter("poison"), "The Double Strike attacker should trigger twice.");
    }
    private static void CombatDoubleStrikeThickHideSmoke()
    {
        var targetGame = CreateCombatGame(out var targetPlayer, out var targetDefender, out var targetAttacker, out var thickHideBlocker);
        Check(targetAttacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && targetAttacker.AddKeyword(Keywords.Venomous.Name, 1) && thickHideBlocker.AddKeyword(Keywords.ThickHide.Name, 1) && targetAttacker.ModifyCurrentAttack(2), "The Double Strike attacker should be Venomous and the blocker should have Thick Hide.");
        Check(DeclareAttackersAndPassPriority(targetGame, targetPlayer, new List<CardInstance> { targetAttacker }) && targetGame.DeclareBlocker(targetDefender, targetAttacker, thickHideBlocker), "The Thick Hide target combat should be declared.");
        Check(FinishBlockersAndPassPriority(targetGame) && targetGame.ResolveCombat(), "The Thick Hide target combat should resolve.");
        Check(!thickHideBlocker.HasCounter("poison"), "Thick Hide should suppress damage-triggered abilities separately for both hits.");

        var sourceGame = CreateCombatGame(out var sourcePlayer, out var sourceDefender, out var thickHideAttacker, out var normalBlocker);
        Check(thickHideAttacker.AddKeyword(Keywords.DoubleStrike.Name, 1) && thickHideAttacker.AddKeyword(Keywords.Venomous.Name, 1) && thickHideAttacker.AddKeyword(Keywords.ThickHide.Name, 1) && thickHideAttacker.ModifyCurrentAttack(2), "The Double Strike attacker should have Thick Hide and Venomous.");
        Check(DeclareAttackersAndPassPriority(sourceGame, sourcePlayer, new List<CardInstance> { thickHideAttacker }) && sourceGame.DeclareBlocker(sourceDefender, thickHideAttacker, normalBlocker), "The Thick Hide source combat should be declared.");
        Check(FinishBlockersAndPassPriority(sourceGame) && sourceGame.ResolveCombat(), "The Thick Hide source combat should resolve.");
        Check(normalBlocker.RemoveCounter("poison", 1) && normalBlocker.HasCounter("poison") && normalBlocker.RemoveCounter("poison", 1) && !normalBlocker.HasCounter("poison"), "Thick Hide should not suppress the source's Venomous ability for either hit.");
    }
    private static void CombatTappedBlockerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.TapCard(), "The blocker should be tapped for this rejection case.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "A tapped blocker should not block.");
    }
    private static void CombatApexBlockingSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.AddKeyword("apex", 1) && blocker.ModifyCurrentSize(-1), "The attacker should be Apex and the blocker should be smaller.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Apex attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "A smaller dinosaur should not block Apex.");
    }
    private static void FearsomeMultiBlockerDamageSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker);
        Check(attacker.AddKeyword("fearsome", 1) && attacker.ModifyCurrentAttack(7), "The Fearsome attacker should have 10 ATK.");

        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        var secondBlocker = defenderPlayer.Hand.Peek();
        Check(defenderPlayer.AddBiomass(10) && game.PlayCard(defenderPlayer, secondBlocker, BiomeType.Tundra), "The second blocker should enter play.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!secondBlocker.IsTapped(), "The second blocker should be untapped before the focused combat.");
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        AdvanceToCombat(game);

        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Fearsome attacker should be declared.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, firstBlocker), "The first blocker should be declared in order.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, secondBlocker), "The second blocker should be declared in order.");
        Check(FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Fearsome multi-blocker combat should resolve.");

        Check(firstBlocker.GetCurrentZoneName() == "tarpits", "The first blocker should receive enough assigned ATK to be defeated.");
        Check(secondBlocker.GetCurrentHealth() == 4, "The second blocker should receive only the remaining assigned ATK.");
        Check(attacker.GetCurrentHealth() == 3, "The attacker should receive both blockers' combat damage.");
    }
    private static void CombatRulesBoundarySmoke()
    {
        var game = CreateCombatGame(out _, out _, out var attacker, out _);
        Check(game.GetCurrentPhase == GameInstance.GamePhases.Combat && !attacker.IsTapped(), "A next-turn attacker should be untapped in Combat.");
        var entryGame = NewStartedGame(out var entryPlayer, out _); AdvanceToMain(entryGame); var entry = entryPlayer.Hand.Peek();
        Check(entryPlayer.AddBiomass(10) && entryGame.PlayCard(entryPlayer, entry, BiomeType.Tundra) && !entry.IsTapped(), "Non-Haste cards should enter untapped.");
        Check(entry.TapCard() && entry.UntapCard() && entry.ResetForTurn() && !entry.CanAttackOnTurn(entryGame.GetTurnCount), "Untapping and resetting the card should preserve its entry-turn attack restriction.");
        GameTestSetup.CloseEmptyResponseWindow(entryGame);
        AdvanceToCombat(entryGame);
        Check(!entryGame.DeclareAttackers(entryPlayer, new List<CardInstance> { entry }), "Non-Haste cards should not attack on entry turn.");
    }
    private static bool AdvanceToCombatAndDeclare(GameInstance game, PlayerState player, CardInstance card)
    {
        AdvanceToCombat(game);
        return game.DeclareAttackers(player, new List<CardInstance> { card });
    }
}
