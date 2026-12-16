internal static partial class SmokeTests
{
    private static void UnblockedCombatSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out _);
        Check(!attacker.IsTapped() && game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "An untapped controlled attacker should be declared.");
        Check(attacker.IsTapped() && game.FinishBlockerDeclaration() && game.ResolveCombat(), "Unblocked combat should resolve.");
        Check(defenderPlayer.getHealth() == 37 && game.AdvancePhase(), "Unblocked attack should damage the player and advance.");
    }

    private static void BlockedCombatSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The defender should declare a legal blocker.");
        Check(blocker.IsTapped() && game.FinishBlockerDeclaration() && game.ResolveCombat(), "Blocked combat should resolve.");
        Check(attacker.GetCurrentHealth() == 4 && blocker.GetCurrentHealth() == 4, "Combat damage should apply ATK minus DEF.");
        Check(defenderPlayer.getHealth() == 40, "A blocked attacker should not damage the player without Stampede.");
    }

    private static void CombatRejectionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(!game.DeclareAttackers(defenderPlayer, new List<CardInstance> { attacker }), "The defender should not declare attackers.");
        Check(!game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker, attacker }), "Duplicate attackers should be rejected.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "A legal attacker should be declared.");
        Check(!game.DeclareAttackers(attackerPlayer, new List<CardInstance>()), "A second attacker declaration should fail.");
        Check(!game.AdvancePhase() && !game.DeclareBlocker(attackerPlayer, attacker, blocker), "Combat should reject premature advance and attacker blockers.");
        Check(game.FinishBlockerDeclaration() && !game.AdvancePhase(), "Combat should wait for damage resolution.");
        Check(!game.FinishBlockerDeclaration() && game.ResolveCombat() && !game.ResolveCombat(), "Combat should resolve exactly once.");
    }

    private static void CombatDamageSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.ModifyCurrentAttack(10) && blocker.ModifyCurrentAttack(10), "Test combatants should receive lethal attack bonuses.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "Lethal combatants should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "Lethal combat should resolve.");
        Check(attacker.GetCurrentZoneName() == "tarpits" && blocker.GetCurrentZoneName() == "tarpits", "Lethal combat should send both dinosaurs to Tarpits.");
        Check(attackerPlayer.tarpits.size() == 1 && defenderPlayer.tarpits.size() == 1, "Combat cleanup should collect dead cards.");
    }

    private static void CombatAttackLegalitySmoke()
    {
        var coldGame = CreateCombatGame(out var coldPlayer, out _, out var coldAttacker, out _);
        Check(coldAttacker.addTrait(Traits.Ectotherm) && !coldGame.DeclareAttackers(coldPlayer, new List<CardInstance> { coldAttacker }), "Ectotherm should not attack from a cold biome.");
        var hasteGame = NewStartedGame(out var hastePlayer, out _); AdvanceToMain(hasteGame); var haste = hastePlayer.hand.Peek();
        Check(haste.addKeyword("haste", 1) && hastePlayer.addBiomass(10) && hasteGame.PlayCard(hastePlayer, haste, BiomeType.Tundra), "Haste should enter play.");
        Check(!haste.IsTapped() && AdvanceToCombatAndDeclare(hasteGame, hastePlayer, haste), "Haste should attack on entry turn.");
    }

    private static void CombatPunctureSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword("puncture", 1) && game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "Puncture attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker) && game.FinishBlockerDeclaration() && game.ResolveCombat(), "Puncture combat should resolve.");
        Check(blocker.GetCurrentHealth() == 2, "Puncture should ignore DEF.");
    }

    private static void CombatStampedeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword("stampede", 1) && attacker.ModifyCurrentAttack(7), "Stampede attacker should be strengthened.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "Stampede combatants should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "Stampede combat should resolve.");
        Check(defenderPlayer.getHealth() == 37, "Stampede should deal only excess attack to the player.");
    }

    private static void CombatFearsomeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker);
        Check(attacker.addKeyword("fearsome", 1), "Fearsome attacker should gain Fearsome.");
        EndEmptyCombatTurn(game); AdvanceToMain(game); var secondBlocker = defenderPlayer.hand.Peek();
        Check(defenderPlayer.addBiomass(10) && game.PlayCard(defenderPlayer, secondBlocker, BiomeType.Tundra), "Second blocker should enter play.");
        Check(secondBlocker.untapCard(), "The second blocker should be untapped before the focused combat.");
        AdvanceToCombat(game); EndEmptyCombatTurn(game); AdvanceToMain(game); AdvanceToCombat(game);
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "Fearsome attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, firstBlocker) && game.DeclareBlocker(defenderPlayer, attacker, secondBlocker), "Fearsome should allow two blockers.");
    }

    private static void CombatCrushOneSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker);
        Check(attacker.addKeyword("crush", 1) && attacker.addKeyword("fearsome", 1), "The attacker should have Crush 1 and Fearsome.");

        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        var zeroDefenseBlocker = defenderPlayer.hand.Peek();
        Check(zeroDefenseBlocker.ModifyCurrentDefense(-2, false), "The second blocker should start at zero DEF.");
        Check(defenderPlayer.addBiomass(10) && game.PlayCard(defenderPlayer, zeroDefenseBlocker, BiomeType.Tundra), "The zero-DEF blocker should enter play.");
        Check(zeroDefenseBlocker.untapCard(), "The zero-DEF blocker should be untapped before the focused combat.");
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        AdvanceToCombat(game);

        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Crush attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, firstBlocker), "The 2-DEF blocker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, zeroDefenseBlocker), "The 0-DEF blocker should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "Crush combat should resolve.");

        Check(firstBlocker.GetCurrentDefense() == 1, "Crush 1 should reduce 2 DEF to 1 DEF.");
        Check(zeroDefenseBlocker.GetCurrentDefense() == 0, "Crush 1 should not reduce DEF below zero.");
        Check(firstBlocker.GetCurrentHealth() == 3, "Combat damage should use the reduced DEF.");

        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase(), "The combat turn should end.");
        Check(game.AdvancePhase(), "The next Untap phase should resolve.");
        Check(firstBlocker.GetCurrentDefense() == 1, "Reduced DEF should persist after the turn and ResolveUntap.");
    }

    private static void CombatCrushFiveSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword("crush", 5), "The attacker should have Crush 5.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Crush 5 attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The blocker should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "Crush 5 combat should resolve.");
        Check(blocker.GetCurrentDefense() == 0, "Crush 5 should reduce a 2-DEF blocker to zero.");
        Check(blocker.GetCurrentHealth() == 2, "Combat damage should use the zero DEF produced by Crush 5.");
    }

    private static void CombatFlyingRestrictionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addTrait(Traits.Flying), "The attacker should gain Flying.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Flying attacker should be declared.");
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "A normal dinosaur should not block Flying.");
    }

    private static void CombatReachSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addTrait(Traits.Flying) && blocker.addKeyword(Keywords.Reach.name, 1), "The attacker should have Flying and the blocker should have Reach.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Flying attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "Reach should allow the blocker to block Flying.");
    }

    private static void CombatFlyingBlockerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addTrait(Traits.Flying) && blocker.addTrait(Traits.Flying), "Both dinosaurs should have Flying.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "A Flying dinosaur should block another Flying dinosaur.");
    }

    private static void CombatReachBiomeBoundarySmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addTrait(Traits.Flying) && blocker.addKeyword(Keywords.Reach.name, 1), "The attacker should have Flying and the blocker should have Reach.");
        Check(blocker.migrate(BiomeType.Wetlands), "The Reach blocker should move to another biome.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Flying attacker should be declared.");
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "Reach should not permit blocking across biomes.");
    }

    private static void CombatAquaticBlockingSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addTrait(Traits.Aquatic), "The attacker should gain Aquatic.");
        Check(attacker.migrate(BiomeType.Wetlands) && blocker.migrate(BiomeType.Wetlands), "Both dinosaurs should enter Wetlands.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Aquatic attacker should be declared.");
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "A grounded non-Aquatic dinosaur should not block an Aquatic dinosaur in Wetlands.");
    }

    private static void CombatAquaticOutsideWetlandsSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addTrait(Traits.Aquatic), "The attacker should gain Aquatic.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Aquatic attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "Aquatic restrictions should not apply outside Wetlands.");
    }

    private static void CombatAmphibiousOverrideSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addTrait(Traits.Aquatic) && blocker.addKeyword(Keywords.Amphibious.name, 1), "The attacker should be Aquatic and the blocker should have Amphibious.");
        Check(attacker.migrate(BiomeType.Wetlands) && blocker.migrate(BiomeType.Wetlands), "Both dinosaurs should enter Wetlands.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Aquatic attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "Amphibious should override the Aquatic restriction.");
    }

    private static void CombatSpikedDeclarationDamageSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.addKeyword(Keywords.Spiked.name, 1), "The blocker should gain Spiked.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Spiked blocker should be declared.");
        Check(attacker.GetCurrentHealth() == 3, "Spiked should deal 2 damage on blocker declaration, ignoring the attacker's DEF.");
    }

    private static void CombatSpikedKillsBeforeCombatDamageSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.ModifyCurrentHealth(-3, false), "The attacker should be reduced to 2 HP for the lethal Spiked case.");
        Check(blocker.addKeyword(Keywords.Spiked.name, 1), "The blocker should gain Spiked.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Spiked blocker should be declared.");
        Check(attacker.GetCurrentZoneName() == "tarpits", "Lethal Spiked damage should remove the attacker before combat damage.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "Combat should resolve after the attacker dies to Spiked.");
        Check(blocker.GetCurrentHealth() == 5, "An attacker killed by Spiked should deal no normal combat damage.");
    }

    private static void CombatBleedTriggerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Bleed.name, 1), "The attacker should gain Bleed.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "Bleed combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "Bleed combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && blocker.hasCounter("bleed"), "Bleed should apply when combat damage reduces a blocker's HP.");
    }

    private static void CombatBleedDefenseAbsorptionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Bleed.name, 1) && attacker.ModifyCurrentAttack(-1), "The Bleed attacker should deal exactly enough damage for the blocker's DEF to absorb it.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The DEF absorption combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The DEF absorption combat should resolve.");
        Check(blocker.GetCurrentHealth() == 5 && !blocker.hasCounter("bleed"), "Bleed should not trigger when DEF prevents HP damage.");
    }

    private static void CombatBleedDoesNotStackSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Bleed.name, 1), "The attacker should gain Bleed.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The first Bleed combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The first Bleed combat should resolve.");
        Check(blocker.addCounter("bleed", 1), "A second Bleed application should be attempted.");
        Check(blocker.removeCounter("bleed", 1) && !blocker.hasCounter("bleed"), "Repeated Bleed triggers should leave only one Bleed counter.");
    }

    private static void CombatBleedLethalTargetCleanupSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Bleed.name, 1) && attacker.ModifyCurrentAttack(7), "The Bleed attacker should be lethal.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The lethal Bleed combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The lethal Bleed combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits" && !blocker.hasCounter("bleed"), "A blocker that leaves play should not retain a Bleed counter.");
    }

    private static void CombatBleedBlockerDirectionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.addKeyword(Keywords.Bleed.name, 1), "The blocker should gain Bleed.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Bleed blocker combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Bleed blocker combat should resolve.");
        Check(!attacker.hasCounter("bleed"), "A Bleed blocker should not make the attacking dinosaur Bleeding.");
    }

    private static void CombatVenomousTriggerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Venomous.name, 1), "The attacker should gain Venomous 1.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Venomous combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Venomous combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && blocker.hasCounter("poison"), "Venomous should poison a target whose HP was reduced by combat damage.");
    }

    private static void CombatVenomousDefenseAbsorptionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Venomous.name, 1) && attacker.ModifyCurrentAttack(-1), "The Venomous attacker should deal damage fully absorbed by DEF.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The DEF absorption combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The DEF absorption combat should resolve.");
        Check(blocker.GetCurrentHealth() == 5 && !blocker.hasCounter("poison"), "Venomous should not trigger when DEF prevents HP damage.");
    }

    private static void CombatVenomousLevelSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Venomous.name, 2), "The attacker should gain Venomous 2.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Venomous 2 combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Venomous 2 combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "inplay" && blocker.hasCounter("poison"), "Venomous 2 should place two Poison counters without killing a five-HP blocker.");
        Check(blocker.removeCounter("poison", 1) && blocker.hasCounter("poison") && blocker.removeCounter("poison", 1) && !blocker.hasCounter("poison"), "Venomous 2 should leave exactly two removable Poison counters.");
    }

    private static void CombatPoisonousTraitGateSmoke()
    {
        var carnivoreGame = CreateCombatGame(out var carnivorePlayer, out var carnivoreDefender, out var carnivore, out var carnivoreBlocker);
        Check(carnivore.addTrait(Traits.Carnivore) && carnivoreBlocker.addKeyword(Keywords.Poisonous.name, 1), "A Carnivore should fight a Poisonous blocker.");
        Check(carnivoreGame.DeclareAttackers(carnivorePlayer, new List<CardInstance> { carnivore }) && carnivoreGame.DeclareBlocker(carnivoreDefender, carnivore, carnivoreBlocker), "The Carnivore Poisonous combat should be declared.");
        Check(carnivoreGame.FinishBlockerDeclaration() && carnivoreGame.ResolveCombat(), "The Carnivore Poisonous combat should resolve.");
        Check(carnivore.hasCounter("poison"), "Poisonous should poison a Carnivore that deals combat damage.");

        var omnivoreGame = CreateCombatGame(out var omnivorePlayer, out var omnivoreDefender, out var omnivore, out var omnivoreBlocker);
        Check(omnivore.addTrait(Traits.Omnivore) && omnivoreBlocker.addKeyword(Keywords.Poisonous.name, 1), "An Omnivore should fight a Poisonous blocker.");
        Check(omnivoreGame.DeclareAttackers(omnivorePlayer, new List<CardInstance> { omnivore }) && omnivoreGame.DeclareBlocker(omnivoreDefender, omnivore, omnivoreBlocker), "The Omnivore Poisonous combat should be declared.");
        Check(omnivoreGame.FinishBlockerDeclaration() && omnivoreGame.ResolveCombat(), "The Omnivore Poisonous combat should resolve.");
        Check(omnivore.hasCounter("poison"), "Poisonous should poison an Omnivore that deals combat damage.");
    }

    private static void CombatPoisonousNonCarnivoreSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addTrait(Traits.Herbivore) && blocker.addKeyword(Keywords.Poisonous.name, 1), "A Herbivore should fight a Poisonous blocker.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Herbivore Poisonous combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Herbivore Poisonous combat should resolve.");
        Check(!attacker.hasCounter("poison"), "Poisonous should not poison a non-Carnivore, non-Omnivore source.");
    }

    private static void CombatPoisonousLevelSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addTrait(Traits.Carnivore) && blocker.addKeyword(Keywords.Poisonous.name, 2), "A Carnivore should fight a Poisonous 2 blocker.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Poisonous 2 combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Poisonous 2 combat should resolve.");
        Check(attacker.hasCounter("poison") && attacker.removeCounter("poison", 1) && attacker.hasCounter("poison") && attacker.removeCounter("poison", 1) && !attacker.hasCounter("poison"), "Poisonous 2 should place two Poison counters on the damage source.");
    }

    private static void CombatPoisonImmuneSmoke()
    {
        var venomousGame = CreateCombatGame(out var venomousPlayer, out var venomousDefender, out var venomous, out var immuneBlocker);
        Check(venomous.addKeyword(Keywords.Venomous.name, 1) && immuneBlocker.addKeyword(Keywords.Immune.name, 1), "The Venomous target should be Immune.");
        Check(venomousGame.DeclareAttackers(venomousPlayer, new List<CardInstance> { venomous }) && venomousGame.DeclareBlocker(venomousDefender, venomous, immuneBlocker), "The Immune Venomous combat should be declared.");
        Check(venomousGame.FinishBlockerDeclaration() && venomousGame.ResolveCombat(), "The Immune Venomous combat should resolve.");
        Check(!immuneBlocker.hasCounter("poison"), "Immune should prevent Venomous Poison.");

        var poisonousGame = CreateCombatGame(out var poisonousPlayer, out var poisonousDefender, out var immuneAttacker, out var poisonousBlocker);
        Check(immuneAttacker.addTrait(Traits.Carnivore) && immuneAttacker.addKeyword(Keywords.Immune.name, 1) && poisonousBlocker.addKeyword(Keywords.Poisonous.name, 1), "The Carnivore source should be Immune against a Poisonous blocker.");
        Check(poisonousGame.DeclareAttackers(poisonousPlayer, new List<CardInstance> { immuneAttacker }) && poisonousGame.DeclareBlocker(poisonousDefender, immuneAttacker, poisonousBlocker), "The Immune Poisonous combat should be declared.");
        Check(poisonousGame.FinishBlockerDeclaration() && poisonousGame.ResolveCombat(), "The Immune Poisonous combat should resolve.");
        Check(!immuneAttacker.hasCounter("poison"), "Immune should prevent Poisonous Poison.");
    }

    private static void CombatPoisonThresholdSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Venomous.name, 1) && blocker.addCounter("poison", 1) && blocker.addCounter("poison", 1), "The blocker should begin with two Poison counters.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Poison threshold combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Poison threshold combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits", "The third Poison counter should send the dinosaur to the Tarpits immediately.");
    }

    private static void CombatThickHideBleedSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Bleed.name, 1) && blocker.addKeyword(Keywords.ThickHide.name, 1), "The attacker should have Bleed and the blocker should have Thick Hide.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Thick Hide Bleed combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Thick Hide Bleed combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && !blocker.hasCounter("bleed"), "Thick Hide should prevent Bleed caused by combat damage reducing the blocker.");
    }

    private static void CombatThickHideVenomousTargetSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Venomous.name, 1) && blocker.addKeyword(Keywords.ThickHide.name, 1), "The attacker should have Venomous and the blocker should have Thick Hide.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Thick Hide Venomous combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Thick Hide Venomous combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && !blocker.hasCounter("poison"), "Thick Hide should prevent Venomous Poison caused by combat damage reducing the blocker.");
    }

    private static void CombatThickHideVenomousAttackerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.ThickHide.name, 1) && attacker.addKeyword(Keywords.Venomous.name, 1), "The attacker should have Thick Hide and Venomous.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Thick Hide attacker combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Thick Hide attacker combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && blocker.hasCounter("poison"), "Thick Hide should not suppress Venomous when the attacker reduces another dinosaur's HP.");
    }

    private static void CombatGorgeAttackerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Gorge.name, 1) && attacker.ModifyCurrentAttack(7) && attacker.ModifyCurrentHealth(-2, false), "The attacker should have Gorge, 10 ATK and 3 HP.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The attacking Gorge combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The attacking Gorge combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits" && attacker.GetCurrentHealth() == 4, "An attacking Gorge dinosaur should heal 2 HP when its combat damage kills a blocker.");
    }

    private static void CombatGorgeBlockerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.addKeyword(Keywords.Gorge.name, 1) && blocker.ModifyCurrentAttack(7) && blocker.ModifyCurrentHealth(-2, false), "The blocker should have Gorge, 10 ATK and 3 HP.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The blocking Gorge combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The blocking Gorge combat should resolve.");
        Check(attacker.GetCurrentZoneName() == "tarpits" && blocker.GetCurrentHealth() == 4, "A blocking Gorge dinosaur should heal 2 HP when its combat damage kills the attacker.");
    }

    private static void CombatGorgeMaximumHealthSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Gorge.name, 1) && attacker.ModifyCurrentAttack(7), "The attacker should have Gorge and 10 ATK.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The maximum-health Gorge combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The maximum-health Gorge combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits" && attacker.GetCurrentHealth() == 5, "Gorge should not heal above maximum HP.");
    }

    private static void CombatGorgeNonlethalSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Gorge.name, 1) && attacker.ModifyCurrentHealth(-2, false), "The attacker should have Gorge and 3 HP.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The nonlethal Gorge combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The nonlethal Gorge combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && attacker.GetCurrentHealth() == 2, "Gorge should not heal when combat damage only reduces an enemy's HP.");
    }

    private static void CombatGorgeUnblockedSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out _);
        Check(attacker.addKeyword(Keywords.Gorge.name, 1) && attacker.ModifyCurrentHealth(-2, false), "The unblocked attacker should have Gorge and 3 HP.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.FinishBlockerDeclaration() && game.ResolveCombat(), "The unblocked Gorge combat should resolve.");
        Check(defenderPlayer.getHealth() == 37 && attacker.GetCurrentHealth() == 3, "Gorge should not trigger from combat damage dealt to a player.");
    }

    private static void CombatGorgeMultipleKillsSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker);
        Check(attacker.addKeyword(Keywords.Gorge.name, 1) && attacker.addKeyword(Keywords.Fearsome.name, 1) && attacker.ModifyCurrentAttack(14) && attacker.ModifyCurrentHealth(-3, false), "The Fearsome Gorge attacker should have 17 ATK and 2 HP.");
        Check(firstBlocker.ModifyCurrentAttack(-3), "The first blocker should deal no combat damage.");

        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        var secondBlocker = defenderPlayer.hand.Peek();
        Check(defenderPlayer.addBiomass(10) && game.PlayCard(defenderPlayer, secondBlocker, BiomeType.Tundra), "The second blocker should enter play.");
        Check(secondBlocker.untapCard() && secondBlocker.ModifyCurrentAttack(-3), "The second blocker should be untapped and deal no combat damage.");
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        AdvanceToCombat(game);

        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, firstBlocker) && game.DeclareBlocker(defenderPlayer, attacker, secondBlocker), "The multiple-kill Gorge combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The multiple-kill Gorge combat should resolve.");
        Check(firstBlocker.GetCurrentZoneName() == "tarpits" && secondBlocker.GetCurrentZoneName() == "tarpits" && attacker.GetCurrentHealth() == 5, "Gorge should heal 2 HP for each enemy blocker it kills.");
    }

    private static void CombatGorgeThickHideSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Gorge.name, 1) && attacker.addKeyword(Keywords.ThickHide.name, 1) && attacker.ModifyCurrentAttack(7) && attacker.ModifyCurrentHealth(-2, false), "The attacker should have Gorge, Thick Hide, 10 ATK and 3 HP.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Thick Hide Gorge combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Thick Hide Gorge combat should resolve.");
        Check(blocker.GetCurrentZoneName() == "tarpits" && attacker.GetCurrentHealth() == 4, "Thick Hide should not suppress Gorge triggered by its dinosaur killing another dinosaur.");
    }

    private static void CombatGorgeMutualLethalSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.Gorge.name, 1) && attacker.ModifyCurrentAttack(7) && blocker.ModifyCurrentAttack(7), "Both combatants should be lethal and the attacker should have Gorge.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The mutual-lethal Gorge combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The mutual-lethal Gorge combat should resolve.");
        Check(attacker.GetCurrentZoneName() == "tarpits" && blocker.GetCurrentZoneName() == "tarpits", "A Gorge trigger should not resurrect its source after simultaneous lethal combat damage.");
    }

    private static void CombatDoubleStrikeAttackerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out _);
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1), "The attacker should gain Double Strike.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.FinishBlockerDeclaration() && game.ResolveCombat(), "The unblocked Double Strike combat should resolve.");
        Check(defenderPlayer.getHealth() == 34, "An unblocked Double Strike attacker should hit the defending player twice.");
    }

    private static void CombatDoubleStrikeNormalAttackerOnceSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out _);
        Check(!attacker.hasKeyword(Keywords.DoubleStrike.name), "The control attacker should not have Double Strike.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.FinishBlockerDeclaration() && game.ResolveCombat(), "The normal attacker combat should resolve.");
        Check(defenderPlayer.getHealth() == 37, "A non-Double Strike attacker should hit the defending player once.");
    }

    private static void CombatDoubleStrikeAttackerDiesAfterFirstHitSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.ModifyCurrentHealth(-4, false), "The Double Strike attacker should begin at 1 HP.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The first-hit death combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The first-hit death combat should resolve.");
        Check(attacker.GetCurrentZoneName() == "tarpits" && blocker.GetCurrentHealth() == 4, "A Double Strike attacker that dies after hit one should not deal hit two.");
    }

    private static void CombatDoubleStrikeBlockerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.addKeyword(Keywords.DoubleStrike.name, 1) && blocker.addKeyword(Keywords.Venomous.name, 1) && blocker.ModifyCurrentAttack(2), "The blocker should have Double Strike, Venomous and 5 ATK.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Double Strike blocker combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Double Strike blocker combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && attacker.GetCurrentHealth() == 2, "A surviving Double Strike blocker should deal both hits.");
        Check(attacker.removeCounter("poison", 1) && attacker.hasCounter("poison") && attacker.removeCounter("poison", 1) && !attacker.hasCounter("poison"), "A surviving Double Strike blocker should trigger Venomous twice.");
    }

    private static void CombatDoubleStrikeRoundingSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.addKeyword(Keywords.Venomous.name, 1) && attacker.ModifyCurrentAttack(2), "The attacker should have Double Strike, Venomous and 5 ATK.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The rounding combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The rounding combat should resolve.");
        Check(blocker.GetCurrentHealth() == 2, "Three damage after DEF should be split as 2 on the first hit and 1 on the second hit.");
        Check(blocker.removeCounter("poison", 1) && blocker.hasCounter("poison") && blocker.removeCounter("poison", 1) && !blocker.hasCounter("poison"), "Rounding should still produce two separate damage-trigger opportunities.");
    }

    private static void CombatDoubleStrikeDamageTriggersSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.addKeyword(Keywords.Venomous.name, 1) && attacker.ModifyCurrentAttack(2), "The attacker should have Double Strike, Venomous and 5 ATK.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The per-hit trigger combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The per-hit trigger combat should resolve.");
        Check(blocker.removeCounter("poison", 1) && blocker.hasCounter("poison") && blocker.removeCounter("poison", 1) && !blocker.hasCounter("poison"), "Venomous should trigger separately for each Double Strike hit.");
    }

    private static void CombatDoubleStrikeLockedAssignmentsSmoke()
    {
        var combatState = CreateDirectCombatState(out var board, out var resolver, out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker, out var secondBlocker);
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.addKeyword(Keywords.Fearsome.name, 1) && attacker.ModifyCurrentAttack(7), "The Fearsome Double Strike attacker should have 10 ATK.");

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
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.addKeyword(Keywords.Venomous.name, 1), "The attacker should have Double Strike and Venomous.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The zero-second-hit combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The zero-second-hit combat should resolve.");
        Check(blocker.GetCurrentHealth() == 4 && blocker.removeCounter("poison", 1) && !blocker.hasCounter("poison") && !blocker.removeCounter("poison", 1), "A total damage of 1 should deal only on hit one and should not trigger hit-two damage effects.");
    }

    private static void CombatDoubleStrikeDeadBlockerNotReassignedSmoke()
    {
        var combatState = CreateDirectCombatState(out var board, out var resolver, out _, out var defenderPlayer, out var attacker, out var firstBlocker, out var secondBlocker);
        firstBlocker = new CardInstance(Dino(health: 1, defense: 0), 1010);
        Check(board.AddCardToBoard(defenderPlayer, firstBlocker, BiomeType.Tundra), "The replacement first blocker should enter play.");
        combatState.Blockers[attacker][0] = firstBlocker;
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.addKeyword(Keywords.Fearsome.name, 1) && attacker.ModifyCurrentAttack(1), "The attacker should have Double Strike, Fearsome and 4 ATK.");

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
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.ModifyCurrentHealth(-4, false) && firstBlocker.ModifyCurrentAttack(2), "The Double Strike attacker should begin at 1 HP and face a 5-ATK blocker.");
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
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1), "The attacker should have Double Strike.");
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
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.addKeyword(Keywords.Puncture.name, 1) && attacker.addKeyword(Keywords.Venomous.name, 1), "The attacker should have Double Strike, Puncture and Venomous.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Double Strike Puncture combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Double Strike Puncture combat should resolve.");
        Check(blocker.GetCurrentHealth() == 2, "Double Strike Puncture should ignore the blocker's DEF before splitting damage.");
        Check(blocker.removeCounter("poison", 1) && blocker.hasCounter("poison") && blocker.removeCounter("poison", 1) && !blocker.hasCounter("poison"), "Double Strike Puncture should trigger on both hits.");
    }

    private static void CombatDoubleStrikeCrushSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.addKeyword(Keywords.Crush.name, 1) && attacker.addKeyword(Keywords.Venomous.name, 1), "The attacker should have Double Strike, Crush 1 and Venomous.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Double Strike Crush combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Double Strike Crush combat should resolve.");
        Check(blocker.GetCurrentDefense() == 1 && blocker.GetCurrentHealth() == 3, "Crush should reduce DEF before Double Strike damage is calculated and split.");
        Check(blocker.removeCounter("poison", 1) && blocker.hasCounter("poison") && blocker.removeCounter("poison", 1) && !blocker.hasCounter("poison"), "Double Strike Crush should trigger on both hits.");
    }

    private static void CombatDoubleStrikeSpikedSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.ModifyCurrentHealth(-3, false) && blocker.addKeyword(Keywords.Spiked.name, 1), "The attacker should be a 2-HP Double Strike dinosaur and the blocker should have Spiked.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Double Strike attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Spiked blocker should be declared.");
        Check(attacker.GetCurrentZoneName() == "tarpits" && game.FinishBlockerDeclaration() && game.ResolveCombat(), "Spiked should resolve before either Double Strike hit.");
        Check(blocker.GetCurrentHealth() == 5, "A Double Strike attacker killed by Spiked should deal no combat damage.");
    }

    private static void CombatDoubleStrikeVsDoubleStrikeSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword(Keywords.DoubleStrike.name, 1) && attacker.addKeyword(Keywords.Venomous.name, 1) && blocker.addKeyword(Keywords.DoubleStrike.name, 1) && blocker.addKeyword(Keywords.Venomous.name, 1) && attacker.ModifyCurrentAttack(2) && blocker.ModifyCurrentAttack(2), "Both combatants should have Double Strike, Venomous and 5 ATK.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) && game.DeclareBlocker(defenderPlayer, attacker, blocker), "The Double Strike versus Double Strike combat should be declared.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "The Double Strike versus Double Strike combat should resolve.");
        Check(attacker.GetCurrentHealth() == 2 && blocker.GetCurrentHealth() == 2, "Both Double Strike combatants should deal first hits simultaneously, then surviving second hits.");
        Check(attacker.removeCounter("poison", 1) && attacker.hasCounter("poison") && attacker.removeCounter("poison", 1) && !attacker.hasCounter("poison"), "The Double Strike blocker should trigger twice.");
        Check(blocker.removeCounter("poison", 1) && blocker.hasCounter("poison") && blocker.removeCounter("poison", 1) && !blocker.hasCounter("poison"), "The Double Strike attacker should trigger twice.");
    }

    private static void CombatDoubleStrikeThickHideSmoke()
    {
        var targetGame = CreateCombatGame(out var targetPlayer, out var targetDefender, out var targetAttacker, out var thickHideBlocker);
        Check(targetAttacker.addKeyword(Keywords.DoubleStrike.name, 1) && targetAttacker.addKeyword(Keywords.Venomous.name, 1) && thickHideBlocker.addKeyword(Keywords.ThickHide.name, 1) && targetAttacker.ModifyCurrentAttack(2), "The Double Strike attacker should be Venomous and the blocker should have Thick Hide.");
        Check(targetGame.DeclareAttackers(targetPlayer, new List<CardInstance> { targetAttacker }) && targetGame.DeclareBlocker(targetDefender, targetAttacker, thickHideBlocker), "The Thick Hide target combat should be declared.");
        Check(targetGame.FinishBlockerDeclaration() && targetGame.ResolveCombat(), "The Thick Hide target combat should resolve.");
        Check(!thickHideBlocker.hasCounter("poison"), "Thick Hide should suppress damage-triggered abilities separately for both hits.");

        var sourceGame = CreateCombatGame(out var sourcePlayer, out var sourceDefender, out var thickHideAttacker, out var normalBlocker);
        Check(thickHideAttacker.addKeyword(Keywords.DoubleStrike.name, 1) && thickHideAttacker.addKeyword(Keywords.Venomous.name, 1) && thickHideAttacker.addKeyword(Keywords.ThickHide.name, 1) && thickHideAttacker.ModifyCurrentAttack(2), "The Double Strike attacker should have Thick Hide and Venomous.");
        Check(sourceGame.DeclareAttackers(sourcePlayer, new List<CardInstance> { thickHideAttacker }) && sourceGame.DeclareBlocker(sourceDefender, thickHideAttacker, normalBlocker), "The Thick Hide source combat should be declared.");
        Check(sourceGame.FinishBlockerDeclaration() && sourceGame.ResolveCombat(), "The Thick Hide source combat should resolve.");
        Check(normalBlocker.removeCounter("poison", 1) && normalBlocker.hasCounter("poison") && normalBlocker.removeCounter("poison", 1) && !normalBlocker.hasCounter("poison"), "Thick Hide should not suppress the source's Venomous ability for either hit.");
    }

    private static void CombatTappedBlockerSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.tapCard(), "The blocker should be tapped for this rejection case.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The attacker should be declared.");
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "A tapped blocker should not block.");
    }

    private static void CombatApexBlockingSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(attacker.addKeyword("apex", 1) && blocker.ModifyCurrentSize(-1), "The attacker should be Apex and the blocker should be smaller.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Apex attacker should be declared.");
        Check(!game.DeclareBlocker(defenderPlayer, attacker, blocker), "A smaller dinosaur should not block Apex.");
    }

    private static void FearsomeMultiBlockerDamageSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var firstBlocker);
        Check(attacker.addKeyword("fearsome", 1) && attacker.ModifyCurrentAttack(7), "The Fearsome attacker should have 10 ATK.");

        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        var secondBlocker = defenderPlayer.hand.Peek();
        Check(defenderPlayer.addBiomass(10) && game.PlayCard(defenderPlayer, secondBlocker, BiomeType.Tundra), "The second blocker should enter play.");
        Check(secondBlocker.untapCard(), "The second blocker should be untapped before the focused combat.");
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        AdvanceToCombat(game);

        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "The Fearsome attacker should be declared.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, firstBlocker), "The first blocker should be declared in order.");
        Check(game.DeclareBlocker(defenderPlayer, attacker, secondBlocker), "The second blocker should be declared in order.");
        Check(game.FinishBlockerDeclaration() && game.ResolveCombat(), "Fearsome multi-blocker combat should resolve.");

        Check(firstBlocker.GetCurrentZoneName() == "tarpits", "The first blocker should receive enough assigned ATK to be defeated.");
        Check(secondBlocker.GetCurrentHealth() == 4, "The second blocker should receive only the remaining assigned ATK.");
        Check(attacker.GetCurrentHealth() == 3, "The attacker should receive both blockers' combat damage.");
    }

    private static void CombatRulesBoundarySmoke()
    {
        var game = CreateCombatGame(out _, out _, out var attacker, out _);
        Check(game.GetCurrentPhase == GameInstance.GamePhases.Combat && !attacker.IsTapped(), "A next-turn attacker should be untapped in Combat.");
        var entryGame = NewStartedGame(out var entryPlayer, out _); AdvanceToMain(entryGame); var entry = entryPlayer.hand.Peek();
        Check(entryPlayer.addBiomass(10) && entryGame.PlayCard(entryPlayer, entry, BiomeType.Tundra) && entry.IsTapped(), "Non-Haste cards should enter tapped.");
        AdvanceToCombat(entryGame);
        Check(!entryGame.DeclareAttackers(entryPlayer, new List<CardInstance> { entry }), "Non-Haste cards should not attack on entry turn.");
    }

    private static bool AdvanceToCombatAndDeclare(GameInstance game, PlayerState player, CardInstance card)
    {
        AdvanceToCombat(game);
        return game.DeclareAttackers(player, new List<CardInstance> { card });
    }
}
