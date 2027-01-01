# Match summary: Carnivore Rush vs Herd Guard

Played locally on December 27, 2026 through `PlayAgents.sh`, using the validated 60-card decks in `sample-decks/`. Two independent agent-authored Python policies read the engine's structured observations and submitted actions. They ran as separate processes; the C# engine judged every action. The policies and action logs are temporary files under `/tmp/dinotcg-*` and are not a durable replay.

## Result

| Run | Result | What happened |
| --- | --- | --- |
| First | Carnivore Rush won, turn 11 | Rush added a dinosaur on each of its first six turns. Herd Guard played four dinosaurs and made repeated rejected block attempts. |
| Instrumented run | Interrupted, turn 15 | Rush's policy repeatedly submitted an illegal empty attacker declaration. This was an agent policy failure, not a game result. |
| Corrected run | Carnivore Rush won, turn 29 | Just before the last combat, Rush had 6 HP and Herd Guard had 3 HP. The engine returned `playerOneWon` after Rush resolved combat. |

The corrected run had **zero rejected Rush actions** and **three rejected Herd Guard block attempts**. It is one matchup with different random draws, not a controlled balance study.

## Carnivore Rush perspective

Rush won by getting attackers onto the board early and keeping damage flowing. **Dimorphodon** entered on turn 3 and appeared in every later Rush attacker declaration. **Rhamphorhynchus** entered on turn 5 and likewise attacked repeatedly from turn 7 onward. Their steady attacks mattered more in this run than one large finishing play.

**Smilodon** was played on turn 5, and **Velociraptor** plus two **Guanlong** entered later. They added threats, but the log does not isolate their damage well enough to rank them against Dimorphodon and Rhamphorhynchus. Rush made no successful blocks, played no support cards, and generally put its dinosaurs in Plains. Those choices left its deck's Instant tricks and alternate-lane plan untested.

The second, interrupted run showed a real policy weakness: the agent could stall when an attack was required. The corrected policy handled that case. It should still learn to use support cards and react to the opponent's board rather than treating every Main phase as a dinosaur play.

## Herd Guard perspective

Herd Guard survived to turn 29 in the corrected run and pushed Rush from 40 to 6 HP before the last combat. **Sinoceratops** was its main visible attacker: after entering on turn 6, it appeared in attacker declarations from turn 8 through turn 28. **Hypsilophodon** attacked once early. **Protoceratops, Parasaurolophus, Chasmosaurus, Nodosaurus,** and **Pachyrhinosaurus** entered play, but the policy did not turn their defensive bodies into successful blocks.

The three recorded block declarations in the corrected run were rejected. Herd Guard then finished blocker declaration without a legal block. Its large DEF board therefore never demonstrated the protection the deck was built to provide. The first run had the same problem more often. Herd Guard also played no support cards. Calling any of its defensive dinosaurs weak from these games would confuse an agent limitation with card performance.

## Card value and balance notes

- **Performed in this match:** Dimorphodon and Rhamphorhynchus supplied recurring Rush attacks; Sinoceratops supplied recurring Herd Guard attacks.
- **Played but hard to judge:** Smilodon, Velociraptor, Guanlong, and Herd Guard's other dinosaurs. They occupied the board, but this log does not attribute enough damage or prevented damage to them individually.
- **Unproven here:** Every Instant, Adaptation, and Phenomenon in both decks. The policies never played one. Herd Guard's high DEF cards also went untested as blockers.
- **Balance hypothesis:** Cheap, repeatable pressure was strong against a policy that did not block. The corrected game was close enough that a single effective block or response could plausibly have changed the result. This is a reason to improve the agents and run more games, not to change card stats yet.

## Practical next playtest

Give Herd Guard a legal-blocking policy, give both policies basic Instant and Adaptation use, then run several games with seats swapped. Record per-card damage dealt, damage prevented, and cards stranded in hand. That would provide evidence for card balance that these three runs cannot.

# Second real gameplay test: live agent players

## Result

**Carnivore Rush won on turn 16.** Both players started at 40 health. Carnivore finished at 28 health; Herd Guard was at 4 health before the final combat. On turn 16, Carnivore migrated **Smilodon 19** and **Deinonychus 27** from Jungle/Plains into an empty Scorched Earth and attacked with them and with **Dimorphodon 10** in Tundra. Herd Guard blocked Dimorphodon with Reach **Plateosaurus 71**, but had no dinosaur in Scorched Earth, so Smilodon and Deinonychus dealt 6 unblocked damage. The engine returned `playerOneWon`.

Herd Guard health: 40 → 37 (T4) → 34 (T6) → 28 (T8) → 21 (T10) → 14 (T12) → 4 (T14) → eliminated (T16). Carnivore health: 40 → 39 (T5) → 38 (T7) → 34 (T9) → 31 (T11) → 28 (T13).

The engine rejected one Carnivore attacker declaration because it omitted Frenzied Dimorphodon, which was able to attack; Carnivore corrected it immediately. Herd Guard made three legal block declarations. One proposed block with Hypsilophodon against the flying Dimorphodon was caught before submission because Hypsilophodon lacked Reach or Flying.

## Changes from the first gameplay test

No engine rules, card data, or decklists changed between the tests. The player method did: the first test used two agent-authored Python policy scripts; this test used two separate live players that each received only their current observation and returned one action at a time. The engine judged every action.

That changed what the game exercised. Herd Guard successfully blocked three times, played an Adaptation, and repeatedly migrated blockers to cover lanes. Carnivore migrated attackers to switch lanes and used Grappler twice. Puncture, Reach against Flying, Herd DEF stacking, DEF reducing combat damage, adaptation upkeep healing, Frenzied mandatory attacks, and migration as a tactical reposition all affected the result. Neither player played an Instant, a Phenomenon, or a response-window card beyond passing priority, so those remain largely untested.

## Carnivore Rush perspective

Carnivore won by keeping pressure on and then switching to the empty lane. **Dimorphodon** entered on turn 4 and attacked on turns 4, 6, 8, 10, 12, and 14 for 12 player damage. **Rhamphorhynchus** added 4 damage from turn 4 onward. The two **Guanlong** contributed 8 damage, and the first **Smilodon** added 3 player damage on turn 8 before trading into Plateosaurus on turn 12. **Kaprosuchus** entered on turn 10, attacked immediately for 3, attacked again for 3 on turn 12, and used Grappler on **Protoceratops** on turns 12 and 14 to tap it out of blocking. The second **Smilodon** and **Deinonychus** closed the game with 6 unblocked damage on turn 16.

Carnivore never blocked and played no Instants or Adaptations. Support cards such as Scent on the Wind were spent as face-down Biomass instead. **Archaeopteryx** was drawn on the final turn and never played. The winning plan was straightforward: attack every turn, use Grappler to remove a key blocker, then migrate into the lane Herd Guard had left open. That worked, but the deck still has untested defensive and Instant play.

## Herd Guard perspective

Herd Guard redrew its opening hand, put Woolly Mammoth on the bottom, and built around a Herd cluster. **Sinoceratops** supplied almost all of its offense: 9 damage across unblocked attacks on turns 9, 11, and 13, with Protoceratops adding 3 earlier. It also finally turned its defensive board into real blocks. On turn 12, **Plateosaurus** blocked **Smilodon 18**, killed it, and survived at 2 HP after taking 3 Puncture damage; **Rapid Cell Division** healed it back to 4 HP at the turn 15 Upkeep. On turn 14, **Pachyrhinosaurus** blocked **Kaprosuchus** and took no damage through its Herd-boosted DEF, while dealing 1 back. On turn 16, Plateosaurus used Reach to block the flying Dimorphodon.

The losing decision was the turn 15 defensive migration. With 6 Biomass and Herd Guard at 4 health, it moved Plateosaurus, Protoceratops, and Hypsilophodon to Tundra; Nodosaurus and Sinoceratops to Jungle/Plains; and left Pachyrhinosaurus in Wetlands. That spent 5 Biomass, left no defender in Scorched Earth, broke the single large Herd cluster into smaller ones, and stranded **Edmontosaurus** in hand at cost 6. The resulting wall had an answer for every lane Carnivore had used so far, but Carnivore moved Smilodon and Deinonychus into the empty Scorched Earth lane and won.

Herd Guard used only one Adaptation and no Instants or Phenomena. **Nodosaurus** never blocked, **Hypsilophodon** never attacked or blocked, and Edmontosaurus never entered play. The deck's late-game plan therefore went untested; its turn 15 play was expensive but was the first time a Herd Guard line covered multiple lanes at once.

## Card value and balance notes

- **Dimorphodon** was the most efficient card in the match: 12 player damage for 2 Biomass across six attacks. Its 1 HP and Frenzied drawback made it predictable, and Reach eventually answered it, but it defined the early clock. Worth watching in future games.
- **Smilodon** was the best Puncture value for Carnivore. For 2 Biomass each, the two copies produced 9 player damage plus 3 Puncture damage to Plateosaurus. The second copy helped finish the game from an empty lane. Its 2 HP makes it fragile, but 3 ATK plus Puncture at cost 2 looks strong next to the 3-cost Deinonychus, which has the same ATK and Puncture plus a conditional Pack Animal ability and one more HP. This is a balance question to test, not a confirmed problem.
- **Kaprosuchus** was a high-impact four-cost card: 6 player damage, immediate Haste pressure, and two Grappler taps that disabled Protoceratops on key attack turns. Grappler is especially effective against small Herd bodies, and simple DEF stacking does not stop the tap.
- **Deinonychus** delivered the final 3 damage in Scorched Earth. Its Pack Animal ability did nothing here because no other Raptors were in its biome; its value came from Puncture and lane flexibility.
- **Guanlong** and **Rhamphorhynchus** did their jobs as cheap bodies: 8 and 4 player damage respectively. Their special abilities went unused.
- **Sinoceratops** was Herd Guard's clear offensive standout: 9 unblocked damage, 4 HP, Herd, and Puncture for 3 Biomass. Its migration bonus increased it to 4 ATK on turn 15, though it did not attack that turn.
- **Plateosaurus** was Herd Guard's defensive standout. Reach blocked the lone flying threat, its 2 ATK killed a 2 HP Smilodon, and Rapid Cell Division restored 2 HP after a bad Puncture trade. Its printed 0 DEF means it needs Herd support, but Reach gave it a role no other Herd Guard card in play could fill.
- **Pachyrhinosaurus** showed the upside of Herd DEF: it absorbed a Kaprosuchus attack without damage. Its 2 ATK gives little counterpressure, and its Tundra/Ice Age attack bonus was not tested.
- **Rapid Cell Division** healed 2 HP at Upkeep for 2 Biomass. It kept Plateosaurus relevant, though its delayed effect is slow in a 16-turn game.
- **Protoceratops** was a cheap early attacker and Herd enabler, but its Size 3 made it a Grappler target twice. Its experience supports the hypothesis that Herd bodies need enough size or protection against tap effects.
- **Hypsilophodon** and **Nodosaurus** had little impact. Hypsilophodon was mostly a cheap Herd body, and Nodosaurus spent the game migrating instead of blocking. That may be a player choice rather than a card verdict.
- **Edmontosaurus** and **Archaeopteryx** were stranded in hand and cannot be judged.
- **Unproven here:** every Instant and Phenomenon, plus most Adaptations. Both players spent many support cards as face-down Biomass. Herd Guard's slow top end, Carnivore's response tricks, and the phenomenon system still need dedicated games.

## Balance opinion

In this one match, Carnivore Rush's cheap Haste, Flying, and Puncture pressure was ahead of Herd Guard's slower DEF-and-migration defense. Puncture reduced the value of Herd's large DEF totals, Grappler converted a Herd body into a non-blocker, and the threat of Flying forced Herd Guard to keep Reach available. Herd Guard answered those problems on the board, but the 5-Biomass migration turn left one lane open and stranded its six-cost finisher. That looks like a real tension in the Herd plan, though it may also be a consequence of playing from 4 health after losing the early race.

The main candidates to watch are Dimorphodon's early damage rate, Smilodon versus Deinonychus at their respective costs, and whether Grappler plus Puncture make Herd's small-body DEF stacking too fragile. None of these warrants a stat change from a single game. The matchup still needs swapped seats, several games, and measured damage dealt, damage prevented, and cards stranded.

# Herd Guard vs Poison Attrition: live agent test

## Result

**Poison Attrition (`playerTwo`) won on turn 17.** Poison finished at **2 health**; Herd Guard was eliminated. Both players kept their opening hands and played the validated 60-card `sample-decks/` lists (`herd-guard.json` and `poison-attrition.json`) through the C# engine. Both live agents submitted only actions the engine accepted.

Herd Guard health: 40 → 39 (T3) → 37 (T5) → 34 (T7) → 30 (T9) → 26 (T11) → 18 (T13) → 10 (T15) → eliminated (T17). Poison Attrition health: 40 → 39 (T6) → 36 (T8) → 32 (T10) → 25 (T12) → 13 (T14) → 2 (T16).

The final combat was exact. On turn 17, Herd Guard had 10 health but every Herd dinosaur was tapped. Poison attacked with Compsognathus 106 (1), Compsognathus 107 (1), Gorgonops 100 (4), Armadillosuchus 70 (2), and Troodon 108 (2) for 10 unblocked damage. The engine returned `playerTwoWon`.

The decisive turn was 15. Poison, at 13 health against Herd Guard's 18, attacked with Gorgonops 100, Armadillosuchus 70, and both Compsognathuses for 8, leaving Pulmonoscorpius 94 and 97 untapped as blockers. Herd Guard dropped to 10. On turn 16, Herd Guard played Camarasaurus 38 and Dryosaurus 4 and attacked with all seven of its untapped dinosaurs for 23 raw damage: Hypsilophodon 2 (1), Plateosaurus 12 (2), Nodosaurus 28 (1), Chasmosaurus 24 (2), Protoceratops 7 (1), Shantungosaurus 47 (5), and Woolly Mammoth 49 (11). Poison blocked Mammoth with Pulmonoscorpius 94, which died, and Nodosaurus with Pulmonoscorpius 97. The remaining 11 damage took Poison to 2. Herd Guard had no untapped blockers left for turn 17.

Earlier, Poison played **Toxic Spores 103** on turn 9, placing one Poison Counter on each of its four attackers, then **Primal Instinct 115** on turn 11. Primal Instinct put Gorgonops 100 into hand, Rapid Cell Division 63 face-down into Biomass, and Kentrosaurus 111 into Tarpits. Gorgonops entered on turn 11 and dealt 12 player damage across turns 13, 15, and 17. Poison's Tarpits reached four cards by turn 17, but no Tarpits recursion was used.

## Changes from the previous gameplay test

This was the first live test of **Poison Attrition** against **Herd Guard**, replacing the Carnivore Rush opponent. It exercised parts of the rules the Carnivore test did not:

- Instants were played for the first time in a live test: Toxic Spores and Primal Instinct both resolved.
- Poison made two legal blocks, and those blocks decided the game. Herd Guard made no block declaration at all.
- Blocking decided the game: Pulmonoscorpius 94 died blocking Woolly Mammoth and was the only blocker lost; Pulmonoscorpius 97 stopped 1-ATK Nodosaurus.
- Poison's Tarpits, Gorge, Corrosive Spit, Camo/Prowler, Dilophosaurus, and most Adaptations were still not exercised. Herd Guard again spent its Adaptations and Primal Instinct as face-down Biomass and never used Reach or its defensive keywords.

## Poison Attrition perspective

Poison won with a cheap early clock and a correctly timed defensive turn. **Compsognathus 106** entered on turn 1 and attacked on every later Poison turn for 8 player damage; **Compsognathus 107** entered on turn 3 and added 7 more. Two 1-Biomass bodies produced 15 points of damage. Herd Guard never blocked them, so this result overstates their value against a blocking opponent.

**Pulmonoscorpius 94 and 97** were the tactical MVPs. For 2 Biomass each they added 7 player damage across turns 7–13, then held back on turn 15 and blocked on turn 16. Pulmonoscorpius 94 absorbed Woolly Mammoth's 11-point attack and died; Pulmonoscorpius 97 blocked Nodosaurus and survived. Their `-1 ATK` trigger did not produce a visible change in Herd Guard's damage totals in this log.

**Gorgonops 100** was the best expensive threat: found by Primal Instinct, it dealt 4 damage on each of turns 13, 15, and 17, for 12 total. Its Gorge ability never triggered because it killed no enemy dinosaur. **Armadillosuchus 70** added 4 damage and a 4-HP body; its Scavenge DEF bonus never triggered because it was never damaged. **Troodon 108** entered on turn 15 and supplied the final 2 damage; Camo, Corrosive Spit, and Prowler were not used.

**Toxic Spores 103** placed four Poison Counters but killed nothing; none of those dinosaurs reached three counters, one (Pulmonoscorpius 94) later died in combat, and the other three survived with the counter still on them. The card had no direct effect on the result, though it created a future threat Herd Guard had to respect. **Primal Instinct 115** was much more immediately valuable: for 3 Biomass it found Gorgonops, added a face-down Biomass card, and stocked Tarpits. **Dilophosaurus 118** was still in hand at the end and never entered play; The Great Oasis 84, Rapid Cell Division 63, and several cheap Poison dinos were spent as Biomass. The winner was decided mainly by Compsognathus pressure, Gorgonops damage, and the two Pulmonoscorpius blocks.

## Herd Guard perspective

Herd Guard produced plenty of damage — 38 total — and still lost because it never blocked and its all-out turn 16 attack could not finish through two unexpected blockers.

The cheap Herd core was efficient. **Hypsilophodon 2** attacked on turns 6, 8, 10, 12, 14, and 16 for 6 damage at 1 Biomass. **Plateosaurus 12** added 10 damage over five attacks, and **Protoceratops 7** added 3 over three. **Chasmosaurus 24** added 6 damage over three attacks, and **Nodosaurus 28** added 4 over four attacks; Nodosaurus's 1 ATK made it a weak attacker for 4 Biomass, and its turn 16 attack was absorbed by Pulmonoscorpius 97.

The expensive top end was less impressive in practice. **Shantungosaurus 47** dealt 5 damage on turns 14 and 16 (10 total); its Intimidate on turn 12 made Gorgonops 100 unable to block through turn 13, but that never changed a block. **Woolly Mammoth 49** reached 11 ATK from the eight other Herbivores/Endotherms in play, yet its only attack was completely absorbed by a 2-Biomass blocker on turn 16. It killed Pulmonoscorpius 94 with Puncture but dealt no player damage. **Camarasaurus 38** and **Dryosaurus 4** entered on the final Herd turn, tapped, and never attacked or blocked.

Herd Guard played no Instants, Adaptations, or Phenomena; Osteoderm Armor 55 and Primal Instinct 54 were spent as face-down Biomass, along with Dryosaurus 6, Edmontosaurus 46, Pachyrhinosaurus 37, and Plateosaurus 14. It declared zero blockers in the entire game, so its high-DEF board, Reach, Thick Hide, and Chasmosaurus's anti-Fearsome/Stampede text all went untested. With 10 health on turn 16, keeping even one attacker back as a blocker would have given Poison a harder final combat; instead it committed all seven attackers, left itself tapped out, and died to exact lethal.

## Card value and balance notes

- **Compsognathus** was the standout cheap clock: 15 player damage from two copies costing 1 Biomass each. Its 1 HP never mattered because Herd Guard did not block. Re-test against a blocking opponent before treating this as a balance signal.
- **Pulmonoscorpius** looked strong for 2 Biomass: 7 player damage, two relevant blocks, and the threat of Poison Counters. It won the game by turning two 2-cost bodies into 12 prevented damage on turn 16. Its `-1 ATK` trigger needs targeted testing; it did not visibly alter this match.
- **Gorgonops** delivered 12 damage for 4 Biomass and was the best Primal Instinct hit. Its Gorge recursion remains untested.
- **Primal Instinct** was high-impact card selection: 3 Biomass turned into a 4-cost Gorgonops, an extra Biomass card, and a Tarpits card. This is the clearest support standout of the match.
- **Toxic Spores** had no direct payoff here: four counters, zero poison kills. It needs more support or a longer game to justify 3 Biomass.
- **Woolly Mammoth** reached 11 ATK but dealt 0 player damage because one cheap blocker absorbed the entire attack. Without evasion or trample-style excess damage, its huge attack is fragile; watch this interaction before changing stats.
- **Nodosaurus** was a 1-ATK body for 4 Biomass here; its Feeder and defensive value were not used. The card's value likely depends on a policy that blocks or taps it for Biomass.
- **Hypsilophodon, Protoceratops, Plateosaurus, and Chasmosaurus** gave Herd Guard a functional cheap curve; their damage contribution was real, but their defensive abilities remain untested.
- **Shantungosaurus** dealt 10 damage over two attacks but was slow; Intimidate did not affect a block in this game.
- **Dilophosaurus, Camarasaurus, Dryosaurus, Gorge, Corrosive Spit, Tarpits recursion, Osteoderm Armor, The Great Oasis, and every Phenomenon** remain largely or wholly unproven from this match.

## Balance opinion

Poison Attrition won a close 17-turn game at 2 health, but the result was driven by Herd Guard's policy choices as much as the decks. Herd Guard never blocked, spent every support card as Biomass, and left no defenders on turn 16; Poison's turn-15 decision to hold two Pulmonoscorpius back as blockers was the best tactical play of the match. The cheap Compsognathus pair and the 11-ATK Mammoth both look stronger on paper than they were in context: the Compsognathuses were unopposed, while the Mammoth was fully absorbed by one blocker.

The clearest design questions are whether Primal Instinct's 3-Biomass selection is too efficient, whether Toxic Spores needs more Poison support to matter, and whether Woolly Mammoth needs evasion or trample-style excess damage to justify its cost. None of these justifies a card change from one game. Next playtests should swap seats, give both policies explicit legal-blocking and Instant/Adaptation instructions, and log per-card damage dealt, damage prevented, and cards stranded in hand.

# Wetlands Tide vs Herd Guard: live agent test

## Result

**Wetlands Tide (`playerOne`) won on turn 11.** Wetlands finished at **33 health**; Herd Guard was eliminated. Both players kept their opening hands and played the validated 60-card `sample-decks/` lists (`wetlands-tide.json` and `herd-guard.json`) through the C# engine. All strategic choices came from the two live agents; malformed payloads (missing `placeBiomass` card instance, biome casing, Phenomenon action type) were normalized before submission, and every action the engine received was accepted.

Herd Guard health: 40 → 36 (T5) → 29 (T7) → 15 (T9) → eliminated (T11). Wetlands Tide health: 40 → 38 (T8) → 33 (T10).

The final combat was exact. On turn 11, Herd Guard had 15 health and no available blockers; both of its dinosaurs were tapped in plains. Wetlands attacked from Wetlands with Castoroides 28 (2), Ichthyosaurus 22 (2), Xiphactinus 23 (4), Beelzubufo 17 (2), Xiphactinus 24 (4), and Ichthyosaurus 20 (2) for 16 unblocked damage. The engine returned `{"outcome":"playerOneWon","detail":null}`. **Every attack in the game was unblocked.**

Wetlands Tide used every card it saw — seven cards kept plus five draws. It played eight dinosaurs and placed four cards face-down as Biomass: Coelacanth 4 (T1), Osteoderm Armor 59 (T3), Castoroides 29 (T5), and Scent on the Wind 58 (T7). Its curve was Coelacanth 1 (T1), Castoroides 28 (T3), Ichthyosaurus 22 and Trilobite 7 (T5), Xiphactinus 23 and Beelzubufo 17 (T7), Xiphactinus 24 (T9), and Ichthyosaurus 20 (T11).

Herd Guard did not play a dinosaur until turn 6. It placed Sinoceratops 76 (T2), Plateosaurus 74 (T4), Chasmosaurus 85 (T6), and Maiasaura 102 (T10) as Biomass; its only plays were Tenontosaurus 80 on turn 6, Sinoceratops 77 on turn 8, and Overgrowth 111 on turn 10. It attacked only on turns 8 and 10, for 2 and 5 damage. Five cards were stranded in hand at the end: Edmontosaurus 104, Chasmosaurus 84, Plateosaurus 71, Nodosaurus 88, and Maiasaura 101.

## Changes from the previous gameplay test

This was the first live test of **Wetlands Tide**, and the first live resolution of a **Phenomenon** (Overgrowth 111). It exercised Feeder (Coelacanth), Haste (Xiphactinus and Ichthyosaurus), Pack Animal (paired Xiphactinus), and the separation between aquatic and land lanes.

Herd Guard was given explicit defensive instructions after its no-block loss to Poison Attrition. In this match it made the reasonable structural adjustment: it developed and attacked in plains rather than throwing its dinosaurs into Wetlands. Blocking still never happened. Non-Aquatic blockers cannot legally block Aquatic attackers in Wetlands, so all of Herd Guard's dinosaurs could not stop Wetlands' attackers; Wetlands' Aquatic dinosaurs could not follow Herd Guard into plains without permission, and Wetlands had no land dinosaurs there to block. The matchup became two unblocked races rather than a true combat test. Herd Guard also used Overgrowth as a Phenomenon rather than Biomass for the first time.

## Wetlands Tide perspective

**Coelacanth 1** was the engine of the deck. For 1 Biomass it produced 1 extra Biomass on each of Wetlands' turns 3, 5, 7, 9, and 11 — five extra Biomass across the game. It never attacked or blocked, and its 0 ATK meant it was not an attacker, but that extra resource let Wetlands both place Biomass and deploy a threat on turns 3, 5, and 7. The deck's 12 cards produced eight dinosaurs and four Biomass cards with no stranded cards.

**Xiphactinus 23 and 24** were the offensive standouts. For 3 Biomass each they entered with Haste and attacked immediately. Xiphactinus 23 dealt 3 on turn 7, then 4 on turns 9 and 11; Xiphactinus 24 dealt 4 on turns 9 and 11. While paired, both showed 4 ATK instead of their printed 3, consistent with Pack Animal. Together they dealt 19 of Wetlands' 41 total damage. Haste meant neither entry turn was wasted.

**Castoroides 28** and **Ichthyosaurus 22** each dealt 8 damage over four attacks (turns 5, 7, 9, 11). Both were 3-Biomass 2/4 bodies that attacked every turn after entering; Castoroides' Crush and Ichthyosaurus's Wetlands blocker debuff never mattered because Herd Guard never occupied Wetlands and nobody blocked. Castoroides 29, the second copy, was spent as Biomass.

**Beelzubufo 17** entered tapped on turn 7, then dealt 4 damage over turns 9 and 11 for 2 Biomass; Amphibious and Gorge never triggered. **Ichthyosaurus 20** was the turn-11 draw: with 14 power already on board and Herd Guard at 15, its Haste 2 damage turned a 14-damage attack into exact lethal. **Trilobite 7** was played on turn 5 for 1 Biomass and contributed nothing — it never attacked, never blocked, and its pay-1 +1 DEF trigger was never used. **Osteoderm Armor 59** and **Scent on the Wind 58** were spent as Biomass, and no Instant, Adaptation, activated ability, or migration was used.

## Herd Guard perspective

Herd Guard's curve was too slow to contest the game. Its cheapest cards cost 3, and with one Biomass card placed per turn it could not make its first play until turn 6. It reached only 7 total damage (Tenontosaurus 80 for 2 on turns 8 and 10; Sinoceratops 77 for 3 on turn 10) while Wetlands dealt 41.

**Tenontosaurus 80** was a sturdy 3-Biomass 2/5 body that attacked twice for 4 total; its tap-to-grant-+1-DEF support ability never triggered because no Herd dinosaur blocked. **Sinoceratops 77** entered on turn 8 and attacked once for 3; its migration ATK bonus and Puncture did not affect the game. Both were tapped after attacking on turn 10, leaving no blockers for turn 11 — though non-Aquatic Herd dinosaurs could not legally block Wetlands' Aquatic attackers in Wetlands anyway.

**Overgrowth 111** was played on turn 10 for 4 Biomass after placing Maiasaura 102 to reach the cost. Its condition was satisfied (Herd Guard controlled Tenontosaurus in plains), but Herd Guard never received another turn, so the extra-Biomass effect produced no visible benefit. It also consumed the turn's entire mana for no immediate board impact while Wetlands already had 14 power on board. A cost-4 dinosaur instead would also have entered tapped and could not have blocked, so Overgrowth was not the sole reason Herd Guard lost — the game was already decided by its slow start.

The expensive top end never arrived in time: Edmontosaurus 104 (cost 6), Chasmosaurus 84 (cost 4), Plateosaurus 71 (cost 3), Nodosaurus 88 (cost 4), and Maiasaura 101 (cost 5) stayed in hand. Nodosaurus's Feeder in particular could not be deployed early enough to accelerate the deck. Herd Guard spent Sinoceratops 76, Plateosaurus 74, Chasmosaurus 85, and Maiasaura 102 as face-down Biomass; its Thick Hide, Reach, Feeder, and Nesting abilities were therefore untested.

## Card value and balance notes

- **Coelacanth** looked excellent as a 1-Biomass Feeder: five extra Biomass over five turns from a card that cost 1. The opponent never had a way to interact with it in Wetlands, so this is a best-case measurement; even so, the tempo swing over Herd Guard's ramp was decisive.
- **Xiphactinus** was the strongest offensive card in the match: 19 damage from two 3-Biomass copies, both attacking on entry thanks to Haste and gaining +1 ATK while paired. Haste is much stronger when the opponent has no legal blockers; test against a deck that can block before treating this as a balance signal.
- **Castoroides** and **Ichthyosaurus** were efficient 3-Biomass 2/4 attackers, 8 damage each. Their keywords never mattered in this matchup.
- **Ichthyosaurus's Haste** mattered on the final turn: a top-decked copy supplied the exact 2 damage needed to go from 14 to 16 against 15 health. Without it, Herd Guard would have survived at 1.
- **Beelzubufo** gave 4 damage for 2 Biomass and was fine; **Trilobite** gave 0 damage for 1 Biomass and never blocked, so it was pure waste in an unblocked race.
- **Tenontosaurus** and **Sinoceratops** were acceptable rates for 3 Biomass but too slow to race; both of their support/combat keywords went untested.
- **Overgrowth** is unproven: it cost 4, had no immediate board impact, and produced no next-turn benefit before the game ended. It needs a test where Herd Guard plays it earlier and has several turns to use the extra Biomass.
- **Herd Guard's ramp package is the main construction question.** Four face-down Biomass cards and no playable card before turn 6 is too slow against a Feeder curve. Nodosaurus's Feeder at 4 cost cannot fix that early game, and Overgrowth at 4 is also late. Either the deck needs cheaper early plays/ramp, or the matchup needs to be tested with a deck that can actually enter Wetlands and block.

## Balance opinion

Wetlands Tide won decisively, but the most important result is structural rather than a single-card problem. The two decks fought in separate lanes: Wetlands stayed in Wetlands, where Herd Guard's non-Aquatic dinosaurs could not legally block; Herd Guard attacked from plains, where Wetlands' Aquatic dinosaurs could not follow and Wetlands had no blockers. Both sides dealt all of their damage unblocked. In that setting, Wetlands' Feeder + cheap curve + Haste/Pack Animal clock simply out-raced Herd Guard's turn-6 first play.

The clearest design questions are (1) whether the current card pool gives non-Aquatic decks enough legal interaction with Aquatic attackers — Herd Guard had no Amphibious dinosaur, and Reach does not bypass the Aquatic blocking restriction; (2) whether Herd Guard needs earlier ramp or cheaper plays so its first deployment is not turn 6; and (3) whether Xiphactinus's Haste plus Pack Animal is too much immediate damage when it cannot be blocked. None of these justifies a card change from one game. Next playtests should run Wetlands Tide against a deck with blocking or Amphibious answers, and Herd Guard against a land-only opponent, while logging per-card damage, damage prevented, and cards stranded in hand.

# Apex Big-Body Ramp vs Herd Guard: live agent test

## Result

**Apex Big-Body Ramp (`playerOne`) won on turn 20.** Apex finished at 4 health; Herd Guard was eliminated by `Tyrannosaurus Rex59` with `Alpha25` attached. Both players kept opening hands and played validated 60-card lists. All strategic choices were made by the live agents, and no card data was changed.

Health timeline:

- Apex: 40 → 37 (T7) → 32 (T9) → 24 (T11) → 20 (T13) → 11 (T17) → 4 (T19).
- Herd Guard: 40 → 38 (T8) → 31 (T10) → 28 (T12) → 19 (T16) → 5 (T18) → eliminated (T20).

Apex made 10 legal blocks and prevented 29 of Herd Guard's 65 attack damage. Every point of Apex's 45 damage was unblocked: Herd Guard never declared a legal blocker. Apex kept `Diplodocus51` and `Plateosaurus43` back on turn 18 instead of attacking with them, blocked two attackers on turn 19, and survived at 4 health for the turn-20 lethal attack.

Three submissions received `Action was rejected`:

1. Herd Guard turn 3: a stale attacker instance id (`100`). The agent sent an empty attacker declaration next; no attack occurred.
2. Apex turn 8: `Titanoboa58` targeting `Chasmosaurus86` with Swallow Whole. The target was Size 5, above Swallow Whole's Size 2 limit. The agent corrected the target to `Simosuchus103`.
3. Apex turn 16: an extra `advancePhase` after the auto-driver had already entered attacker declaration. The agent declared its attackers next.

## Changes from previous gameplay test

- This was the first live test of **Apex Big-Body Ramp**, **Overgrowth**, **Swallow Whole**, **Gigantism**, and **Alpha** in this deck. It was also the first match after the blocker-declaration fix.
- Apex's Size restriction shaped the entire match: `Tyrannosaurus Rex59` (Size 8) and `Titanoboa58` with `Gigantism45` (Size 8) both had Apex. Herd Guard's largest dinosaurs were Size 7 (`Woolly Mammoth99`, `Parasaurolophus92`), so it had no legal blocker for either attacker. Herd Guard's DEF stacking reached 7–9, but none of it could be used against those attacks.
- The two-step blocker flow (`declareBlocker` proposals, then `finishBlockerDeclaration`) worked for Apex's 10 blocks. No Fearsome attacker appeared, so the Fearsome-specific blocking rules were not exercised.
- Both sides fought entirely in **Jungle/Plains**; there were no migrations and no cross-biome play. Reach, Flying, Grappler, and Stampede went untested. No Instants resolved: Apex's `Emergency Composting55` and Herd Guard's `Reinforce117` were placed face down as Biomass.
- Both ramp engines produced 5 extra Biomass. Apex's Overgrowth gave +1 on turns 12, 14, 16, 18, and 20; Herd Guard's Feeder produced 4 extra from `Gallimimus110` and 1 from `Parasaurolophus92`.

## Apex Big-Body Ramp perspective

Apex kept an opening aimed at Titanoboa, T-Rex, Overgrowth, and early blockers, then used face-down cards to reach its top end:

- Turn 2: placed `Emergency Composting55` as Biomass.
- Turn 4: played `Chungkingosaurus36`. It generated four Hatchlings over the game and blocked on turns 7 and 13.
- Turn 6: placed `Acrocanthosaurus15` as Biomass.
- Turn 8: placed `Nigersaurus9`, then played `Titanoboa58` targeting `Simosuchus103` with Swallow Whole. The earlier attempt on `Chasmosaurus86` was rejected because Size 5 exceeds the Size 2 limit.
- Turn 10: placed `Gallimimus17`, played `Overgrowth2`, and attacked with `Chungkingosaurus36`, Hatchlings 121/122, and `Titanoboa58` for 7.
- Turn 12: placed `Nigersaurus10`, played `Plateosaurus43`, attached `Gigantism45` to `Titanoboa58`, and attacked with three Hatchlings for 3.
- Turn 14: played `Diplodocus51`.
- Turn 16: placed `Hatzegopteryx11` as Biomass and played `Tyrannosaurus Rex59`. `Titanoboa58`, `Diplodocus51`, and `Plateosaurus43` attacked for 9.
- Turn 18: attached `Alpha25` to `Tyrannosaurus Rex59` and attacked with T-Rex and Titanoboa for 14. Diplodocus and Plateosaurus stayed back.
- Turn 20: `Tyrannosaurus Rex59` attacked unblocked for 10 and ended the match.

Apex spent seven cards as Biomass: `Emergency Composting55`, `Plateosaurus41`, `Acrocanthosaurus15`, `Nigersaurus9`, `Gallimimus17`, `Nigersaurus10`, and `Hatzegopteryx11`.

Damage by source:

- `Tyrannosaurus Rex59`: 20 player damage (10 on turn 18 with Alpha, 10 on turn 20). It also had Stampede, which never triggered because it was never blocked.
- `Titanoboa58`: 12 player damage (4 each on turns 10, 16, and 18), plus Swallow Whole removed `Simosuchus103`. It blocked `Chasmosaurus86` on turn 13, took 2 damage, and survived at 3 HP after Gigantism.
- Hatchlings 121–124: 6 player damage; all four also blocked on turn 15 and died.
- `Chungkingosaurus36`: 2 player damage; blocked `Beelzubufo107` on turn 7 and died blocking `Sinoceratops78` on turn 13.
- `Diplodocus51`: 3 player damage; blocked `Woolly Mammoth99` on turn 19, took 10 Puncture damage through its 2 DEF, and survived at 1 HP.
- `Plateosaurus43`: 2 player damage; blocked on turn 15 and survived at 2 HP; died blocking `Sinoceratops78` on turn 19.

Apex's defense was the difference in the race. Its blocks prevented 2 damage on turn 7, 5 on turn 13, 9 on turn 15, and 13 on turn 19. It lost `Chungkingosaurus36`, all four Hatchlings, and `Plateosaurus43`; `Titanoboa58` lived at 3 HP and `Diplodocus51` at 1 HP.

`Overgrowth2` cost 4 Biomass and gave no immediate board presence, but produced 5 extra Biomass over turns 12–20. It helped pay for `Tyrannosaurus Rex59` on turn 16 and the Alpha attack on turn 18. The bonus was live on five turns because Apex kept a dinosaur in Plains throughout.

`Gigantism45` turned `Titanoboa58` into a Size 8, 5-HP Apex attacker. That made it unblockable by Herd Guard's Size 7 maximum and let it survive the turn-13 block and a turn-18 attack sequence. `Alpha25` raised T-Rex from 8 to 10 ATK; that extra 2 damage mattered because Herd Guard was at 5 after the turn-18 attack and at 19 before it.

`Swallow Whole` removed `Simosuchus103` on turn 8, though `Simosuchus103` later appeared in Herd Guard's Tarpits. The Size 2 cap made the first target choice invalid, and Herd Guard's larger bodies were not legal targets. Grappler and Keen Eyes on Titanoboa were never used.

At the end, Apex held `Acrocanthosaurus13` (drawn on turn 18) and `Ankylosaurus39` (drawn on turn 20). Its Tarpits held `Chungkingosaurus36` and `Plateosaurus43`.

## Herd Guard perspective

Herd Guard deployed ten dinosaurs and six face-down Biomass cards, with no Instants or Phenomena resolved:

- Turns 1–3: placed `Hypsilophodon61`, played `Simosuchus103`, and placed `Reinforce117`; played `Beelzubufo107` on turn 3.
- Turn 5: placed `Nodosaurus89` and played `Sinoceratops78`.
- Turn 7: placed `Chasmosaurus85`, played `Chasmosaurus86`, and attacked with `Sinoceratops78` and `Beelzubufo107`.
- Turn 9: placed `Nodosaurus88`, played `Pachyrhinosaurus94`, and attacked for 5.
- Turn 11: played `Protoceratops71` and `Gallimimus110`; attacked for 8, including Gallimimus's Haste damage.
- Turn 15: placed `Simosuchus101`, played `Woolly Mammoth99`, and attacked with five attackers for 9; Apex blocked all five.
- Turn 17: played `Parasaurolophus92`, attacked with five non-Woolly dinosaurs for 9, and held `Woolly Mammoth99` back.
- Turn 19: played `Nodosaurus91` and attacked with all seven for 20 raw damage; Apex blocked `Woolly Mammoth99` with `Diplodocus51` and `Sinoceratops78` with `Plateosaurus43`, and Herd Guard dealt 7 to the player.

Herd Guard's damage by source:

- `Sinoceratops78`: 12 player damage (3 each on turns 7, 9, 11, and 17). It was blocked on turns 13, 15, and 19 but survived at 2 HP.
- `Chasmosaurus86`: 8 player damage (2 each on turns 9, 11, 17, and 19).
- `Pachyrhinosaurus94`: 8 player damage (2 each on turns 11, 13, 17, and 19).
- `Gallimimus110`: 4 player damage (Haste attack on turn 11, then 1 each on turns 13, 17, and 19).
- `Protoceratops71`: 3 player damage (1 each on turns 13, 17, and 19).
- `Parasaurolophus92`: 1 player damage on turn 19.
- `Woolly Mammoth99`: 0 player damage. It reached 10 ATK on turn 19, attacked, and was fully absorbed by `Diplodocus51`. Puncture ignored Diplodocus's 2 DEF, but Diplodocus still had 11 HP and survived at 1.
- `Beelzubufo107`: 0 player damage; blocked by `Chungkingosaurus36` on turn 7 and ended in Herd Guard's Tarpits.

Herd Guard's Feeder engine produced 5 extra Biomass: `Gallimimus110` added 1 on turns 13, 15, 17, and 19; `Parasaurolophus92` added 1 on turn 19. That helped fund `Woolly Mammoth99` on turn 15 and the seven-attacker turn 19. The late `Nodosaurus91` entered tapped and never produced or attacked.

Herd Guard's Herd stack reached DEF 7–9 across the board: `Sinoceratops78` 7, `Chasmosaurus86` 8, `Pachyrhinosaurus94` 8, `Protoceratops71` 7, `Woolly Mammoth99` 8, `Parasaurolophus92` 8, and `Nodosaurus91` 9. None of that DEF mattered against T-Rex or Titanoboa because Herd Guard never had a legal blocker for either Size 8 Apex attacker. Holding `Woolly Mammoth99` back on turn 17 did keep Apex from adding `Diplodocus51` and `Plateosaurus43` to the turn-18 attack, because Woolly could still block those non-Apex attackers; it could not stop T-Rex or Titanoboa.

Herd Guard used all 16 cards it saw: 10 dinosaurs entered play, 6 cards became Biomass, and its hand was empty at the end. Its removal singletons were not among those 16 cards, so the Apex Size 8 attackers were never challenged by Starvation or another removal effect.

## Card value and balance notes

- **Tyrannosaurus Rex + Alpha** was the finisher: 20 unblocked player damage over two attacks, with 10 ATK after Alpha. At Size 8 it could not be blocked by any Herd Guard dinosaur. The combination is powerful but required an 8-Biomass dinosaur plus a follow-up Alpha and a turn to untap; Apex had to survive to turn 16 to deploy it.
- **Titanoboa + Gigantism** was excellent: 12 player damage, Swallow Whole removed a blocker, and Size 8 made it unblockable while Gigantism's +2 HP let it survive a block. Its printed 0 DEF did not matter because Herd Guard never attacked into it. Swallow Whole is narrow (Size 2 or less), and its Grappler/Keen Eyes text remains untested.
- **Chungkingosaurus** looked very strong for 2 Biomass: four Hatchlings dealt 6 damage and blocked four attackers on turn 15. Nesting gives a lot of value if the parent survives multiple Upkeeps. This is worth watching, though it is one game and Herd Guard had no answer to tokens.
- **Overgrowth** is viable but slow: 4 Biomass for no immediate board and then 5 extra Biomass over five turns. That is comparable to Herd Guard's Feeder output from two bodies, but Overgrowth's payoff arrived in time for T-Rex. It should be tested when Apex is pressured before turn 10.
- **Herd Guard's three-cost core performed well.** `Sinoceratops78` dealt 12 player damage and survived; `Chasmosaurus86` and `Pachyrhinosaurus94` dealt 8 each. `Gallimimus110` contributed 4 damage and 4 extra Biomass. The deck's early curve was functional when it drew those cards.
- **Woolly Mammoth** dealt 0 player damage for the second live game in a row despite reaching 10–11 ATK. A single huge Puncture attack is too easy to absorb with one high-HP blocker, and Puncture did not kill `Diplodocus51` through its 11 HP. The card needs support, test games where it has evasion or a second threat, or an eventual look if the pattern continues.
- **The Apex size gate is the main design question.** Herd Guard's entire defense plan — Herd DEF 7–9 and the largest bodies at Size 7 — was irrelevant to Size 8 Apex attackers. Apex dealt all 45 of its damage unblocked; Herd Guard's only interaction was racing and blocking the eligible non-Apex attackers. Apex won by only 9 net health (4 remaining vs 5 before the final hit), and Apex's 10 blocks prevented 29 damage, so this was not a simple uninteractive blowout. Still, Herd Guard needs either a Size 8 blocker, a way to remove/tap Apex attackers, or acceptance that Apex is meant to be answered by racing and cheap blockers.
- **Blocking mattered again, from Apex's side only.** Apex's 10 blocks — especially the four Hatchlings plus `Plateosaurus43` on turn 15 and `Diplodocus51` absorbing `Woolly Mammoth99` on turn 19 — decided the game. Herd Guard never got to test its high DEF because it never had a legal block.

## Balance opinion

Apex won a close game: it finished at 4 health, Herd Guard was at 5 before the final 10-damage attack, and both sides had clear paths to lethal. Apex's 45 damage came from a spread of sources — T-Rex 20, Titanoboa 12, Hatchlings 6, Diplodocus 3, Plateosaurus 2, Chungkingosaurus 2 — while Herd Guard got 36 damage from its efficient three- and four-cost Herd core. The decisive structural fact was that Herd Guard's largest dinosaurs were Size 7 and Apex's two Size 8 Apex attackers could never be blocked by them. That invalidated Herd Guard's DEF stack and forced it to race; it nearly did, and Apex needed 10 blocks and 29 prevented damage to survive.

The clearest design questions are (1) whether Herd Guard and other decks without Size 8 bodies have enough legal interaction with Size 8 Apex attackers, or whether Apex is intentionally a size-lockout mechanic; (2) whether `Chungkingosaurus` plus reusable Hatchlings is too much board presence for 2 Biomass; and (3) whether `Woolly Mammoth` needs any help given that its huge single attack has now been fully absorbed in two straight live games. None of these justifies a card change from one game. `Overgrowth` and `Swallow Whole` now have live data and look reasonable rather than dominant; `Gigantism` and `Alpha` did exactly what their text promises on Apex bodies.

Next playtests should swap seats or deal fresh hands in Apex vs Herd, give Herd Guard a live removal draw or a Size 8 blocker, and run Apex against a faster deck to see whether it can survive to turn 16. Log per-card player damage, damage prevented, blockers lost, and cards spent as Biomass or stranded in hand. Also test Fearsome, Grappler, Reach, Flying, and Stampede in a game where those rules actually come up.

# Sharknado vs Herd Guard: live agent test

## Result

**Sharknado won on turn 14.** Both players started at 40 health. Sharknado finished at 25 health; Herd Guard was at 7 health before the final 19-damage attack. The engine returned `playerOneWon` after combat.

Health: Sharknado 40 → 37 (T5) → 34 (T7) → 30 (T9) → 25 (T11). Herd Guard 40 → 38 (T4) → 32 (T6) → 26 (T8) → 20 (T10) → 7 (T12) → eliminated (T14).

Herd Guard made one legal block all game: on turn 10, `Beelzubufo106` blocked `Tylosaurus42`, died to the 5 damage, and prevented 5 player damage. On turn 14, Herd Guard's two block attempts — `Nodosaurus89` on `Tylosaurus42` and `Parasaurolophus92` on `Tusoteuthis25` — were rejected because those land dinosaurs could not block Aquatic attackers in Wetlands. Herd Guard then finished blocker declaration with no legal block.

The match began with coordinator-relayed actions. From Herd Guard's turn 9 onward, two dedicated player subagents made the decisions for Herd Guard and Sharknado. The coordinator relayed observations, corrected malformed JSON before submission, and left every judgment to the engine. No Sharknado action was rejected; the engine rejected the two turn-14 Herd Guard block attempts.

## Changes from the previous gameplay test

No engine rules, card data, or decklists changed between the Apex test and this test. Herd Guard kept the same deck; Sharknado replaced Apex Big-Body Ramp as the opposing seat. The live directory was reset to `/tmp/dinotcg-live`, and the two channels were `shark` and `herd`. This was the first game where persistent player subagents handled the remaining decisions. `Starvation` was cast and resolved, and the Wetlands Aquatic blocking restriction decided the final turn.

## Sharknado perspective

Sharknado kept its opening hand and never played a Phenomenon, Adaptation, or response-window Instant. It placed one Biomass card on each of turns 2, 4, 6, 8, and 10, then spent turns 12 and 14 deploying cheap Haste bodies.

- Turn 2: placed `Helicoprion31`; played `Coelacanth1` in Wetlands.
- Turn 4: drew `Tusoteuthis25`; placed `Adrenaline Surge58`; played `Ichthyosaurus20`; attacked unblocked for 2.
- Turn 6: drew `Coelacanth4`; placed it; played `Tusoteuthis25`; attacked with `Ichthyosaurus20` and `Tusoteuthis25` for 6.
- Turn 8: drew `Coelacanth3`; placed `Diplocaulus6`; played `Dunkleosteus35`; attacked with `Ichthyosaurus20` and `Tusoteuthis25` for 6.
- Turn 10: drew `Beelzubufo13`; placed `Coelacanth3` to reach 6 floating Biomass; played `Tylosaurus42`; attacked with `Tylosaurus42`, `Tusoteuthis25`, and `Ichthyosaurus20`. `Beelzubufo106` blocked Tylosaurus; Crush reduced Beelzubufo's ATK from 2 to 0, Tylosaurus killed it without taking damage, and Tusoteuthis plus Ichthyosaurus dealt 6 to the player.
- Turn 12: drew `Ichthyosaurus17`; played it and `Beelzubufo13`; attacked with `Tylosaurus42`, `Tusoteuthis25`, `Ichthyosaurus20`, and `Ichthyosaurus17` for 13.
- Turn 14: drew `Liopleurodon40`; played it with Haste; attacked with six creatures — all except `Coelacanth1` — for 19 unblocked damage and the win.

Damage by source:

- `Tusoteuthis25`: 20 player damage (4 each on turns 6, 8, 10, 12, and 14). It attacked five times and was never blocked. Its Grappler and broken Camo did not affect the game.
- `Ichthyosaurus20`: 12 player damage (2 on each of turns 4, 6, 8, 10, 12, and 14).
- `Tylosaurus42`: 10 player damage (5 on turns 12 and 14). Its turn-10 attack was absorbed by `Beelzubufo106`, which died to Crush.
- `Ichthyosaurus17`: 4 player damage (2 on turns 12 and 14).
- `Liopleurodon40`: 4 player damage on turn 14. Hunter never triggered because Herd Guard's dinosaurs were at full HP.
- `Beelzubufo13`: 2 player damage on turn 14.
- `Coelacanth1`: 0 player damage; it stayed back on turn 14 and was still untapped at the end.

`Dunkleosteus35` was sent to Sharknado's Tarpits by `Starvation119` on turn 9 and never attacked. `Ammonite11` was stranded in hand at the end: turn 14 had 6 floating Biomass, Liopleurodon cost 5, and Ammonite cost 2.

## Herd Guard perspective

Herd Guard kept its opening hand and used 13 cards: six entered play, five became Biomass, one was `Starvation119`, and `Maiasaura96` was still in hand at the end.

- Turn 1: placed `Plateosaurus73`.
- Turn 3: drew `Hypsilophodon64`; placed `Plateosaurus74`; played `Dryosaurus67` in Plains.
- Turn 5: drew `Sinoceratops77`; placed `Chasmosaurus84`; played `Gallimimus108` in Plains; attacked with Dryosaurus and Gallimimus for 3.
- Turn 7: drew `Protoceratops72`; placed it; played `Beelzubufo106` in Wetlands and `Hypsilophodon64` in Plains; attacked with Dryosaurus and Gallimimus for 3.
- Turn 9: drew `Nodosaurus89`; played it in Plains; placed `Sinoceratops77` as Biomass to reach 2 floating Biomass; advanced to open the response window and cast `Starvation119` on `Dunkleosteus35` (cost 5 > Sharknado's Biomass Row of 4), sending it to the Tarpits; attacked with Dryosaurus, Gallimimus, and Hypsilophodon for 4.
- Turn 11: drew `Parasaurolophus92`; played it in Plains; attacked with Dryosaurus, Gallimimus, Hypsilophodon, and Nodosaurus for 5.
- Turn 13: drew `Maiasaura96`; migrated all five surviving Herd creatures — `Nodosaurus89`, `Parasaurolophus92`, `Hypsilophodon64`, `Dryosaurus67`, and `Gallimimus108` — from Plains to Wetlands for 5 Biomass; declared no attackers.
- Turn 14: attempted to block `Tylosaurus42` with `Nodosaurus89` and `Tusoteuthis25` with `Parasaurolophus92`; both attempts were rejected by the Aquatic restriction. Finished blocker declaration and took 19 damage.

Damage by source:

- `Dryosaurus67`: 8 player damage (2 on each of turns 5, 7, 9, and 11).
- `Gallimimus108`: 4 player damage (1 on each of turns 5, 7, 9, and 11).
- `Hypsilophodon64`: 2 player damage (1 on turns 9 and 11).
- `Nodosaurus89`: 1 player damage on turn 11.
- `Parasaurolophus92`: 0 player damage; it entered tapped on turn 11 and migrated instead of attacking on turn 13.
- `Beelzubufo106`: 0 player damage; it blocked `Tylosaurus42` on turn 10 and died.

All 15 of Herd Guard's player damage was unblocked because Sharknado had no Plains creatures. Herd Guard's Feeder engine was active on turn 13: `Gallimimus108`, `Nodosaurus89`, and `Parasaurolophus92` were all untapped at the start of Main, giving 3 extra Biomass, which funded the five migrations and left 3 floating.

After migrating, Herd Guard's Wetlands board had `Dryosaurus67` at 2/3/3, `Gallimimus108` at 1/4/1, `Hypsilophodon64` at 1/2/3, `Nodosaurus89` at 1/4/6, and `Parasaurolophus92` at 1/6/5. That Herd-boosted DEF never applied: none of those dinosaurs had Aquatic or Amphibious, so none could legally block Sharknado's Aquatic attackers. The turn-13 migration spent 5 Biomass and forfeited 6 potential attack damage while producing no legal blocks. Even a 6-damage attack would have left Sharknado at 19 and still taken the full 19-damage counterattack, so the lost race required real interaction, not just more damage.

## Card value and balance notes

- **Sharknado's Wetlands package dominated the game.** Its Aquatic and Amphibious attackers dealt 52 player damage, and Herd Guard had only one legal blocker for them all game. The lane split was the whole match: Herd Guard could attack freely in Plains because Sharknado was entirely in Wetlands, but once `Beelzubufo106` died, Herd Guard could not block in Wetlands either.
- **Tusoteuthis25 was the highest-output card:** 20 player damage over five attacks for 4 Biomass. It entered with Haste on turn 6 and attacked every Sharknado turn thereafter. Grappler was never used and Camo was broken by attacking; neither mattered with no legal blockers.
- **Tylosaurus42 delivered 10 damage and a free blocker kill.** On turn 10, Crush reduced `Beelzubufo106` from 2 ATK to 0, so Tylosaurus killed it without taking damage. That removed Herd Guard's only Amphibious block and opened the Wetlands lane completely.
- **Ichthyosaurus20 was the efficient engine:** 12 player damage from turn 4 through turn 14, with Haste and only 2 cost. The second copy, `Ichthyosaurus17`, added 4 damage immediately. Its blocker-debuff text was never tested.
- **Liopleurodon40 entered with Haste and dealt 4 unblocked damage.** Hunter did not trigger because every Herd Guard dinosaur was at full HP. The 6-cost turn also left `Ammonite11` stranded in hand by one Biomass.
- **Starvation119 worked exactly as designed.** On turn 9, `Dunkleosteus35` cost 5 while Sharknado's Biomass Row was 4, so the removal was legal. It removed a 3/4/5 defender that would have attacked on turn 10. The timing cost was real: Herd Guard had to keep 2 floating Biomass into a response window, could only cast it during its own turn, and spent a card that otherwise sat in hand. It was strong but did not answer the Wetlands lane by itself.
- **Beelzubufo106 was Herd Guard's only relevant defender.** Amphibious let it block `Tylosaurus42` on turn 10; it died to Crush. Without it, Herd Guard's DEF 3–6 wall could not legally block any Aquatic attacker in Wetlands. Herd Guard needs more Amphibious bodies, Aquatic blockers, or non-combat removal if it wants to contest this lane.
- **Herd Guard's Plains offense was real but too slow.** Dryosaurus 8, Gallimimus 4, Hypsilophodon 2, and Nodosaurus 1 dealt 15 unblocked damage. `Parasaurolophus92` entered tapped and never attacked. The turn-13 migration turned a 6-damage potential attack into no attack and no legal defense.
- **The turn-13 migration was the losing decision.** Herd Guard moved its entire board into Wetlands, spent 5 Biomass, and left itself unable to block. Migrating land blockers into Wetlands only works against non-Aquatic attackers; here the entire Sharknado board was Aquatic or Amphibious. Preserving the Plains attack and staying out of Wetlands would also have lost the race, but the migration showed a rules misunderstanding rather than a close tactical choice.

## Balance opinion

Sharknado won decisively at 25 health while dealing 52 damage to Herd Guard's 15. The final board was not close, but the decisive factor was a structural blocking restriction rather than raw stats alone: Herd Guard's entire defense plan — Herd DEF 3–6 on five bodies — had no legal application because its land dinosaurs could not block Aquatic attackers in Wetlands. `Beelzubufo106` was the only card that could interact, and it died on its first block. Herd Guard's 15 unblocked Plains damage shows the deck can race when Sharknado cannot block, but that plan needed enough early damage or a way to stop the Wetlands clock.

The clearest design questions are (1) whether Herd Guard has enough Amphibious or Aquatic interaction in the 60-card list, or whether decks need generic removal for Aquatic attackers; and (2) whether Sharknado's cheap Haste Aquatic attackers — especially `Tusoteuthis25` at 4 cost — produce too much unblockable damage against decks without Wetlands defenders. This one game is not enough for a card change. Herd Guard's turn-13 migration was a clear agent error, and Herd Guard did not draw or use most of its defensive tools; the matchup needs more games with seats swapped, Herd Guard drawing its Amphibious cards, and Sharknado facing a deck that can actually block in Wetlands. Track legal blocking, prevented damage, and damage dealt by Aquatic attackers in future tests.

# Tarpits Reclamation vs Herd Guard: live agent test

Played locally on December 28, 2026 through `PlayAgents.sh`, with the validated 60-card decks in `sample-decks/`. Tarpits Reclamation was player one; Herd Guard was player two and moved first. Two persistent player subagents made the decisions, with all judgments made by the C# engine. The live harness was reset to `/tmp/dinotcg-live`, using channels `tarpits` and `herd`.

## Result

Tarpits Reclamation won on turn 28. Herd Guard began the final combat at 1 health, blocked five of six attackers, and died to an unblocked `Masiakasaurus4` for 2. The engine returned `playerOneWon` when combat resolved. Neither player resolved a Phenomenon or Adaptation, and Tarpits' only resolved Instant was the opening `Scent on the Wind11`.

| Player | Starting health | Final health | Damage dealt | Creatures lost |
| --- | ---: | ---: | ---: | ---: |
| Tarpits Reclamation | 40 | 36 | 41 | 8 (plus `Masiakasaurus4`, which died once and was unearthed again) |
| Herd Guard | 40 | 0 | 4 | 5 |

Tarpits' damage came from `Daeodon30` (12), four `Pulmonoscorpius` attacks totaling 21, `Oviraptor15` (2), the lethal `Masiakasaurus4` hit (2), and 4 damage from `Beelzubufo6` attacking unblocked on turn 6: its printed 2 ATK gained +2 from Ectotherm in hot Scorched Earth. Herd Guard's only player damage was `Dryosaurus67` on turn 5 for 2 and `Hypsilophodon64` on turns 17 and 21 for 1 each. Both sides blocked only on Herd Guard's side: Tarpits never declared a blocker, while Herd Guard blocked on every combat from turn 10 onward except the empty-attack turns.

Herd Guard's health progression was 40 → 36 by turn 10 → 33 (turn 10) → 30 (turn 12) → 21 (turn 14) → 18 (turn 16) → 12 (turn 18) → 6 (turn 20) → 4 (turn 22) → 1 (turn 24) → 1 (turn 26) → eliminated (turn 28). Tarpits' health was 40 → 38 (turn 5) → 37 (turn 17) → 36 (turn 21).

## Changes from the previous gameplay test

- No engine rules, card data, or decklists changed between the Sharknado test and this test. Herd Guard kept the same 60-card list; Tarpits Reclamation made its first documented live appearance in this file.
- The live directory was reset to `/tmp/dinotcg-live`, and the channels were `tarpits` and `herd`. This was the first recorded match here with extensive defensive blocking through a final turn: Herd Guard declared legal blocks in six consecutive combats, including double-blocking Fearsome `Daeodon30` until `Chasmosaurus85` arrived alone with `Thick Hide`.
- This was also the first live use of a creature's activated ability (`Oviraptor15`), of `Puncture` as the main defense-ignoring plan, and of an unearthed replay (`Masiakasaurus4`).
- The harness response log is delivered asynchronously: an engine `Action was rejected.` feedback line can attach to the following submitted action. A few apparent rejections therefore belong to the previous declaration. The engine state and final requests showed the accepted blocker proposals and no retries were needed for accepted actions.
- Herd Guard's live-test record in this document falls to 0–8.

## Tarpits Reclamation perspective

Tarpits kept an opening hand with early creatures and `Scent on the Wind11`. It built one face-down Biomass card on turns 2, 4, 6, and 8, then spent turns 10–16 filling Scorched Earth and protecting its board by migrating `Daeodon30` to Plains and back.

- Turn 2: placed `Ceratosaurus18`; cast `Scent on the Wind11`, searching the top four for `Pulmonoscorpius49`. The remaining looked-at cards went to the Tarpits.
- Turn 4: placed `Ceratosaurus17`; played `Beelzubufo6` in Scorched Earth.
- Turn 6: placed `Territorial Dispute26`; played `Dire Wolf32`; attacked with `Beelzubufo6` for 4 unblocked, including +2 ATK from Ectotherm in hot Scorched Earth.
- Turn 8: placed `Gorgonops54`; played `Daeodon30`; attacked with `Beelzubufo6` and `Dire Wolf32`. Herd Guard blocked with `Beelzubufo107` and `Dryosaurus67`; Herd Guard's attempted third blocker, `Gallimimus108`, was rejected because it was a second blocker on non-Fearsome `Dire Wolf32`. In the resolved combat both Beelzubufo copies and `Dryosaurus67` went to the Tarpits; `Dire Wolf32` survived at 1 HP. Neither blocked attacker dealt player damage. Herd Guard was already at 36 health from the turn-6 attack.
- Turn 10: placed `Masiakasaurus3`; played `Dire Wolf33` and `Pulmonoscorpius49`; attacked with `Dire Wolf32` (blocked and killed by `Gallimimus108`) and `Daeodon30` (3 unblocked).
- Turn 12: placed `Masiakasaurus1`; played `Pulmonoscorpius50` and `Pulmonoscorpius51`; attacked with `Daeodon30`, `Dire Wolf33`, and `Pulmonoscorpius49`. `Chasmosaurus85` blocked `Dire Wolf33`; `Gallimimus108` blocked `Pulmonoscorpius49`; `Daeodon30` hit for 3.
- Turn 14: sent `Daeodon30`, `Dire Wolf33`, and all three Pulmonoscorpiuses. `Chasmosaurus85` blocked `Daeodon30` and `Parasaurolophus93` blocked `Dire Wolf33`; the three Pulmonoscorpiuses were unblocked for 9. Puncture reduced `Chasmosaurus85` to 2 HP, `Parasaurolophus93` to 3 HP, and both lost 1 ATK from the resulting Poison Counters. `Dire Wolf33` died.
- Turn 16: play `Arthropleura36`; migrate `Daeodon30` to Plains; placed `Consume the Weak24`; attacked with `Daeodon30` and all three Pulmonoscorpiuses. Herd Guard blocked each Pulmonoscorpius with `Chasmosaurus85`, `Parasaurolophus93`, and `Nodosaurus91`, leaving `Daeodon30` unblocked for 3. Puncture left the blockers at 2, 3, and 1 HP, respectively.
- Turn 18: played `Masiakasaurus4`; attacked with all three Pulmonoscorpiuses. `Tenontosaurus83` blocked `Pulmonoscorpius49`, killing it; `Pulmonoscorpius50` and `Pulmonoscorpius51` were unblocked for 6.
- Turn 20: migrated `Daeodon30` back to Scorched Earth; played `Oviraptor15`; attacked with `Daeodon30`, `Pulmonoscorpius50`, `Pulmonoscorpius51`, `Arthropleura36`, and `Masiakasaurus4`. `Shantungosaurus98` blocked `Pulmonoscorpius50`, `Nodosaurus91` blocked `Arthropleura36`, and `Tenontosaurus83` blocked `Masiakasaurus4`. `Daeodon30` and `Pulmonoscorpius51` were unblocked for 6. `Pulmonoscorpius50` and `Masiakasaurus4` died.
- Turn 22: activated `Oviraptor15` to give `Pulmonoscorpius51` +3 DEF from its Bone Collector total, then played unearthed `Ceratosaurus19` in Scorched Earth. Attacked with `Daeodon30`, `Pulmonoscorpius51`, `Arthropleura36`, and `Oviraptor15`. Herd Guard double-blocked `Daeodon30` with `Parasaurolophus93` and `Nodosaurus91`, `Shantungosaurus98` blocked `Pulmonoscorpius51`, and `Tenontosaurus83` blocked `Arthropleura36`; `Oviraptor15` was unblocked for 2. The +3 DEF saved `Pulmonoscorpius51` at 1 HP: `Shantungosaurus98` dealt only 1 through DEF 4 instead of 4, while Puncture dropped `Shantungosaurus98` from 6 to 3 HP. Poison reduced it to 4 ATK for its next turn.
- Turn 24: activated `Oviraptor15` again on `Arthropleura36`, played `Pulmonoscorpius52` and `Majungasaurus45` in Scorched Earth, then attacked with the five ready creatures. Herd Guard double-blocked `Daeodon30` with `Parasaurolophus93` and `Nodosaurus91`; `Shantungosaurus98` blocked and killed `Oviraptor15`; `Tenontosaurus83` blocked `Arthropleura36` and dealt no damage through the +3 DEF; `Hypsilophodon63` blocked `Ceratosaurus19`; `Pulmonoscorpius51` went unblocked for 3 and left Herd Guard at 1. Puncture reduced `Shantungosaurus98` to 3 HP.
- Turn 26: played `Dire Wolf31`, then unearthed `Masiakasaurus4` again for 4 Biomass, and attacked with all six creatures. Herd Guard blocked all six: `Chasmosaurus85` solo on `Daeodon30`, `Tenontosaurus83` on `Pulmonoscorpius51`, `Shantungosaurus98` on `Pulmonoscorpius52`, `Parasaurolophus93` on `Ceratosaurus19`, `Hypsilophodon63` on `Majungasaurus45`, and `Nodosaurus91` on `Arthropleura36`. Both blocked exchanges killed both participants: `Pulmonoscorpius51` and `Tenontosaurus83` died, and `Pulmonoscorpius52` and `Shantungosaurus98` died to Puncture. No player damage was dealt; Herd Guard stayed at 1.
- Turn 28: drew `Arthropleura37`, kept it in hand, and attacked with `Daeodon30`, `Arthropleura36`, `Ceratosaurus19`, `Majungasaurus45`, `Dire Wolf31`, and the unearthed `Masiakasaurus4`. Herd Guard blocked the first five with `Chasmosaurus85`, `Hypsilophodon64`, `Parasaurolophus93`, `Nodosaurus91`, and `Hypsilophodon63`; `Masiakasaurus4` was unblocked for 2 and won the game.

Tarpits ended with 36 health, 7 floating Biomass unspent on its final turn, `Arthropleura37` in hand, 33 cards in deck, 7 cards in Biomass, 13 in the Tarpits, and six creatures in play: `Daeodon30`, `Arthropleura36` (3 HP), `Ceratosaurus19` (5 HP), `Majungasaurus45` (4 HP), `Dire Wolf31` (2 HP after blocking), and `Masiakasaurus4` (2 HP). Its deployed creatures that died were `Beelzubufo6`, `Dire Wolf32`, `Dire Wolf33`, `Pulmonoscorpius49`, `Pulmonoscorpius50`, `Pulmonoscorpius51`, `Pulmonoscorpius52`, and `Oviraptor15`; `Masiakasaurus4` died on turn 20 and was unearthed again on turn 26.

Tarpits' deck was built around four Pulmonoscorpius and Daeodon, and the four Pulmonoscorpiuses delivered 21 of its 41 damage while their Puncture undermined Herd Guard's DEF 5–8 blockers. `Beelzubufo6` supplied early 4 damage with Ectotherm, `Dire Wolf32` applied early pressure, and `Masiakasaurus4` provided the final 2 and a re-enterable threat after dying. The Tarpits Exile/reclamation plan was not used: `Majungasaurus45`'s activated ability never fired, no card was exiled, and `Beelzubufo7`, `Beelzubufo8`, `Oviraptor13`, and `Daeodon27` never entered play. `Gorgonops54`, `Territorial Dispute26`, `Consume the Weak24`, and the final `Arthropleura37` were spent or held without resolution. The turn-22 and turn-24 `Oviraptor` DEF boosts were consequential: the first kept `Pulmonoscorpius51` alive to attack for 3 on turn 24, and the second blanked `Tenontosaurus83`'s damage to `Arthropleura36` on turn 24.

## Herd Guard perspective

Herd Guard built one of the most effective defensive boards in these tests: `Chasmosaurus85` with `Thick Hide` could block Fearsome `Daeodon30` alone, while `Parasaurolophus93`, `Nodosaurus91`, `Tenontosaurus83`, and `Shantungosaurus98` provided high DEF or large bodies. It blocked nearly every attack from turn 10 onward, but its subagent repeatedly declined to attack, including on turns 23, 25, and 27 when all Tarpits creatures were tapped after attacking.

- Turn 1: placed `The Great Oasis112` as Biomass.
- Turn 3: placed `Pachyrhinosaurus94`; played `Dryosaurus67` in Plains.
- Turn 5: placed `Gallimimus109`; played `Beelzubufo107` in Scorched Earth and `Hypsilophodon64` in Plains. The first attacker declaration including newly played `Hypsilophodon64` was rejected; `Dryosaurus67` attacked alone for 2.
- Turn 7: placed `Camarasaurus95`; migrated `Dryosaurus67` to Scorched Earth; played `Gallimimus108`; declined to attack.
- Turn 8: blocked `Beelzubufo6` with `Beelzubufo107` and `Dire Wolf32` with `Dryosaurus67`; the attempted second blocker `Gallimimus108` on non-Fearsome `Dire Wolf32` was rejected. Both Herd blockers and Tarpits' `Beelzubufo6` died; `Dire Wolf32` survived at 1 HP. The blocked attackers dealt no player damage. Herd Guard's 36 health reflects the 4 damage from `Beelzubufo6`'s unblocked turn-6 attack, boosted by Ectotherm in Scorched Earth.
- Turn 9: placed `Nodosaurus89`; played `Chasmosaurus85` in Scorched Earth; declined to attack.
- Turn 10: `Gallimimus108` blocked and killed `Dire Wolf32`; `Daeodon30` was unblocked for 3.
- Turn 11: played `Parasaurolophus93` in Scorched Earth; declined to attack. `Beelzubufo107` and `Dryosaurus67` were already gone, leaving the defense centered on `Chasmosaurus85`, `Parasaurolophus93`, `Nodosaurus91`, and `Gallimimus108`.
- Turn 12: `Chasmosaurus85` blocked `Dire Wolf33` and `Gallimimus108` blocked `Pulmonoscorpius49`; `Daeodon30` hit for 3. `Gallimimus108` died to Puncture.
- Turn 13: played `Nodosaurus91` in Scorched Earth; declined to attack.
- Turn 14: `Chasmosaurus85` blocked `Daeodon30`; `Parasaurolophus93` blocked and killed `Dire Wolf33`; all three Pulmonoscorpiuses were unblocked for 9. `Chasmosaurus85` fell to 2 HP and `Parasaurolophus93` to 3 HP; both received Poison Counters and lost 1 ATK.
- Turn 15: played `Tenontosaurus83` in Scorched Earth; declined to attack.
- Turn 16: `Chasmosaurus85`, `Parasaurolophus93`, and `Nodosaurus91` each blocked a Pulmonoscorpius. All three were reduced by Puncture to 2, 3, and 1 HP respectively; `Daeodon30` was unblocked for 3.
- Turn 17: placed `Metabolic Overdrive118`; played `Shantungosaurus98` targeting `Arthropleura36` with its Intimidate ability; migrated `Chasmosaurus85` to Plains; attacked with `Hypsilophodon64` for 1.
- Turn 18: `Tenontosaurus83` blocked and killed `Pulmonoscorpius49`; the other two Pulmonoscorpiuses were unblocked for 6.
- Turn 19: placed `Tectonic Shift120`; declined to attack.
- Turn 20: `Shantungosaurus98` blocked `Pulmonoscorpius50` and killed it after taking Puncture; `Nodosaurus91` blocked `Arthropleura36`; `Tenontosaurus83` blocked and killed `Masiakasaurus4`; `Daeodon30` and `Pulmonoscorpius51` were unblocked for 6. `Shantungosaurus98` fell to 6 HP.
- Turn 21: played `Hypsilophodon63` in Scorched Earth; attacked with `Hypsilophodon64` for 1.
- Turn 22: double-blocked `Daeodon30` with `Parasaurolophus93` and `Nodosaurus91`; `Shantungosaurus98` blocked `Pulmonoscorpius51`; `Tenontosaurus83` blocked `Arthropleura36`; `Oviraptor15` was unblocked for 2. `Pulmonoscorpius51` survived at 1 HP because of the Oviraptor DEF boost; `Shantungosaurus98` took Puncture and fell to 3 HP, and `Arthropleura36` took 1 from `Tenontosaurus83`.
- Turn 23: placed `Reinforce117` as Biomass; declined to attack even though all Tarpits creatures were tapped.
- Turn 24: double-blocked `Daeodon30` again; `Shantungosaurus98` blocked and killed `Oviraptor15`; `Tenontosaurus83` blocked `Arthropleura36` and dealt no damage through the boosted DEF; `Hypsilophodon63` blocked `Ceratosaurus19`; `Pulmonoscorpius51` was unblocked for 3, leaving Herd Guard at 1. Herd Guard lost no blockers that turn; `Shantungosaurus98` fell to 3 HP.
- Turn 25: placed `Starvation119` as Biomass; migrated `Chasmosaurus85` back to Scorched Earth; declined to attack again.
- Turn 26: blocked all six attackers with `Chasmosaurus85` on `Daeodon30`, `Tenontosaurus83` on `Pulmonoscorpius51`, `Shantungosaurus98` on `Pulmonoscorpius52`, `Parasaurolophus93` on `Ceratosaurus19`, `Hypsilophodon63` on `Majungasaurus45`, and `Nodosaurus91` on `Arthropleura36`. The two Puncture trades killed `Tenontosaurus83` and `Shantungosaurus98` along with `Pulmonoscorpius51` and `Pulmonoscorpius52`. No player damage got through and Herd Guard stayed at 1.
- Turn 27: drew and played `Edmontosaurus97` in Scorched Earth for 6, then migrated `Hypsilophodon64` from Plains to Scorched Earth; declined to attack with the tapped-out Tarpits board.
- Turn 28: blocked with `Chasmosaurus85` on `Daeodon30`, `Hypsilophodon64` on `Arthropleura36`, `Parasaurolophus93` on `Ceratosaurus19`, `Nodosaurus91` on `Majungasaurus45`, and `Hypsilophodon63` on `Dire Wolf31`. `Edmontosaurus97` had entered tapped on turn 27 and could not block. `Masiakasaurus4` went unblocked for 2 and ended the game.

Herd Guard ended with six creatures in play: `Chasmosaurus85` (2 HP), `Parasaurolophus93` (3 HP), `Nodosaurus91` (1 HP), `Hypsilophodon64` (2 HP), `Hypsilophodon63` (2 HP), and tapped `Edmontosaurus97` (9 HP). It had 40 cards in deck, no hand, 9 cards in Biomass, and 5 in the Tarpits: `Beelzubufo107`, `Dryosaurus67`, `Gallimimus108`, `Tenontosaurus83`, and `Shantungosaurus98`; the last three carried Poison Counters.

Herd Guard's defensive cards performed as intended. `Chasmosaurus85` alone neutralized Fearsome `Daeodon30` on turns 26 and 28 and survived at 2 HP; `Parasaurolophus93` and `Nodosaurus91` absorbed multiple Puncture hits at 3 and 1 HP; `Tenontosaurus83` and `Shantungosaurus98` blocked attackers on the turns they died. The failure was on offense. Herd Guard only attacked with `Dryosaurus67` once and `Hypsilophodon64` twice, totaling 4 damage. Its best windows were turns 23, 25, and 27, when Tarpits had tapped its entire board to attack; the subagent returned `{"type":"declareAttackers","attackers":[]}` on all three turns. It also spent `Reinforce117` and `Starvation119` as face-down Biomass rather than casting them. `Starvation119` was never a legal answer to the creatures that mattered: Tarpits' Biomass Row held 7 cards, while all of its deployed dinosaurs had Biomass cost 2–5, so none had a cost strictly greater than the row. `Edmontosaurus97` entered too late to block or attack.

## Card value and balance notes

- **Pulmonoscorpius** was the defining card of the match. Four copies delivered 21 player damage and repeatedly killed or crippled high-DEF blockers through Puncture despite `Shantungosaurus98`, `Tenontosaurus83`, `Nodosaurus91`, `Parasaurolophus93`, and `Chasmosaurus85` having DEF 4–8. Their low HP made them trade cleanly with `Tenontosaurus83` and `Shantungosaurus98`, but the trade was favorable for 2-Biomass attackers: each Pulmonoscorpius forced a large blocker to die or lose most of its HP while still getting damage through. This card looks strong against any Herd Guard plan built on DEF and high-HP blockers; one match is not enough to call for a change, but it should be the first card watched in repeat tests.
- **`Daeodon30`** dealt 12 player damage and survived the whole game at full 6 HP. Fearsome forced two blockers on most attacks, and its presence made `Chasmosaurus85`'s `Thick Hide` exemption from the two-blocker rule the only efficient answer. It was the stable anchor of Tarpits' otherwise fragile board.
- **`Beelzubufo6`** gave Tarpits its first 4 damage on turn 6 with Ectotherm's hot-biome bonus, then died in the turn-8 blocked exchange; `Gorge` never triggered and its +2 vs Arthropods text never applied because no Arthropod blocker appeared. **`Dire Wolf32`** and **`Dire Wolf33`** each dealt no player damage and died after blocking; Pack Animal never active because the two were never in play together (Dire Wolf32 died before Dire Wolf33 could attack). **`Gorgonops54`**, **`Territorial Dispute26`**, **`Consume the Weak24`**, and the drawn **`Arthropleura37`** had no effect. Tarpits won without using its Exile/reclamation engine.
- **`Oviraptor15`** delivered 2 unblocked damage and two timely +3 DEF boosts. The turn-24 boost on `Arthropleura36` prevented all damage from `Tenontosaurus83` and the turn-22 boost kept `Pulmonoscorpius51` alive at 1 HP, which preserved 3 damage on turn 24. Its ability is a meaningful combat trick even though `Oviraptor` died the turn after.
- **`Chasmosaurus85`** was Herd Guard's MVP: `Thick Hide` allowed it to block Fearsome `Daeodon` alone, it survived at 2 HP from turn 16 onward, and its 2 ATK was never used to attack. **`Parasaurolophus93`** and **`Nodosaurus91`** held the line at 3 and 1 HP; **`Tenontosaurus83`** and **`Shantungosaurus98`** traded their lives for Puncture attackers. Despite those losses, Herd Guard had six blockers on turn 28, more than enough to stop the five non-`Masiakasaurus` attackers; the loss came from one unblocked 2-damage attacker after 41 total damage.
- **`Shantungosaurus98`** was expensive defense that never attacked. Its 9 HP absorbed multiple Puncture hits and its 5 ATK killed `Oviraptor15` and both Pulmonoscorpiuses it blocked, but it contributed 0 player damage. **`Edmontosaurus97`** arrived on turn 27 tapped and never acted. **`Starvation119`** is design-questionable against Tarpits: its condition (cost strictly greater than the opponent's Biomass Row) was impossible once Tarpits reached 7 Biomass cards, so it sat in hand and became Biomass. **`Reinforce117`** was similarly spent without casting; armor repair does not answer HP loss and Puncture doesn't reduce armor.
- **Puncture and Poison Counters** worked as written. The +2 DEF from `Oviraptor` applied before combat, `Thick Hide` correctly allowed a single `Chasmosaurus` block on `Daeodon`, and the poison ATK reductions were visible on `Shantungosaurus98`. `Intimidate` prevented `Arthropleura36` from blocking, but Tarpits never declared a block, so its effect on combat was untested.

## Balance opinion

Tarpits Reclamation won at 36 health while dealing 41 damage, but this was not an unopposed goldfish: Herd Guard blocked nearly every attack from turn 10 onward and still had six creatures when the game ended. The first real structural problem was Puncture against Herd Guard's DEF wall. Herd Guard's best defensive bodies have DEF 5–8, and `Pulmonoscorpius` attacks for 3 while ignoring that DEF for only 2 Biomass. That means the matchup's main defensive resource — high-DEF blockers — is partly bypassed by the aggressive deck's cheapest repeated threat. `Daeodon`'s Fearsome plus `Chasmosaurus`'s solo-block exception gave Herd Guard one clean answer, but only one; once `Shantungosaurus` and `Tenontosaurus` had to trade with 2-cost Pulmonoscorpiuses, the defense ran out of bodies exactly when Tarpits could replay a 2-damage attacker.

The second issue is Herd Guard's piloting, not its card pool. The subagent declined to attack on turns 23, 25, and 27 when Tarpits had no untapped blockers, throwing away its best route to reduce Tarpits' 36-health cushion and possibly race. Even maximal attacks on those turns would likely not have saved Herd Guard because Tarpits remained far ahead on health, but a 4-damage output greatly understates the deck's pressure and makes the result less useful as balance evidence. `Starvation` also failed as a removal plan against a Tarpits deck that spreads cheap creatures and reaches a 7-card Biomass Row; `Reinforce` was spent as Biomass rather than used.

For future tests, swap seats and replay Tarpits vs Herd Guard several times with the same decks. Track (1) `Pulmonoscorpius` damage and how often it kills or reduces a high-DEF blocker despite DEF, (2) games where Herd Guard attacks on every available turn after Tarpits taps out, (3) whether `Starvation119` ever has a legal target against creature-based decks with large Biomass Rows, and (4) whether Tarpits' reclamation/Exile engine ever matters when games last past turn 26. If Pulmonoscorpius continues to invalidate Herd Guard's DEF plan at 2 cost, the next deck-balance question is whether Puncture should be rarer, costlier, or attached to lower-ATK bodies; do not change cards from this single game.

# Spiked Herbivores vs Sky Lane Pressure: live agent test

Played locally on December 29, 2026 through `PlayAgents.sh`, with the validated 60-card decks in `sample-decks/`. Spiked Herbivores was player one and moved first; Sky Lane Pressure was player two. Two persistent player subagents made the decisions, with all judgments made by the C# engine. The live harness used `/tmp/dinotcg-live` with channels `spiked` and `sky`.

## Result

Spiked Herbivores won on turn 15. Sky began the final combat at 16 health with its entire board tapped. Spiked sent all six creatures; after blockers were skipped, it cast `Crushing Weight31` on `Diplodocus40` (Size 8) for +8 ATK, turning a 13-damage attack into 21 damage. The engine returned `playerOneWon` when combat resolved. No creature died, no block was declared, and no Phenomenon or Adaptation resolved; the only resolved Instant was Spiked's lethal `Crushing Weight31`.

| Player | Starting health | Final health | Damage dealt | Creatures lost |
| --- | ---: | ---: | ---: | ---: |
| Spiked Herbivores | 40 | 5 | 45 | 0 |
| Sky Lane Pressure | 40 | 0 | 35 | 0 |

Spiked's 45 damage includes 5 overkill on the lethal turn. Its damage came from `Stygimoloch6` (6), `Stygimoloch4` (5), `Sauropelta17` (8), `Woolly Rhinoceros42` (9), `Diplodocus40` (14, including 11 on the lethal turn with `Crushing Weight`), and `Shunosaurus47` (3). Sky's damage came from `Tapejara108` (6), `Pteranodon100` (8), `Dimorphodon81` (8), `Rhamphorhynchus90` (3), `Tropeognathus117` (6), and `Argentavis102` (4).

Every attack in the game was unblocked. Each side attacked with every available creature on every attack step, and the defender's creatures were tapped from its own previous attack on each of those turns; Sky's Flying attackers also ignored Spiked's grounded board except for `Diplodocus`, which had Reach but was tapped on both Sky turns after entering play. Both players kept their opening hands.

Sky's health progression was 40 → 39 (turn 5) → 37 (turn 7) → 33 (turn 9) → 26 (turn 11) → 16 (turn 13) → eliminated (turn 15). Spiked's health was 40 → 39 (turn 4) → 38 (turn 6) → 33 (turn 8) → 27 (turn 10) → 18 (turn 12) → 5 (turn 14).

## Changes from the previous gameplay test

- No engine rules, card data, or decklists changed between the Tarpits/Herd Guard test and this test. Spiked Herbivores and Sky Lane Pressure each made their first documented live appearance in this file.
- The live directory was reset to `/tmp/dinotcg-live`, with channels `spiked` and `sky`. Both decks validated as 60 cards before launch.
- The local `/home/vincenth/Documents/Projects/DinoTCG/mappings.json` contained `stethacanthus-effect`, which is absent from the active `catalog-v3.json`, so launch used a filtered copy at `/tmp/dinotcg-live/mappings-compatible.json` with that one entry dropped. No mapping source file was edited.
- This was the first recorded live game here with zero blocks and zero creature deaths, and the first live use of `Crushing Weight`. It was also the first live appearance of `Haste` attackers (`Tapejara`, `Dimorphodon`), mandatory entry targets from `Intimidate` and `Swallow Whole`, and a lethal Instant that changed the race outcome.
- Sky's subagent initially proposed advancing on turn 2 without placing Biomass and was corrected before submission. Spiked's subagent attempted `Sauropelta17` in Plains without the mandatory `Intimidate` target, which the engine rejected; the accepted play went to Tundra targeting `Pteranodon100`. Spiked's first turn-13 attacker proposal omitted `Diplodocus40` and was corrected before submission. On turn 15 the Spiked subagent correctly found the `Crushing Weight` lethal line.

## Spiked Herbivores perspective

Spiked built its Biomass Row on turns 1, 3, 5, 7, 9, and 11, deployed one creature on turns 3, 5, 7, 9, and 11, and added `Shunosaurus47` on turn 13. It attacked for the first time on turn 5 and attacked on every subsequent turn.

- Turn 1: placed `Rapid Cell Division3` as Biomass; no creature was affordable, so the attack step was empty.
- Turn 3: placed `Evasive Maneuver13`; played `Stygimoloch6` in Plains. No attack because it entered tapped.
- Turn 5: placed `Alpha15`; played `Stygimoloch4` in Scorched Earth; `Stygimoloch6` attacked alone for 1.
- Turn 7: placed `Aquilops56`; played `Sauropelta17` in Tundra targeting Sky's `Pteranodon100` with Intimidate; `Stygimoloch6` and `Stygimoloch4` attacked for 2.
- Turn 9: placed `Kentrosaurus51`; played `Woolly Rhinoceros42` in Tundra; attacked with both Stygimolochs and `Sauropelta17` for 4.
- Turn 11: placed `Ankylosaurus38`; played `Diplodocus40` in Wetlands; attacked with both Stygimolochs, `Sauropelta17`, and `Woolly Rhinoceros42` for 7.
- Turn 13: drew and played `Shunosaurus47` in Scorched Earth; did not place Biomass; attacked with both Stygimolochs, `Sauropelta17`, `Woolly Rhinoceros42`, and `Diplodocus40` for 10.
- Turn 15: drew `Shunosaurus45` and kept it in hand; advanced without placing or deploying; declared all six creatures (`Stygimoloch6`, `Stygimoloch4`, `Sauropelta17`, `Woolly Rhinoceros42`, `Diplodocus40`, `Shunosaurus47`). In the combat response window it spent 3 of 6 floating Biomass on `Crushing Weight31` targeting `Diplodocus40`; `Diplodocus` became an 11-damage attacker, and the 21 total damage killed Sky from 16 with 5 overkill.

Spiked ended at 5 health with six creatures in play, all tapped from the final attack: `Stygimoloch6` (2 HP), `Stygimoloch4` (2 HP), `Sauropelta17` (5 HP), `Woolly Rhinoceros42` (6 HP), `Diplodocus40` (11 HP), and `Shunosaurus47` (6 HP). It had `Shunosaurus45` in hand, 46 cards in deck, 6 cards in Biomass (`Rapid Cell Division3`, `Evasive Maneuver13`, `Alpha15`, `Aquilops56`, `Kentrosaurus51`, `Ankylosaurus38`), 1 card in the Tarpits (`Crushing Weight31` after resolving), and 3 floating Biomass unspent.

Spiked's deck functioned as a ramp-and-curve deck: it spent every early turn turning cards into Biomass, and the expensive creatures arrived on turns 9, 11, and 13 just in time to keep pace with Sky's flyers. The `Intimidate` on `Sauropelta17` mattered legally: `Pteranodon100` could not block on turn 8, though it attacked and no block was attempted anyway. The `Spiked`, `Crush`, `Puncture`, and `Stampede` text on Spiked's creatures was never exercised because Sky declared no blockers and had no untapped blockers available. The late `Crushing Weight` was the entire margin of victory.

## Sky Lane Pressure perspective

Sky deployed cheap flyers and attacked every turn from turn 4 onward. Its curve was efficient: `Tapejara108` attacked on turns 4, 6, 8, 10, 12, and 14; `Pteranodon100` and `Dimorphodon81` each attacked on turns 8 and every even turn through 14; `Rhamphorhynchus90` attacked on turns 10, 12, and 14; `Tropeognathus117` attacked on turns 12 and 14; and `Argentavis102` attacked on turn 14.

- Turn 2: drew `Scent on the Wind67`; placed `Chalicotherium76` as Biomass; no attack.
- Turn 4: drew `Starvation62`; placed `Scent on the Wind67`; played `Tapejara108` in Wetlands with Haste; it attacked for 1.
- Turn 6: drew `Rhamphorhynchus90`; placed `Starvation62`; played `Pteranodon100` in Tundra; `Tapejara108` attacked for 1.
- Turn 8: drew `Dimorphodon81`; played `Dimorphodon81` and `Rhamphorhynchus90` in Wetlands; placed `Anurognathus95`; attacked with `Tapejara108`, `Pteranodon100`, and hasty `Dimorphodon81` for 5.
- Turn 10: drew `Quetzalcoatlus71`; played `Tropeognathus117` in Wetlands; placed `Pteranodon99`; attacked with `Tapejara108`, `Pteranodon100`, `Dimorphodon81`, and `Rhamphorhynchus90` for 6.
- Turn 12: drew `Pelagornis87`; played `Argentavis102` in Plains; placed `Quetzalcoatlus71`; attacked with all five ready flyers for 9.
- Turn 14: drew `Hatzegopteryx72`; placed `Pelagornis87`; played `Hatzegopteryx72` in Plains for 7; attacked with the other six creatures for 13 and left Spiked at 5. `Hatzegopteryx72` entered tapped and did not attack.

Sky ended at 0 health with seven creatures in play, all tapped: `Tapejara108` (2 HP), `Pteranodon100` (2 HP), `Dimorphodon81` (1 HP), `Rhamphorhynchus90` (1 HP), `Tropeognathus117` (5 HP), `Argentavis102` (6 HP), and `Hatzegopteryx72` (8 HP). It had no cards in hand, 46 cards in deck, 7 cards in Biomass (`Chalicotherium76`, `Scent on the Wind67`, `Starvation62`, `Anurognathus95`, `Pteranodon99`, `Quetzalcoatlus71`, `Pelagornis87`), and no cards in the Tarpits.

Sky's unblocked clock was actually slightly larger across the middle turns: it dealt 35 damage by turn 14 and had Spiked down to 5. The failure was timing. `Hatzegopteryx72` cost 7, entered tapped, and never attacked; `Argentavis102` arrived on turn 12 and attacked once. `Quetzalcoatlus71` was placed as Biomass on turn 12 because its mandatory `Swallow Whole` entry target requires an enemy of Size 2 or less in the destination biome, and Spiked had only Size 4–8 creatures in play all game. `Starvation62` was also spent as Biomass; Spiked's smallest deployed creatures cost 2, and its Biomass Row had already grown to 3–6 by the time Sky could have cast it, so no deployed dinosaur was ever an eligible target. `Scent on the Wind67` and `Pelagornis87` were likewise converted to Biomass, and `Dimorphodon81`'s `Frenzied` obligation was satisfied on each of its attack turns.

## Card value and balance notes

- **`Crushing Weight` was the deciding card and carries a real balance question.** For 3 floating Biomass at Instant speed during Combat, it added 8 ATK to `Diplodocus40` because Diplodocus has Size 8. That is 8 extra damage for one cheap card with no setup beyond attacking; without it, Spiked's turn-15 attack dealt 13, leaving Sky at 3, and Sky's untapped board would likely have killed Spiked from 5 on turn 16. A single-card damage swing of more than half the opponent's remaining life decided a close race. One game does not justify a change, but `Crushing Weight` should be tracked in every future Spiked game, especially with Size 7–8 creatures such as `Diplodocus`, `Ankylosaurus`, and `Shunosaurus`; a cap tied to the target's printed ATK or a higher cost would be the obvious design questions if it keeps deciding races.
- **Spiked's cheap Stygimoloch pair and early ramp were solid.** Both 2-cost Stygimolochs attacked on every turn after entry and dealt 11 total damage together for 4 Biomass, and Sauropelta added 8 more over four attacks. `Woolly Rhinoceros` added 9 over three attacks and `Shunosaurus47` added 3 immediately on its first attack turn. The curve from 2-cost Stygimoloch into Size-6/8 bodies worked as intended.
- **Spiked's keyword suite was not tested because no blocks occurred.** `Spiked` never triggered, `Crush` never stripped armor, `Puncture` never ignored a blocker's DEF, and `Stampede` had no blockers to defeat. `Diplodocus`'s `Reach` never had a legal opportunity to block because it was tapped on both Sky turns after entering; its 11 HP and Size 8 made it the `Crushing Weight` target. `Intimidate` on `Sauropelta17` did have a legal target and temporarily disqualified `Pteranodon100` from blocking, but Sky never attempted a block.
- **Sky's cheap Haste flyers were the strongest part of its deck.** `Tapejara108` (2 cost, Haste) dealt 6 damage over six consecutive attacks; `Dimorphodon81` (2 cost, Haste, Frenzied) dealt 8 over four attacks starting the turn it entered; `Pteranodon100` (3 cost) dealt 8 over four attacks. Together those three 2–3 cost flyers dealt 22 of Sky's 35 damage. Flying opponents with no Reach meant Spiked could never interact in the air; `Diplodocus`'s Reach was the only theoretical answer, and its attack schedule kept it tapped.
- **Sky's top end arrived too late.** `Hatzegopteryx72` cost 7 and entered tapped on turn 14; it never attacked, and its +2 damage to Herbivores, `Puncture`, `Apex`, and `Gorge` all went unused. `Argentavis102` attacked once for 4. `Quetzalcoatlus71` was unplayable in this matchup because Swallow Whole requires an enemy with Size 2 or less, and Spiked's smallest creature was Size 4; it became Biomass instead. `Starvation62` had the same structural problem as in the previous test: its condition depended on the opponent's Biomass Row staying small, and Spiked's rapid face-down Biomass growth made every target ineligible.
- **The matchup was a pure race with no interaction.** Both sides declared full attacks every turn, neither side ever had an untapped legal blocker when attacked, and no creature died. The sample size cannot test Spiked's defensive keywords, Crushing Weight against blockers, Reach blocking flyers, or Hatzegopteryx's anti-Herbivore damage. It does show that Sky's cheap flyer curve can consistently pressure 35 damage even with several dead cards, while Spiked's ramp into oversized bodies has enough raw damage to win a race if `Crushing Weight` resolves.

## Balance opinion

Spiked won at 5 health while Sky had dealt 35 damage, so the game was close on the board but decided by a single 3-cost Instant. `Crushing Weight` adding 8 damage to a Size-8 attacker is a large, low-setup burst and is the first card to watch from this game; without it, Spiked's final attack leaves Sky alive at 3 and Sky's turn-16 attack likely wins. The card may be fine as a signature trick, but it should not be evaluated from a game where an unblocked Size-8 attacker got through; test it against decks with untapped blockers and Reach, and track how often it converts a nonlethal attack into lethal.

Sky's cheap Haste flyer package was effective and matched the deck's stated lane-pressure plan; its losses came from spending Biomass on expensive cards that arrived after the decisive turn (`Hatzegopteryx`, `Argentavis`) and from cards that were dead in the matchup (`Quetzalcoatlus`'s no-small-target restriction, `Starvation` against a growing Biomass Row). Spiked's ramp-and-size plan produced a huge board but relied on the opponent not having flying blockers or Reach; a deck with more flying or Reach defenders should change the matchup substantially. For future tests, swap seats and replay Spiked Herbivores vs Sky Lane Pressure several times, tracking (1) how often `Crushing Weight` creates lethal from a nonlethal board, (2) whether `Diplodocus` Reach ever blocks a flyer, (3) whether Sky's `Quetzalcoatlus` and `Starvation` ever find legal targets, and (4) whether Spiked's Spiked/Crush/Puncture/Stampede keywords matter once blockers are held back. Do not change cards from this single game.

# Feeder Herbivores vs Tarpits Reclamation: live agent test

Played locally on December 29, 2026 through `PlayAgents.sh`, with the validated 60-card decks in `sample-decks/`. Feeder Herbivores was player one and moved second; Tarpits Reclamation was player two and moved first. Two persistent player subagents made the decisions, with all judgments made by the C# engine. The live harness used `/tmp/dinotcg-live` with channels `feeder` and `tarpits`.

## Result

Feeder Herbivores won on turn 30. Tarpits began the final combat at 9 health with Feeder at 6 health. Tarpits had `Armadillosuchus83` and `Majungasaurus107` untapped in Plains but declared no blockers, and Feeder sent all 14 untapped creatures. `Apatosaurus31`'s attack trigger killed `Masiakasaurus64` before blockers; Unearthed sent the top two cards of Tarpits' deck to its Tarpits. The 26 unblocked damage killed Tarpits with 17 overkill, and the engine returned `playerOneWon`. Tarpits resolved `Tar Pit Sinkhole120`, `Scent on the Wind71`, `Catastrophic Impact104`, and `Shatter Armor103`; Feeder resolved `Overgrowth5` as its Phenomenon and never cast `Shatter Armor33`.

| Player | Starting health | Final health | Damage dealt | Creatures lost |
| --- | ---: | ---: | ---: | ---: |
| Feeder Herbivores | 40 | 6 | 57 | 1 (plus 11 Hatchlings; 2 cards removed to Tarpits) |
| Tarpits Reclamation | 40 | 0 | 34 | 8 |

Feeder's 57 damage includes 17 overkill on the final turn: 31 damage before turn 30 plus 26 on turn 30. Its damage came from Hatchlings (19), `Apatosaurus31` (10), `Gigantspinosaurus27` and `Gigantspinosaurus28` (6 each), `Triceratops50` (4), `Chungkingosaurus36` (4), `Stegosaurus59` (4), `Simosuchus22` (2), `Chungkingosaurus35` (1), and `Stygimoloch7` (1). Tarpits' 34 damage came from `Pulmonoscorpius112` (12), `Gorgonops116` (8), `Armadillosuchus83` (6), `Dire Wolf94` (4), and `Dire Wolf92` (4). All 34 damage was dealt by turn 25.

Feeder's health progression was 40 → 37 (turn 5) → 32 (turn 7) → 23 (turn 9) → 14 (turn 11) → 10 (turn 23) → 6 (turn 25). Tarpits' health progression was 40 → 39 (turn 6) → 34 (turn 8) → 28 (turn 10) → 26 (turn 12) → 23 (turn 14) → 22 (turn 16) → 17 (turn 26) → 9 (turn 28) → 0 (turn 30).

Feeder lost one permanent dinosaur, `Gigantspinosaurus27`, and 11 Hatchling tokens (`Hatchling121`–`131`); `Nigersaurus8` and `Dreadnoughtus2` were removed to its Tarpits rather than dying. Tarpits lost eight deployed creatures: `Masiakasaurus62`, `Gorgonops116`, `Carnotaurus102`, `Armadillosuchus82`, `Dire Wolf94`, `Dire Wolf92`, `Pulmonoscorpius112`, and `Masiakasaurus64`. `Armadillosuchus83`, `Majungasaurus107`, and `Dire Wolf91` survived.

## Changes from the previous gameplay test

- No engine rules, card data, or decklists changed between the Spiked/Sky test and this test. Feeder Herbivores made its first documented live appearance in this file; Tarpits Reclamation returned after its win over Herd Guard.
- The live directory was reset to `/tmp/dinotcg-live`, with channels `feeder` and `tarpits`. Both decks validated as 60 cards before launch.
- The local `/home/vincenth/Documents/Projects/DinoTCG/mappings.json` contained `stethacanthus-effect`, absent from the active `catalog-v3.json`, so launch used the filtered `/tmp/dinotcg-live/mappings-compatible.json`. No mapping source file was edited.
- This was the longest recorded live game here at 30 turns and the first live use of `Tar Pit Sinkhole`, `Catastrophic Impact`, `Shatter Armor`, `Apatosaurus`, and `Gigantspinosaurus`. It was the second Tarpits game in a row in which the Exile/reclamation engine was never used.

## Feeder Herbivores perspective

Feeder kept its opening hand, placed Biomass on turns 2, 4, 6, 8, 10, 12, 14, and 16, played `Overgrowth5` on turn 14, and leaned on `Chungkingosaurus` Hatchlings to hold the board while its larger creatures arrived.

- Turn 2: placed `Ankylosaurus38` as Biomass.
- Turn 4: placed `Primal Instinct57`; played `Chungkingosaurus36` in Plains.
- Turn 6: placed `Osteoderm Armor29`; played `Gigantspinosaurus27` in Scorched Earth; `Chungkingosaurus36` attacked unblocked for 1.
- Turn 8: placed `Stegosaurus60`; played `Nigersaurus8` in Plains; attacked with `Chungkingosaurus36`, `Hatchling121`, and `Gigantspinosaurus27` for 5, all unblocked because Tarpits had tapped its board on turn 7.
- Turn 10: placed `Castoroides12`; played `Triceratops50` in Plains; attacked with `Chungkingosaurus36`, `Hatchling121`, `Gigantspinosaurus27`, and `Hatchling122` for 6, again unblocked after Tarpits' turn-9 attack.
- Turn 12: placed `Simosuchus20`; played `Gigantspinosaurus28` in Plains; `Hatchling121` and `Hatchling122` attacked for 2.
- Turn 13: `Triceratops50` blocked `Gorgonops116`, `Chungkingosaurus36` blocked and killed `Masiakasaurus62` with Spiked, and `Hatchling123` blocked `Armadillosuchus83` and died. No player damage.
- Turn 14: placed `Nodosaurus41`; cast `Overgrowth5`; `Hatchling121`, `Hatchling122`, and `Hatchling124` attacked for 3.
- Turn 16: placed `Nodosaurus42`; played `Dreadnoughtus2` in Plains. `Hatchling121`, `Hatchling122`, and `Hatchling124` were blocked by `Armadillosuchus83`, `Majungasaurus107`, and `Gorgonops116` and died; `Gorgonops116` also died, and `Hatchling125` was unblocked for 1.
- Turn 17: `Catastrophic Impact104` sent `Dreadnoughtus2` to Feeder's Tarpits before it could attack. Feeder's search chose `Simosuchus21` and `Simosuchus19` into Biomass.
- Turn 18: played `Chungkingosaurus35` in Scorched Earth; `Hatchling126` was blocked and killed by `Armadillosuchus83`.
- Turn 20: held `Shatter Armor33`; `Hatchling127` was blocked and killed by `Carnotaurus102`.
- Turn 21: `Gigantspinosaurus27` blocked `Armadillosuchus82` and died, leaving `Armadillosuchus82` at 1 HP.
- Turn 22: played `Apatosaurus31` in Tundra; declared no attackers.
- Turn 24: played `Stegosaurus59` in Tundra for 5; `Hatchling128`, `Hatchling130`, and `Hatchling131` attacked and were all blocked and killed by `Carnotaurus102`, `Armadillosuchus83`, and `Pulmonoscorpius112`. Keeping `Apatosaurus31` untapped preserved the Tundra defense.
- Turn 25: Tarpits cast `Shatter Armor103` on `Apatosaurus31`, setting its DEF to 0. `Apatosaurus31` blocked `Dire Wolf94` and killed it but took 4 damage (12 → 8 HP); `Dire Wolf92` was unblocked for 4, leaving Feeder at 6. `Stegosaurus59` stayed untapped to deter the surviving wolf.
- Turn 26: played `Simosuchus22` in Wetlands for 1. `Apatosaurus31` attacked unblocked in Tundra for 5 and its Crush trigger dealt 1 to `Dire Wolf92` (3 → 2 HP); Tarpits fell from 22 to 17. `Stegosaurus59` stayed back.
- Turn 27: blocked all five Tarpits attackers. `Triceratops50` and `Gigantspinosaurus28` double-blocked and killed `Carnotaurus102` while both survived; `Chungkingosaurus35` blocked `Armadillosuchus82` and Spiked killed it while Chungkingosaurus35 survived; `Chungkingosaurus36` blocked `Armadillosuchus83` and survived at 2 HP; `Hatchling129` blocked `Pulmonoscorpius112` and died; `Hatchling125` blocked `Majungasaurus107` and died. No damage got through.
- Turn 28: drew and played `Stygimoloch7` in Wetlands for 2. Attacked with `Simosuchus22`, `Apatosaurus31`, `Hatchling133`, `Hatchling135`, `Gigantspinosaurus28`, `Hatchling132`, and `Hatchling134`; kept `Stegosaurus59`, `Triceratops50`, and `Chungkingosaurus36` untapped. `Dire Wolf92` blocked `Apatosaurus31` and died; `Apatosaurus31` took 1 (8 → 7 HP), and its Crush trigger left `Masiakasaurus64` at 1 HP. The unblocked attackers dealt 8 (Simosuchus 1, Hatchlings133/135 2, Gigantspinosaurus28 3, Hatchlings132/134 2), leaving Tarpits at 9.
- Turn 29: `Chungkingosaurus35` blocked `Pulmonoscorpius112`; Spiked killed it while Chungkingosaurus35 survived unwounded. No player damage.
- Turn 30: drew `Argentinosaurus48` and kept both cards in hand. Declared all 14 untapped creatures. `Apatosaurus31`'s attack trigger killed the 1-HP `Masiakasaurus64`; Tarpits declared no blockers; the 26 unblocked damage won the game.

Feeder ended at 6 health with 16 creatures in play, all tapped from the final attack: `Chungkingosaurus36` (2 HP), `Triceratops50` (5 HP), `Gigantspinosaurus28` (3 HP), `Chungkingosaurus35` (3 HP), `Apatosaurus31` (7 HP), `Stegosaurus59` (6 HP), `Simosuchus22` (1 HP), `Stygimoloch7` (2 HP), and Hatchlings 132–139. It had `Shatter Armor33` and `Argentinosaurus48` in hand, 36 cards in deck, 10 cards in Biomass, 3 in the Tarpits, 0 in Exile, and 11 floating Biomass. `Overgrowth5` was active, giving 11 floating Biomass from 10 Biomass cards. The two `Chungkingosaurus` bodies produced 19 Hatchlings over the game (121–139); 11 died blocking or attacking and 8 survived.

Feeder's deck functioned as a defensive ramp-and-token deck. `Chungkingosaurus` supplied a stream of chump blockers and spare attackers, `Spiked` made blocking profitable, and `Apatosaurus31` plus `Stegosaurus59` stabilized Tundra after the Dire Wolves brought Feeder to 6. The turn-24 decision to play `Stegosaurus59` and hold `Apatosaurus31` for blocking, and the turn-28 decision to attack with Apatosaurus while keeping Stegosaurus and the Plains blockers back, allowed Feeder to stop every Tarpits attack on turns 27 and 29 and still win the race on turn 30. `Shatter Armor33` was never cast because Feeder spent its instant windows passing or blocking; the card was stranded in hand at game end.

## Tarpits Reclamation perspective

Tarpits kept its opening hand and opened strongly, using `Pulmonoscorpius112`, `Armadillosuchus83`, and `Gorgonops116` to deal 30 damage by turn 11 before Feeder's blockers stabilized.

- Turn 1: placed `Arthropleura98` as Biomass.
- Turn 3: placed `Oviraptor74`; played `Pulmonoscorpius112` in Scorched Earth.
- Turn 5: placed `Daeodon88`; played `Armadillosuchus83` in Plains; `Pulmonoscorpius112` attacked unblocked for 3.
- Turn 7: placed `Ceratosaurus77`; played `Gorgonops116` in Plains; `Pulmonoscorpius112` and `Armadillosuchus83` attacked unblocked for 5.
- Turn 9: placed `Ceratosaurus78`; opened a response window and cast `Tar Pit Sinkhole120` targeting `Nigersaurus8`, removing it before it could attack. `Armadillosuchus83`, `Pulmonoscorpius112`, and `Gorgonops116` attacked unblocked for 9.
- Turn 11: played `Masiakasaurus62` in Plains; placed `Starvation70`; the same three attackers were unblocked for 9, leaving Feeder at 14.
- Turn 13: placed `Consume the Weak84`; cast `Scent on the Wind71`, choosing `Majungasaurus107` from the revealed cards and sending the other three (`Symbiotic Parasite`, `Oviraptor`, and `Daeodon`) to the Tarpits. Played `Majungasaurus107` in Plains. Attacked with `Masiakasaurus62`, `Armadillosuchus83`, and `Gorgonops116`; Feeder blocked all three (`Triceratops50` on `Gorgonops116`, `Chungkingosaurus36` on `Masiakasaurus62`, and `Hatchling123` on `Armadillosuchus83`). `Masiakasaurus62` and `Hatchling123` died; no player damage.
- Turn 15: declared no attackers.
- Turn 16: blocked Feeder's attackers with `Armadillosuchus83` on `Hatchling121`, `Majungasaurus107` on `Hatchling122`, and `Gorgonops116` on `Hatchling124`. The Hatchlings and `Gorgonops116` died; `Hatchling125` was unblocked for 1.
- Turn 17: played `Carnotaurus102` in Plains; opened a response window and cast `Catastrophic Impact104` targeting `Dreadnoughtus2`. `Dreadnoughtus2` went to Feeder's Tarpits and Feeder searched `Simosuchus21` and `Simosuchus19` into Biomass. Tarpits declared no attackers.
- Turn 19: played `Armadillosuchus82` in Scorched Earth; declared no attackers.
- Turn 21: played `Dire Wolf94` in Tundra; attacked with `Armadillosuchus82` in Scorched Earth. `Gigantspinosaurus27` blocked and died, and `Armadillosuchus82` survived at 1 HP.
- Turn 23: played `Dire Wolf92` in Tundra, activating Pack Animal so both wolves had 4 ATK. `Dire Wolf94` attacked unblocked for 4, leaving Feeder at 10.
- Turn 25: opened a response window and cast `Shatter Armor103` on `Apatosaurus31`, setting its DEF to 0. Attacked with both Dire Wolves. `Apatosaurus31` blocked and killed `Dire Wolf94` but took 4 damage; `Dire Wolf92` went unblocked for 4, leaving Feeder at 6. `Dire Wolf94` died.
- Turn 27: played `Masiakasaurus64` in Tundra; attacked with `Pulmonoscorpius112`, `Armadillosuchus82`, `Armadillosuchus83`, `Majungasaurus107`, and `Carnotaurus102`. Feeder blocked everything; `Armadillosuchus82` and `Carnotaurus102` died, Feeder lost only `Hatchling125` and `Hatchling129`, and no player damage was dealt.
- Turn 29: played `Dire Wolf91` in Tundra. Attacked with `Pulmonoscorpius112` only; Feeder blocked with `Chungkingosaurus35`, whose Spiked killed `Pulmonoscorpius112` while surviving unwounded. No player damage.
- Turn 30: on Feeder's attack, `Apatosaurus31`'s trigger killed `Masiakasaurus64`; Unearthed sent the top two cards of Tarpits' deck to its Tarpits (deck 33 → 31, Tarpits 16 → 19). Tarpits declared no blockers, and the 26 unblocked damage ended the game.

Tarpits ended at 0 health with three creatures in play: `Armadillosuchus83` (2 HP, 2 ATK, 2 DEF, untapped in Plains), `Majungasaurus107` (4 HP, 3 ATK, 1 DEF, untapped in Plains), and tapped `Dire Wolf91` (2 HP, 3 ATK, 0 DEF in Tundra). It had no cards in hand, 31 cards in deck, 7 cards in Biomass (`Arthropleura98`, `Oviraptor74`, `Daeodon88`, `Ceratosaurus77`, `Ceratosaurus78`, `Starvation70`, `Consume the Weak84`), 19 cards in the Tarpits, 0 in Exile, and no floating Biomass. Its eight deployed losses were `Masiakasaurus62`, `Gorgonops116`, `Armadillosuchus82`, `Carnotaurus102`, `Dire Wolf94`, `Dire Wolf92`, `Pulmonoscorpius112`, and `Masiakasaurus64`. The reclamation plan never fired: `Majungasaurus107`'s activated ability was never used, no card was exiled, and neither Dire Wolf nor either Masiakasaurus was unearthed and replayed. `Starvation70` and `Consume the Weak84` became Biomass without resolving.

Tarpits' early curve was excellent: `Pulmonoscorpius112`, `Armadillosuchus83`, and `Gorgonops116` each attacked unblocked on turns 9 and 11 because Feeder's blockers were tapped or absent, and the two Dire Wolves plus `Shatter Armor103` cut Feeder to 6 on turn 25. The failure came after that. On turn 27 the attacks by `Carnotaurus102` and `Armadillosuchus82` were blocked in exchanges that killed both attackers for two Hatchlings, and on turn 29 only `Pulmonoscorpius112` attacked into `Chungkingosaurus35`. On turn 30 Tarpits left two untapped Plains blockers on the board and declared no blocks; even optimal blocks could have saved at most 7 of the 26 damage, so the game was already lost, but it was the second Tarpits game in a row in which its late defense should have forced more trades.

## Card value and balance notes

- **`Pulmonoscorpius112` was again Tarpits' damage leader.** It dealt 12 damage over four early unblocked attacks for 2 Biomass, then was killed by `Chungkingosaurus35`'s Spiked when it finally attacked into a prepared blocker on turn 29. This repeats the pattern from Tarpits vs Herd Guard: the cheap 3-ATK body is excellent while the opponent has no ready blocker, but fragile once `Spiked` or a ready defender appears. One game is not enough to call for a change; keep tracking it against decks that hold blockers.
- **`Gorgonops116` and `Armadillosuchus83` gave Tarpits its early 34 damage.** Gorgonops116 dealt 8 over turns 9 and 11, then died to a Hatchling block on turn 16. Armadillosuchus83 dealt 6 early and survived the whole game at 2 HP with 2 DEF, showing the Armadillosuchus damage-triggered DEF boost is meaningful when it is not forced to attack into Spiked. `Armadillosuchus82` in Scorched Earth had 4 ATK and traded with `Gigantspinosaurus27`, then was killed by Spiked on turn 27.
- **The Dire Wolf pair plus `Shatter Armor103` was Tarpits' best late sequence.** With Pack Animal active, both wolves attacked for 4 on turn 25. `Shatter Armor103` set `Apatosaurus31`'s DEF to 0 so the blocked wolf dealt 4 instead of 2; the other wolf went unblocked for 4 and put Feeder at 6. Tarpits still lost both wolves over turns 25 and 28 without killing `Apatosaurus31`, so the combo was a large tempo swing but not a lethal one. `Shatter Armor` is a 2-cost Instant that meaningfully changes a blocked exchange; it is worth watching whether it too often converts a safe block into a near-lethal one.
- **`Tar Pit Sinkhole120` and `Catastrophic Impact104` both did their tempo jobs.** `Tar Pit Sinkhole120` removed `Nigersaurus8` before it ever attacked, letting Tarpits' early creatures attack unblocked on turn 9. `Catastrophic Impact104` removed `Dreadnoughtus2` before it attacked, but gave Feeder two `Simosuchus` cards into Biomass (`Simosuchus21` and `Simosuchus19`), which Feeder later used as extra bodies and resource. Both cards were live and relevant; the Impact's two-card search compensates the target's controller and makes the card more of a tempo exchange than clean removal.
- **`Overgrowth5` was a modest ramp investment for Feeder.** At 4 cost on turn 14 it produced no immediate board presence, but it was still active on turn 30 and Feeder ended with 10 Biomass cards producing 11 floating. Feeder cast `Simosuchus22` and `Stygimoloch7` and kept `Shatter Armor33` available with that extra mana; the Phenomenon was not the deciding factor, but it was not dead either.
- **`Apatosaurus31` was Feeder's MVP.** For 7 Biomass it provided a 12-HP, 5-ATK, 2-DEF body, absorbed a Dire Wolf hit at 0 DEF and survived at 7 HP, and dealt 10 player damage across turns 26 and 30. Its attack trigger also killed `Masiakasaurus64` on the lethal turn and chipped `Dire Wolf92` and `Masiakasaurus64` earlier, while its Crush trigger made attacking into Tundra costly. It never used Reach because Tarpits had no flyers. This card looks like a strong stabilizer and should be tested against more pressure and against removal that can actually kill it.
- **`Chungkingosaurus` and `Nesting` were the defining engine of Feeder's board.** Two copies produced 19 1/1 Hatchlings over 30 turns; 11 died as blockers or attackers and eight survived. The Hatchlings dealt 19 damage themselves and repeatedly forced Tarpits to either spend blockers or let 1 damage through. This reinforces the earlier design question about `Chungkingosaurus` plus reusable Hatchlings having a lot of board presence for 2 Biomass; this game was long enough for the engine to matter heavily, so it should be watched in shorter games too.
- **`Spiked` was extremely strong defensively in this matchup.** `Chungkingosaurus35` killed `Armadillosuchus82` and `Pulmonoscorpius112` when blocking and survived both exchanges; `Chungkingosaurus36` traded damage with `Armadillosuchus83`; and `Triceratops50` plus `Gigantspinosaurus28` killed `Carnotaurus102` while both blockers survived. The prior Tarpits/Herd Guard game did not test Spiked; this one suggests blocking with Spiked bodies is a major deterrent against Tarpits' cheap attackers.
- **Tarpits' reclamation engine remains untested.** For the second Tarpits game in a row, `Majungasaurus`'s ability never activated, Exile stayed at 0, and no Unearthed creature was replayed. Tarpits reached 19 cards in its Tarpits by game end, mostly through `Scent on the Wind`, deaths, and `Unearthed`, but never converted that count into card advantage. This is now a recurring observation, not a one-game anomaly: the deck's late-game plan needs either a faster enabler or clearer piloting priority.

## Balance opinion

Feeder won at 6 health after Tarpits dealt 34 damage, so the game was close until the final two turns. Tarpits' cheap early curve was the strongest part of its deck: `Pulmonoscorpius112`, `Armadillosuchus83`, and `Gorgonops116` produced 26 of its 34 damage by turn 11. Feeder's recovery came from `Chungkingosaurus` Hatchlings, `Spiked` blockers, and the Tundra pair: `Apatosaurus31` plus `Stegosaurus59` stopped the Dire Wolves and dealt 14 combined damage afterward. The result supports Feeder Herbivores as a resilient midrange deck rather than a fast aggro deck; it needed 30 turns and the full Hatchling engine to get there.

The main balance questions from this game are (1) whether `Chungkingosaurus` plus `Nesting` produces too many free blockers/damage over a long game, (2) whether `Apatosaurus31` is too efficient at 7 cost given its 12 HP, 5 ATK, and recurring Crush damage, and (3) whether Tarpits' reclamation package is too slow or too hard to use, since it has now gone unused in two consecutive Tarpits games. None of these justifies a card change from one game. For future tests, swap seats and replay Feeder Herbivores vs Tarpits Reclamation several times, tracking (1) Hatchling count and damage from `Chungkingosaurus`, (2) how often `Apatosaurus31` survives a focused Tundra attack and how much damage its trigger deals, (3) how often `Spiked` kills an attacker for free, (4) whether `Majungasaurus` ever activates or Exile ever grows, and (5) whether Tarpits attacks or blocks differently when Feeder's Hatchlings are held back. Do not change cards from this single game.

---

# SUMMONING SICKNESS REIMPLEMENTED

All matches below this divider use the updated rule: dinosaurs enter untapped and can block immediately, but cannot attack on their entry turn without Haste.

# Carnivore Rush vs Spiked Herbivores: live agent test

Played locally on December 30, 2026 through the agent bridge harness in `/tmp/dinotcg-live`, with the validated 60-card decks in `sample-decks/`. Carnivore Rush was player one and moved first; Spiked Herbivores was player two. Two isolated persistent subagents made the decisions, with all judgments made by the C# engine. Turn numbers below are the engine's global turn numbers: Carnivore took the odd turns and Spiked took the even turns.

## Result

Carnivore Rush won on turn 13. Spiked began the final combat at 6 health while Carnivore was at 19. Spiked blocked `Terror Bird29` with `Gigantspinosaurus87` and `Kaprosuchus40` with `Gigantspinosaurus86`, then finished blocker declaration. Carnivore's four flying attackers — `Rhamphorhynchus1`, `Dimorphodon10`, `Archaeopteryx35`, and `Archaeopteryx33` — were unblocked and dealt `1 + 2 + 2 + 2 = 7` damage, killing Spiked from 6 with 1 overkill. The engine returned `playerOneWon`.

In the blocked exchanges, `Gigantspinosaurus87` and `Terror Bird29` destroyed each other, while `Gigantspinosaurus86` killed `Kaprosuchus40` and survived at 1 HP. No Phenomenon, Adaptation, or Instant resolved; the only non-dinosaur cards that left hand were placed as Biomass.

| Player | Starting health | Final health | Damage dealt | Creatures lost |
| --- | ---: | ---: | ---: | ---: |
| Carnivore Rush | 40 | 19 | 41 | 3 |
| Spiked Herbivores | 40 | 0 | 21 | 2 |

Carnivore's 41 damage includes 1 overkill on the lethal turn. Its damage came from `Dimorphodon10` (12), `Terror Bird29` (9), `Rhamphorhynchus1` (6), `Archaeopteryx35` (6), `Terror Bird31` (3), `Kaprosuchus40` (3), and `Archaeopteryx33` (2). Spiked's 21 damage came from `Aquilops115` (10), `Shunosaurus105` (6), `Stygimoloch65` (3), and `Gallimimus71` (2).

Carnivore's health progression was 40 → 38 (turn 4) → 35 (turn 6) → 32 (turn 8) → 26 (turn 10) → 19 (turn 12). Spiked's health progression was 40 → 37 (turn 3) → 31 (turn 5) → 25 (turn 7) → 17 (turn 9) → 6 (turn 11) → eliminated (turn 13). The engine applies damage without clamping health, so Spiked's raw total was −1 after the lethal 7; the table records eliminated health as 0, matching earlier reports.

## Changes from the previous gameplay test

- This was the first match below the divider and the first live test under the updated summoning-sickness rule: dinosaurs enter untapped and may block immediately, but cannot attack or pay tap-cost abilities on their entry turn without Haste.
- The rule change was directly relevant. `Stygimoloch66`, played on turn 6, could not attack that turn but blocked and traded with `Terror Bird31` on turn 7. `Gigantspinosaurus87` and `Gigantspinosaurus86`, played on turn 12, could not attack but both blocked on turn 13.
- No engine, card-data, or decklist changes were made between the Feeder/Tarpits test and this one beyond the divider rule. Carnivore Rush made its first documented live appearance in this file; Spiked Herbivores returned after its win over Sky Lane Pressure.
- The live directory was reset to `/tmp/dinotcg-live`, with channels `carnivore` and `spiked`. Both decks validated as 60 cards before launch. Launch used the filtered `/tmp/dinotcg-live/mappings-compatible.json`; no mapping source file was edited.
- Both pilots kept their opening hands. Spiked's pilot had no rejected actions. Carnivore's turn-1 `Rhamphorhynchus1` play and turn-13 attacker declaration were each submitted from main and logged `Action was rejected.`; `Rhamphorhynchus1` still appeared in play on the next observation, while the turn-13 attack had to be resubmitted after advancing to combat.

## Carnivore Rush perspective

Carnivore kept `Rhamphorhynchus1`, `Utahraptor44`, `Terror Bird31`, `Rhamphorhynchus3`, `Dimorphodon10`, `Archaeopteryx35`, and `Kaprosuchus39`. It placed five Biomass cards on turns 1, 3, 5, 7, and 9, then attacked on every turn from turn 3 onward.

- Turn 1: placed `Rhamphorhynchus3` as Biomass; played `Rhamphorhynchus1` in Wetlands; no attack.
- Turn 3: placed `Kaprosuchus39`; played `Dimorphodon10` in Wetlands; `Rhamphorhynchus1` and `Dimorphodon10` attacked unblocked for 3.
- Turn 5: placed `Utahraptor44`; played `Terror Bird31` in Wetlands with Haste; `Rhamphorhynchus1`, `Dimorphodon10`, and `Terror Bird31` attacked unblocked for 6.
- Turn 7: placed `Dimorphodon11`; migrated `Dimorphodon10` to Tundra; played `Terror Bird29` in Tundra with Haste; attacked with `Rhamphorhynchus1`, `Dimorphodon10`, `Terror Bird31`, and `Terror Bird29`. `Stygimoloch66` blocked `Terror Bird31`; the Spiked damage plus blocker damage killed `Terror Bird31`, and `Terror Bird31`'s Puncture killed `Stygimoloch66`. The other three attackers were unblocked for 6.
- Turn 9: placed `Dimorphodon9`; migrated `Dimorphodon10` and `Terror Bird29` back to Wetlands; played `Archaeopteryx35` in Wetlands with Haste; all four attackers were unblocked for 8.
- Turn 11: played `Kaprosuchus40` in Wetlands with Haste; attacked with all five ready creatures, using Grappler on `Stygimoloch65`. `Stygimoloch65` was tapped and could not block; all five attackers dealt 11 unblocked damage.
- Turn 13: drew `Archaeopteryx33`, tapped all five Biomass cards, and played it in Wetlands for 3, leaving 2 floating. Declared all six creatures. Spiked blocked `Terror Bird29` with `Gigantspinosaurus87` and `Kaprosuchus40` with `Gigantspinosaurus86`; the four flyers were unblocked for the lethal 7.

Carnivore ended at 19 health with four creatures in play, all tapped in Wetlands: `Rhamphorhynchus1` (1 HP), `Dimorphodon10` (1 HP), `Archaeopteryx35` (3 HP), and `Archaeopteryx33` (3 HP). It held `Guanlong21`, had 47 cards in deck, 2 floating Biomass, 5 cards in Biomass (`Rhamphorhynchus3`, `Kaprosuchus39`, `Utahraptor44`, `Dimorphodon11`, `Dimorphodon9`), 3 in the Tarpits (`Terror Bird31`, `Terror Bird29`, `Kaprosuchus40`), and 0 in Exile.

Carnivore's 26 flying damage came from `Dimorphodon10` (12), `Rhamphorhynchus1` (6), `Archaeopteryx35` (6), and `Archaeopteryx33` (2); its other 15 came from `Terror Bird31` (3), `Terror Bird29` (9), and `Kaprosuchus40` (3). `Dimorphodon10` and `Rhamphorhynchus1` each attacked on turns 3, 5, 7, 9, 11, and 13; the former's Frenzied obligation never forced it into a bad attack because Spiked had no flyer blockers. `Kaprosuchus40`'s turn-11 Grappler effect was the key tempo play of the game: it neutralized the only Wetlands blocker Spiked had and enabled an 11-damage alpha strike that put Spiked at 6. On turn 13, `Kaprosuchus40` lacked Puncture, so its 3 ATK dealt only 2 through `Gigantspinosaurus86`'s DEF 1; the blocker survived at 1 HP. Carnivore never used Prowler timing or resolved an Instant, and none of its flyers died.

## Spiked Herbivores perspective

Spiked kept `Kentrosaurus110`, `Aquilops115`, `Metabolic Overdrive85`, `Styracosaurus96`, `Stygimoloch65`, `Gigantspinosaurus87`, and `Gigantspinosaurus86`. It placed Biomass on turns 2, 4, 6, 8, and 10, attacked on every even turn from turn 4 through turn 12, and held back no attackers until the final defense.

- Turn 2: placed `Metabolic Overdrive85`; played `Aquilops115` in Plains; no attack.
- Turn 4: placed `Reinforce80`; played `Stygimoloch65` in Plains; `Aquilops115` attacked unblocked for 2, getting +1 ATK from the other Plains Herbivore.
- Turn 6: placed `Kentrosaurus110`; played `Stygimoloch66` in Wetlands; `Aquilops115` and `Stygimoloch65` attacked unblocked for 3.
- Turn 8: placed `Styracosaurus96`; played `Shunosaurus105` in Tundra; `Aquilops115` and `Stygimoloch65` attacked unblocked for 3.
- Turn 10: placed `Shunosaurus107`; migrated `Stygimoloch65` to Wetlands; played `Gallimimus71` in Plains with Haste; `Aquilops115`, `Gallimimus71`, and `Shunosaurus105` attacked unblocked for 6. `Gallimimus71`'s Feeder trigger would add 1 floating Biomass on turn 12.
- Turn 12: drew `Osteoderm Armor90`; placed no Biomass. With 6 floating Biomass — the five Biomass cards plus the 1 from `Gallimimus71` — it played `Gigantspinosaurus87` and `Gigantspinosaurus86` in Wetlands. It then attacked with `Shunosaurus105`, `Aquilops115`, `Gallimimus71`, and `Stygimoloch65`; all four were unblocked for 7, leaving Carnivore at 19. The two Gigantspinosaurus copies stayed untapped for defense.
- Turn 13: all four surviving non-Gigantspinosaurus creatures were tapped from the turn-12 attack, leaving only `Gigantspinosaurus87` and `Gigantspinosaurus86` available to block. Spiked blocked `Terror Bird29` with `Gigantspinosaurus87` and `Kaprosuchus40` with `Gigantspinosaurus86`; neither blocker had Reach, so all four flyers were unblocked and dealt 7 lethal damage. `Gigantspinosaurus87` dealt 3 through Puncture to `Terror Bird29` after Spiked dealt 2, but died to `Terror Bird29`'s Puncture; `Gigantspinosaurus86` likewise killed `Kaprosuchus40` with Spiked plus Puncture and survived at 1 HP after taking 2 non-Puncture damage through DEF.

Spiked was eliminated with five creatures surviving, all tapped: `Aquilops115` (1 HP, Plains), `Stygimoloch65` (2 HP, Wetlands), `Shunosaurus105` (6 HP, Tundra), `Gallimimus71` (4 HP, Plains), and `Gigantspinosaurus86` (1 HP, Wetlands). It held `Osteoderm Armor90`, had 47 cards in deck, no floating Biomass, 5 cards in Biomass (`Metabolic Overdrive85`, `Reinforce80`, `Kentrosaurus110`, `Styracosaurus96`, `Shunosaurus107`), 2 in the Tarpits (`Stygimoloch66`, `Gigantspinosaurus87`), and 0 in Exile. Its deployed losses were `Stygimoloch66` and `Gigantspinosaurus87`.

Spiked's early curve was effective: `Aquilops115` attacked for 2 on turns 4, 6, 8, 10, and 12, and `Shunosaurus105` and `Gallimimus71` added 8 more from turn 10 onward. `Stygimoloch66`'s turn-7 block traded with the 3-cost `Terror Bird31`, with Spiked and its 1 ATK combining for the kill. The defensive failure was structural rather than a missed keyword: its planned `Gigantspinosaurus` pair entered on turn 12 and blocked on turn 13 under the updated rule, but neither could block Flying attackers, and every other Spiked creature was tapped from its own attack. The deck's two `Diplodocus` cards, its only Reach creatures, never entered play. `Metabolic Overdrive85`, `Reinforce80`, and `Osteoderm Armor90` were never cast.

## Card value and balance notes

- **Flying decided the game.** `Rhamphorhynchus1`, `Dimorphodon10`, `Archaeopteryx35`, and `Archaeopteryx33` dealt 26 of Carnivore's 41 damage and all 7 lethal damage. Spiked's only blockers on the final turn were the two `Gigantspinosaurus` copies, which have no Reach, so the entire flying board was unblocked. Spiked's only Reach cards are two 6-cost `Diplodocus`, neither of which was drawn. One game does not establish that Spiked's Reach count is too low, but this is the first matchup where Flying invalidated most of Spiked's defensive keywords.
- **`Dimorphodon10` was Carnivore's damage leader.** For 2 Biomass it attacked immediately with Haste and dealt 12 damage over six unblocked attacks at 2 ATK each. Frenzied forced an attack every turn, but with no Reach opponent that restriction was pure upside. Its Flying, Haste, and 2 ATK for 2 cost are a strong package against any deck that cannot answer it.
- **`Rhamphorhynchus1` was efficient and untouchable.** The 1-cost flyer attacked on every Carnivore turn from turn 3 and dealt 6 total damage without ever being at risk; its +1 damage to Aquatic dinosaurs never applied. Its value came from cheap, evasive, repeated chip damage.
- **Carnivore's Haste and Grappler package converted the midgame.** `Terror Bird29` dealt 9 damage across turns 7, 9, and 11 and killed `Gigantspinosaurus87` when blocked. `Archaeopteryx35` contributed 6 damage after entering on turn 9, and `Archaeopteryx33` contributed the final 2. `Kaprosuchus40` dealt 3 and, more importantly, Grappled `Stygimoloch65` on turn 11 so that Spiked had no legal Wetlands blocker for an 11-damage attack. Its lack of Puncture then left `Gigantspinosaurus86` alive at 1 HP on turn 13.
- **`Aquilops115` was Spiked's best damage per cost.** The 1-cost creature attacked for 2 damage on five consecutive even turns, totaling 10, because Spiked always had another Herbivore in Plains (`Stygimoloch65`, then `Gallimimus71`). It was never challenged in Plains and never blocked. This is a strong cheap attacker whose damage rivals much more expensive creatures.
- **`Shunosaurus105` dealt 6 damage but was in the wrong biome to defend.** For 4 Biomass it attacked on turns 10 and 12 for 3 each and survived untouched at full 6 HP, but it sat in Tundra while Carnivore's attackers were in Wetlands, and it was tapped on turn 13 from its own attack. Its Crush and Spiked keywords never entered a block. `Gallimimus71` added 2 damage, attacked immediately with Haste on turn 10, and produced 1 Biomass from Feeder on turn 12; its Runner ability was not used.
- **The new blocking rule made Spiked's cheap blockers matter, but Spiked's keywords still arrived too late.** `Stygimoloch66` entered on turn 6, could not attack, and immediately blocked and traded with `Terror Bird31` on turn 7. `Gigantspinosaurus87` and `86` entered on turn 12, could not attack, and blocked on turn 13: Spiked plus Puncture allowed them to kill `Terror Bird29` and `Kaprosuchus40`, though `Gigantspinosaurus87` died to Puncture and the pair could not interact with flyers. Their “cannot be Grappled” text was not tested, and `Crush` on `Stygimoloch`/`Shunosaurus` never mattered because they attacked only unblocked players.
- **Spiked's non-creature tools never resolved.** `Metabolic Overdrive85` and `Reinforce80` became early Biomass, `Osteoderm Armor90` was drawn on turn 12 and held, and no Instant, Adaptation, or Phenomenon was cast. `Kentrosaurus110` and `Styracosaurus96` also went to Biomass. The deck therefore won the damage race partly without using its repair, healing, arming, or Reach tools; any evaluation of those cards from this game would be empty.

## Balance opinion

Carnivore Rush won at 19 health while dealing 41 damage, but the race was closer than the final health margin suggests: Spiked had Carnivore at 26 after turn 10 and at 19 after turn 12, and it was only 6 health when the final attack began. Carnivore's edge was structural — 26 of its 41 damage came from flyers, and Spiked never had a Reach creature or flyer in play. The two `Gigantspinosaurus` copies were a sensible late defense and, thanks to the updated rule, were allowed to block immediately on turn 13, but they could not block any of the four flyers. At 6 health Spiked could not survive 7 unblocked damage, and its own turn-12 attack had tapped the rest of its board.

The main balance question is whether Spiked Herbivores has enough early interaction with Flying. Its only Reach cards are two 6-cost `Diplodocus`, and none appeared; meanwhile Carnivore's 1–3 cost flying package produced 26 damage. Spiked's `Spiked` and `Puncture` keywords did real work when its blockers finally arrived, killing `Terror Bird29` and `Kaprosuchus40`, but those keywords cannot answer a flyer. This is one game and no card should change from it; it does suggest that future tests should specifically measure how often Spiked sees Reach before a flying deck reaches lethal, and whether the new untapped-entry blocking rule is enough compensation for slower defensive decks.

For future tests, swap seats and replay Carnivore Rush vs Spiked Herbivores several times, tracking (1) how much damage Carnivore's flyers deal and whether `Diplodocus` or another Reach creature ever appears, (2) how often `Dimorphodon` and `Rhamphorhynchus` attack unblocked and how much their low cost contributes, (3) whether `Aquilops` repeats its 2-damage attacks when another Herbivore remains in Plains, (4) how often `Kaprosuchus` Grappler suppresses a declared blocker, and (5) whether `Osteoderm Armor`, `Metabolic Overdrive`, `Reinforce`, and `Kentrosaurus`/`Styracosaurus` are actually cast when Spiked draws them. Do not change cards from this single game.

# Poison Attrition vs Herd Blitz: live agent test

Played locally on December 30, 2026 through the agent bridge harness in `/tmp/dinotcg-live`, with the validated 60-card decks in `sample-decks/`. Poison Attrition was player one; Herd Blitz was player two and moved first. Two isolated persistent subagents made the decisions, with all judgments made by the C# engine. Turn numbers below are the engine's global turn numbers: Herd Blitz took the odd turns and Poison Attrition took the even turns.

## Result

**Herd Blitz (`playerTwo`) won on turn 15.** Herd began the final combat at 39 health while Poison was at 11. Poison blocked `Sinoceratops88` with `Allosaurus19` and `Dryosaurus98` with `Dilophosaurus58`. The five unblocked attackers were `Stygimoloch68` (1), `Gallimimus71` (1), `Sinoceratops89` (4 after migrating), `Aquilops117` (2 while attacking beside another Tundra Herbivore), and `Woolly Rhinoceros109` (3), for exactly 11 lethal damage. The engine returned `{"outcome":"playerTwoWon","detail":null}`.

In the blocked exchanges, `Sinoceratops88` and `Allosaurus19` destroyed each other: `Sinoceratops88`'s Puncture dealt 3 through `Allosaurus19`'s 1 DEF, while `Allosaurus19` dealt 4 through `Sinoceratops88`'s 1 DEF. `Dryosaurus98` dealt 2 through `Dilophosaurus58`'s 0 DEF and killed it, while `Dilophosaurus58` dealt 2 back and left `Dryosaurus98` at 1 HP. The two `Dilophosaurus58`/`Allosaurus19` deaths and the death of `Sinoceratops88` happened in the same combat step as the lethal damage.

| Player | Starting health | Final health | Damage dealt | Creatures lost |
| --- | ---: | ---: | ---: | ---: |
| Poison Attrition | 40 | 0 | 1 | 3 |
| Herd Blitz | 40 | 39 | 40 | 2 |

Herd's 40 damage came from `Sinoceratops88` (13), `Sinoceratops89` (7), `Woolly Rhinoceros109` (6), `Stygimoloch68` (5), `Gallimimus71` (4), `Aquilops117` (4), and `Hypsilophodon61` (1). Poison's 1 damage came from `Pulmonoscorpius35`.

Poison's health progression was 40 → 39 (turn 3) → 38 (turn 5) → 33 (turn 7) → 29 (turn 9) → 24 (turn 11) → 11 (turn 13) → eliminated (turn 15). Herd's health was 40 until turn 8, when `Pulmonoscorpius35` dealt 1; Herd then stayed at 39 for the rest of the game. The lethal attack had no overkill.

## Changes from the previous gameplay test

- No engine rules, card data, or decklists changed between the Carnivore/Spiked test and this test. Herd Blitz made its first documented live appearance in this file; Poison Attrition returned after its win over Herd Guard.
- The live directory was reset to `/tmp/dinotcg-live` with channels `poison` and `herd`. Both decks validated as 60 cards before launch. Launch used the filtered `/tmp/dinotcg-live/mappings-compatible.json`; no mapping source file was edited.
- Seat order was unusual here: Herd Blitz was player two but moved first and drew on its second and later turns; Herd took turns 1, 3, 5, 7, 9, 11, 13, and 15, while Poison took turns 2, 4, 6, 8, 10, 12, and 14.
- Both pilots kept their opening hands. Four submitted commands were rejected: on turn 5 Herd tried to play `Sinoceratops88` during the response window and then tried to advance the phase from that response window; on turn 6 Poison tried to pass priority from its Main Phase; and on turn 12 Poison tried to declare attackers from its Main Phase. Each was corrected and no engine action was guessed or manually overridden.
- No Phenomenon, Adaptation, or Instant resolved. Poison's only drawn support cards were `Toxic Spores43` and `Metabolic Overdrive25`, both placed as Biomass. Herd placed `Emergency Composting115` as Biomass and kept `Woolly Rhinoceros108` in hand at the end.

## Poison Attrition perspective

Poison kept `Carnotaurus29`, `Oviraptor8`, `Megalania14`, `Metabolic Overdrive25`, `Pulmonoscorpius35`, `Troodon50`, and `Carnotaurus28`. It placed five Biomass cards on turns 2, 4, 6, 8, and 10, deployed six creatures over the game, and dealt only 1 player damage.

- Turn 2: drew `Allosaurus19`; placed `Carnotaurus29` as Biomass; no attack.
- Turn 4: drew `Toxic Spores43`; placed `Carnotaurus28` as Biomass; played `Pulmonoscorpius35` in Plains.
- Turn 5: blocked Herd's `Hypsilophodon61` with `Pulmonoscorpius35`. Neither dinosaur took damage despite `Pulmonoscorpius`'s Puncture and `Hypsilophodon`'s 1 DEF; `Stygimoloch68` went unblocked for 1.
- Turn 6: drew `Dilophosaurus60`; placed `Oviraptor8` as Biomass; played `Dilophosaurus60` in Plains; declared no attackers. Its `passPriority` attempt from Main was rejected before the play.
- Turn 7: blocked `Gallimimus71` with `Pulmonoscorpius35` and `Hypsilophodon61` with `Dilophosaurus60`. `Dilophosaurus60` dealt 2 and killed `Hypsilophodon61` (which had fallen to 0 DEF after `Sinoceratops88` migrated out of Plains); `Hypsilophodon61` dealt 0 back. `Pulmonoscorpius35` and `Gallimimus71` again dealt no damage to each other. Unblocked `Sinoceratops88` (4) and `Stygimoloch68` (1) dealt 5.
- Turn 8: drew `Dilophosaurus58`; placed `Toxic Spores43` as Biomass; played `Dilophosaurus58` in Plains; `Pulmonoscorpius35` attacked unblocked for 1, Herd's only damage taken.
- Turn 9: `Stygimoloch68` attacked into `Dilophosaurus58`. Crush reduced `Dilophosaurus58`'s DEF from 1 to 0 for the rest of the game; `Stygimoloch68` took 1 (2 → 1 HP), `Dilophosaurus58` took 1 (3 → 2 HP), and both survived. Unblocked `Sinoceratops88` (3) and `Gallimimus71` (1) dealt 4.
- Turn 10: drew `Chungkingosaurus38`; placed `Metabolic Overdrive25` as Biomass; played `Allosaurus19` in Plains; declared no attackers.
- Turn 11: blocked `Woolly Rhinoceros109` with `Allosaurus19`. `Woolly Rhinoceros109`'s Puncture dealt 3 (Allosaurus 6 → 3 HP) and `Allosaurus19` dealt 3 through 2 DEF (Woolly 6 → 3 HP); both survived. Unblocked `Sinoceratops88` (3), `Stygimoloch68` (1), and `Gallimimus71` (1) dealt 5.
- Turn 12: drew `Simosuchus21`; tapped all five Biomass cards and played `Megalania14` in Plains. After its main-phase attack declaration was rejected, it advanced to combat and attacked with `Pulmonoscorpius35`; `Sinoceratops89` blocked. `Pulmonoscorpius35`'s Puncture dealt 1 (Sinoceratops 4 → 3 HP), applied 1 Poison Counter, and gave it −1 ATK through turn 13. `Sinoceratops89` dealt 2 and killed `Pulmonoscorpius35`, which went to Poison's Tarpits.
- Turn 13: all Herd attackers were in Wetlands or Scorched Earth while Poison's creatures were in Plains, so Poison had no legal blocker and declared none. Six unblocked attackers dealt 13.
- Turn 14: drew `Kentrosaurus52`; played `Chungkingosaurus38` in Scorched Earth for 2; migrated `Allosaurus19` to Scorched Earth and both `Megalania14` and `Dilophosaurus60` to Wetlands; declared no attackers.
- Turn 15: blocked `Sinoceratops88` with `Allosaurus19` and `Dryosaurus98` with `Dilophosaurus58`; took 11 unblocked damage and was eliminated while both blockers died.

Poison ended at 0 health with three untapped survivors: `Dilophosaurus60` (3 HP, Wetlands), `Megalania14` (4 HP, Wetlands), and `Chungkingosaurus38` (3 HP, Scorched Earth). It held `Troodon50`, `Simosuchus21`, and `Kentrosaurus52`; had 46 cards in deck, 5 cards in Biomass (`Carnotaurus29`, `Carnotaurus28`, `Oviraptor8`, `Toxic Spores43`, `Metabolic Overdrive25`) all tapped, 3 in the Tarpits (`Pulmonoscorpius35`, `Allosaurus19`, `Dilophosaurus58`), 0 in Exile, and 0 floating Biomass.

Poison's plan never came online. Both `Carnotaurus` copies were placed as early Biomass because the Tarpits were empty and neither ever received its discount. `Pulmonoscorpius35` was the only creature to deal player damage and the only source of a Poison Counter; `Dilophosaurus`'s 2-Biomass activated ability was never used. `Megalania14` cost 5 on turn 12 and never attacked. `Chungkingosaurus38` arrived on turn 14 and was killed in turn-15 combat before Poison had another Upkeep. Poison also had no answer to Herd's lane switching: it had no blocker in Wetlands or Scorched Earth on turn 13, and on turn 15 its two Wetlands creatures had no Herd attacker left in that biome to block after Herd moved four creatures to Tundra and `Woolly Rhinoceros109` to Plains.

## Herd Blitz perspective

Herd kept `Woolly Rhinoceros109`, `Stygimoloch68`, `Plateosaurus107`, `Hypsilophodon61`, `Hypsilophodon63`, `Megaloceros74`, and `Protoceratops112`. It attacked on every turn from turn 3 onward and dealt increasing damage as its cheap Herd bodies multiplied.

- Turn 1: placed `Hypsilophodon63` as Biomass; played `Hypsilophodon61` in Plains; no attack.
- Turn 3: drew `Sinoceratops88`; placed `Megaloceros74` as Biomass; played `Stygimoloch68` in Plains; `Hypsilophodon61` attacked unblocked for 1.
- Turn 5: drew `Emergency Composting115`; placed `Protoceratops112` as Biomass; played `Sinoceratops88` in Plains. `Hypsilophodon61` had 1 DEF from Herd while `Sinoceratops88` shared Plains; `Pulmonoscorpius35` blocked it and no damage was dealt in either direction. `Stygimoloch68` was unblocked for 1.
- Turn 7: drew `Gallimimus71`; placed `Plateosaurus107` as Biomass; played `Gallimimus71` in Plains with Haste. Migrated `Sinoceratops88` to Scorched Earth for +1 ATK, making it a 4-ATK attacker. `Sinoceratops88` was unblocked for 4, `Hypsilophodon61` was blocked by `Dilophosaurus60` and died, `Stygimoloch68` was unblocked for 1, and `Gallimimus71` was blocked by `Pulmonoscorpius35` with no damage either way. `Hypsilophodon61` went to Herd's Tarpits.
- Turn 9: drew `Aquilops117`; placed `Emergency Composting115` as Biomass; played `Woolly Rhinoceros109` in Plains; migrated `Gallimimus71` to Wetlands. `Sinoceratops88` was unblocked for 3, `Stygimoloch68` was blocked by `Dilophosaurus58` (Crush lowered its DEF to 0; both survived at 1 and 2 HP respectively), and `Gallimimus71` was unblocked for 1.
- Turn 11: drew `Sinoceratops89`; played `Sinoceratops89` and `Aquilops117` in Plains; migrated `Stygimoloch68` to Wetlands. `Stygimoloch68`, `Gallimimus71`, and `Sinoceratops88` were unblocked for 1, 1, and 3. `Woolly Rhinoceros109` was blocked by `Allosaurus19`; Puncture dealt 3 to Allosaurus, Allosaurus dealt 3 to Woolly, and both survived at 3 HP.
- Turn 13: drew `Dryosaurus98`; played it in Plains; migrated `Woolly Rhinoceros109` to Scorched Earth and both `Sinoceratops89` and `Aquilops117` to Wetlands. `Sinoceratops89` lost 1 ATK to `Pulmonoscorpius35` until the end of this turn and gained 1 from migrating, netting 3 ATK; `Aquilops117` got its +1 attacking bonus from another Wetlands Herbivore. All six attackers were unblocked: `Stygimoloch68` 1, `Gallimimus71` 1, `Sinoceratops88` 3, `Woolly Rhinoceros109` 3, `Sinoceratops89` 3, and `Aquilops117` 2 for 13. `Dryosaurus98` could not attack.
- Turn 15: drew `Woolly Rhinoceros108` and kept it. Migrated `Stygimoloch68`, `Gallimimus71`, `Sinoceratops89`, and `Aquilops117` from Wetlands to Tundra, and `Woolly Rhinoceros109` from Scorched Earth to Plains. Attacked with all seven ready creatures; Poison blocked `Sinoceratops88` with `Allosaurus19` and `Dryosaurus98` with `Dilophosaurus58`, and the five unblocked attackers dealt exactly 11 lethal damage.

Herd finished at 39 health with six surviving creatures, all tapped: `Stygimoloch68` (1 HP, Tundra), `Gallimimus71` (4 HP, Tundra), `Sinoceratops89` (3 HP, Tundra, with 1 Poison Counter), `Aquilops117` (1 HP, Tundra), `Woolly Rhinoceros109` (3 HP, Plains), and `Dryosaurus98` (1 HP, Plains). It held `Woolly Rhinoceros108`, had 46 cards in deck, 5 cards in Biomass (`Hypsilophodon63`, `Megaloceros74`, `Protoceratops112`, `Plateosaurus107`, `Emergency Composting115`) all tapped, 2 in the Tarpits (`Hypsilophodon61`, `Sinoceratops88`), 0 in Exile, and 1 floating Biomass.

Herd's curve and lane switching carried the game. `Gallimimus71` attacked from turn 7 onward and, because it untapped before each of Herd's Main Phases, its Feeder trigger added 1 Biomass on turns 9, 11, 13, and 15. That extra Biomass helped pay for `Sinoceratops89`, `Aquilops117`, `Dryosaurus98`, and the five migrations on the lethal turn. Herd's own Herd bonus also proved positional: `Hypsilophodon61` had 1 DEF while `Sinoceratops88` was beside it, then dropped to 0 DEF when `Sinoceratops88` migrated away on turn 7, allowing `Dilophosaurus60` to kill it.

## Card value and balance notes

- **`Sinoceratops` was the engine of Herd's damage.** The two copies dealt 20 of Herd's 40 damage. `Sinoceratops88` dealt 13 over turns 7, 9, 11, and 13, and on the final turn its Puncture dealt 3 through `Allosaurus19`'s DEF to destroy it. `Sinoceratops89` survived the single Poison Counter from `Pulmonoscorpius35`, hit for 3 on turn 13 despite the temporary −1 ATK, and hit for 4 on turn 15 after migrating. A 3-cost 3/1/4 with Herd, Puncture, and a migration attack bonus is a lot of rate for the cost; one game does not justify a change, but this pair should be tracked in every Herd Blitz match.
- **`Gallimimus71` was Herd's quiet resource engine.** For 3 Biomass it attacked on every Herd turn from turn 7 onward, dealt 4 unblocked damage (it was blocked once), and produced 1 extra Biomass on each of Herd's turns 9, 11, 13, and 15 with Feeder. It also has Haste and survived all game at 4 HP. Feeder effectively refunded a third of its cost every turn while it kept attacking, and on turn 15 that extra Biomass paid for one of the five migrations that repositioned the fatal attack. This is the most likely card to watch alongside `Sinoceratops`.
- **Herd's cheap Herd bodies converted small edges into a 40-damage clock.** `Stygimoloch68` dealt 5 damage across five attacks and survived at 1 HP; its Crush on turn 9 left `Dilophosaurus58` at permanent 0 DEF, which let `Dryosaurus98` kill it on turn 15. `Aquilops117` dealt 4 over two attacks for 1 Biomass because another Tundra Herbivore was always present. `Hypsilophodon61` dealt the first point on turn 3. Nothing in the deck needed a support spell: the only non-creature card Herd saw, `Emergency Composting115`, went to Biomass, its only card left in hand was `Woolly Rhinoceros108`, and Herd still won at 39 health with no tricks.
- **The Herd DEF bonus is powerful but fragile when the herd splits.** `Hypsilophodon61` had 1 DEF on turn 5 because it shared Plains with `Sinoceratops88`. After `Sinoceratops88` migrated to Scorched Earth on turn 7, `Hypsilophodon61` fell to 0 DEF and died to `Dilophosaurus60`. Herd's lane switching won the game, but it also showed that the Herd bonus can disappear at exactly the moment a small Herd body needs to block. This is a real positional tradeoff, not a rules problem.
- **Poison Attrition never reached its payoff.** Poison dealt 1 player damage, placed one Poison Counter all game, and never triggered Bleeding. `Pulmonoscorpius35` was the only functioning poison source: it attacked for 1 on turn 8 and applied Puncture plus Venomous 1 to `Sinoceratops89` on turn 12, but died in the exchange. `Dilophosaurus`'s activated ability was never used despite two copies reaching play; the deck spent its Biomass on bodies and had none spare to activate them. Both `Carnotaurus` copies became early Biomass because neither Tarpits discount was active. Poison's curve of `Pulmonoscorpius` turn 4, `Dilophosaurus` turns 6 and 8, `Allosaurus` turn 10, `Megalania` turn 12, and `Chungkingosaurus` turn 14 was too slow against Herd's seven-attack clock, and its turn-14 migration left only two blockers in the lanes Herd attacked on turn 15.
- **Engine observation: blocker-side Puncture did not apply.** On turn 5 `Pulmonoscorpius35` blocked `Hypsilophodon61` and on turn 7 it blocked `Gallimimus71`; both exchanges dealt no damage to either side, even though both attackers had 1 DEF and `Pulmonoscorpius` has Puncture. As an attacker on turn 12, the same `Pulmonoscorpius35` correctly dealt 1 through `Sinoceratops89`'s DEF. `TCGRules.md` section 8.3 says Puncture ignores DEF without restricting it to attacking. Inspection of `combat/CombatResolver.cs` confirms that `GetBlockerDamage` calculates blocker ATK minus attacker DEF without checking the blocker's Puncture. This is a rules-implementation defect, not a balance result; no engine files were edited for this report. Fixing it would have added 1 nonlethal damage to `Hypsilophodon61` on turn 5 and 1 to `Gallimimus71` on turn 7, which would not have changed the winner.
- **Herd's tricks and Poison's support suite remain untested.** Herd resolved no Instants or Adaptations and its `Emergency Composting` went to Biomass; `Alpha`, `Crushing Weight`, `Shatter Armor`, `Adrenaline Surge`, `Evasive Maneuver`, `Tectonic Shift`, and `Cornered Beast` never appeared. Poison resolved no support either. The result therefore measures the creature curves and Herd's lane movement, not the matchup's interaction tools.

## Balance opinion

Herd Blitz won at 39 health while dealing exactly 40 damage, with Poison dealing 1. That is a lopsided result: Herd attacked on every turn from turn 3, found an unblocked lane on turns 13 and 15, and never needed a non-creature card. Poison's plan of stacking Poison Counters and Bleeding never began to function in this game — it got one counter, never used `Dilophosaurus`'s ability, and could not cover Herd's shifted lanes. The immediate balance watch items are `Sinoceratops` (20 damage from two 3-cost bodies, with migration growth and Puncture) and `Gallimimus` (repeated 1-damage attacks plus four extra Biomass from Feeder for 3 cost). Neither should be changed from a single game, and Herd's success here was helped by Poison's unusually passive start and poor lane coverage.

Poison Attrition needs a faster route to its poison engine or better early lane defense; this game is evidence that its current curve can fall too far behind before `Dilophosaurus` activations or the first Poison Counter matter. For future tests, swap seats and replay this matchup several times, tracking (1) how many Poison Counters are placed and whether any dinosaur reaches three, (2) how often `Dilophosaurus`'s activated ability is actually used, (3) whether the blocker-side Puncture defect is fixed and how much extra damage that adds, (4) how often Herd attacks an undefended biome after migrating, (5) how much damage `Sinoceratops` and `Gallimimus` produce across matches, and (6) whether either deck resolves any Instant, Adaptation, or Phenomenon. Do not change cards from this single game.

---

# Support cards can have two in a deck, draw 2 per turn instead of 1

# Tundra Ice Age Tempo Control vs Wetlands Tide: live agent test

Played locally on December 30, 2026 through the agent bridge harness in `/tmp/dinotcg-live-tundra-wetlands`, with the validated 60-card decks in `sample-decks/`. Tundra Ice Age Tempo Control (`tempo-control.json`) was player one; Wetlands Tide (`wetlands-tide.json`) was player two and moved first. Two isolated persistent subagents made the decisions, with all judgments made by the C# engine. Turn numbers below are the engine's global turn numbers: Wetlands Tide took the odd turns 1, 3, 5, 7, 9, 11, and 13, and Tundra took the even turns 2, 4, 6, 8, 10, and 12.

## Result

**Wetlands Tide (`playerTwo`) won on turn 13.** Wetlands began the final combat at 14 health while Tundra was at 1. Tundra had four creatures in play, but all four were tapped from its turn-12 attack, so it had no blocker. Wetlands attacked with all seven ready creatures: `Xiphactinus85` (3), `Anomalocaris75` (3), `Ichthyosaurus80` (2), `Ichthyosaurus81` (2), `Hibbertopterus102` (4), `Castoroides88` (2), and `Oxalaia107` (5). All seven were unblocked for 21 damage, killing Tundra from 1 health with 20 overkill. The engine returned `{"outcome":"playerTwoWon","detail":null}`. Wetlands finished at 14 health.

Wetlands lost only `Xiphactinus83`, which Tundra sent to the Tarpits with `Catastrophic Impact49` on turn 8. Tundra lost both `Smilodon15` and `Smilodon16` in blocks: `Castoroides88` killed `Smilodon15` on turn 10, and `Oxalaia107` killed `Smilodon16` on turn 12. Both blockers survived, at 1 HP and 3 HP respectively.

| Player | Starting health | Final health | Damage dealt | Creatures lost |
| --- | ---: | ---: | ---: | ---: |
| Tundra Ice Age Tempo Control | 40 | 0 | 26 | 2 |
| Wetlands Tide | 40 | 14 | 60 | 1 |

Tundra's 26 damage came from `Terror Bird28` (9), `Smilodon15` (6), `Smilodon16` (3), `Woolly Rhinoceros38` (3), `Terror Bird27` (3), and `Archaeopteryx23` (2). Wetlands' 60 damage came from `Xiphactinus85` (13), `Anomalocaris75` (12), `Xiphactinus83` (10), `Ichthyosaurus80` (8), `Oxalaia107` (5), `Hibbertopterus102` (4), `Castoroides88` (4), and `Ichthyosaurus81` (4).

Tundra's health progression was 40 → 37 (turn 3) → 34 (turn 5) → 21 (turn 7) → 13 (turn 9) → 1 (turn 11) → eliminated (turn 13). Wetlands' health progression was 40 → 34 (turn 6) → 28 (turn 8) → 25 (turn 10) → 14 (turn 12). The engine applies damage without clamping health, so Tundra's raw total was −20 after the lethal 21; the table records eliminated health as 0.

## Changes from the previous gameplay test

- This was the first match below the new support/draw divider. It used the updated rules: each support card is limited to two copies, each player draws two cards per turn (the first player draws one on turn 1), and dinosaurs still enter untapped with summoning sickness as established by the previous divider.
- The draw change was live from the first turn. Wetlands Tide, as player two, moved first, drew one card on turn 1, and drew two cards on each of turns 3, 5, 7, 9, 11, and 13. Tundra drew two cards on each of its turns 2, 4, 6, 8, 10, and 12. The two-copy support limit did not change either list, because all support cards in both decks are singletons.
- Beyond the rule update represented by the divider above, no engine rules, card data, or decklists changed for this test. Tundra Ice Age Tempo Control made its first documented live appearance in this file; Wetlands Tide returned after its win over Herd Guard.
- The live directory was reset to `/tmp/dinotcg-live-tundra-wetlands` with channels `tundra` and `wetlands`. Both decks validated as 60 cards before launch. Launch used the filtered `/tmp/dinotcg-live-tundra-wetlands/mappings-compatible.json`; no mapping source file was edited.
- Both pilots kept their opening hands. Two submitted commands were rejected and corrected: Tundra attempted `passPriority` from its turn-4 Main Phase, and Wetlands attempted to open a response window on turn 5 when one was already open. The following `Smilodon15` play and `Primal Instinct117` cast both resolved normally, and no engine state was manually overridden.
- Two Instants resolved: `Primal Instinct117` for Wetlands on turn 5 and `Catastrophic Impact49` for Tundra on turn 8. No Phenomenon or Adaptation was cast. The harness automatically tapped all available Biomass in each Main Phase, so neither pilot could hold up reactive instants. `Flash Flood112` and `Reinforce116` were not in hand to cast; they entered Wetlands' Biomass Row face-down from `Catastrophic Impact`.

## Tundra Ice Age Tempo Control perspective

Tundra kept `Evasive Maneuver47`, `Terror Bird28`, `Archaeopteryx23`, `Osteoderm Armor58`, `Smilodon15`, `Archaeopteryx24`, and `Smilodon16`. It placed six Biomass cards on turns 2, 4, 6, 8, 10, and 12, deployed six creatures, resolved one Instant, and attacked on turns 6, 8, 10, and 12.

- Turn 2: drew `Terror Bird27` and `Catastrophic Impact49`; placed `Evasive Maneuver47` as Biomass; no attack.
- Turn 3: Wetlands' `Xiphactinus83` attacked unblocked for 3; Tundra had no legal blocker.
- Turn 4: drew `Cryolophosaurus3` and `Symbiotic Parasite60`; placed `Symbiotic Parasite60` as Biomass; played `Smilodon15` in Tundra. `Smilodon15` entered untapped but could not attack that turn; it was therefore held back. Tundra's `passPriority` attempt was rejected before the Smilodon play.
- Turn 5: Wetlands' `Xiphactinus83` attacked unblocked for 3. Tundra's only creature was in Tundra, so it declared no blockers.
- Turn 6: drew `Dire Wolf12` and `Thick Skull52`; placed `Thick Skull52` as Biomass; played `Terror Bird28` in Wetlands with Haste; attacked with `Smilodon15` in Tundra and `Terror Bird28` in Wetlands. Both were unblocked for 3 each, leaving Wetlands at 34.
- Turn 7: Wetlands attacked with `Xiphactinus83` (4 with Pack Animal), `Xiphactinus85` (4 with Pack Animal), `Anomalocaris75` (3), and `Ichthyosaurus80` (2). Tundra's `Terror Bird28` was tapped in Wetlands and its Smilodon was in Tundra, so all four were unblocked for 13.
- Turn 8: drew `Dire Wolf9` and `Dire Wolf10`; placed `Dire Wolf12` as Biomass; cast `Catastrophic Impact49` for 2, targeting `Xiphactinus83` and sending it to Wetlands' Tarpits. Wetlands searched two cards, `Flash Flood112` and `Reinforce116`, into its Biomass Row. Tundra then played `Smilodon16` in Tundra; it could not attack that turn. `Smilodon15` and `Terror Bird28` attacked unblocked for 6, leaving Wetlands at 28. Removing `Xiphactinus83` also dropped `Xiphactinus85` from 4 ATK to 3 by turning off Pack Animal.
- Turn 9: Wetlands' `Xiphactinus85`, `Anomalocaris75`, and `Ichthyosaurus80` attacked unblocked for 8. Tundra's `Terror Bird28` was tapped in Wetlands and both Smilodons were in Tundra, so it had no legal blocker.
- Turn 10: drew `Cryolophosaurus2` and `Woolly Rhinoceros38`; placed `Osteoderm Armor58` as Biomass; played `Woolly Rhinoceros38` in Wetlands. Tundra attacked with both `Smilodon15` and `Smilodon16`. Wetlands blocked `Smilodon15` with `Castoroides88` in Tundra. `Smilodon15`'s Puncture dealt 3 to `Castoroides88` (4 → 1 HP), but `Castoroides88` dealt 2 and killed `Smilodon15`; `Smilodon15` went to Tundra's Tarpits. `Smilodon16` was unblocked for 3, leaving Wetlands at 25.
- Turn 11: Wetlands played `Ichthyosaurus81` and `Oxalaia107` and attacked with six creatures. Tundra blocked `Hibbertopterus102` with `Woolly Rhinoceros38`; `Hibbertopterus102`'s Crush 2 reduced the Rhinoceros's DEF from 2 to 0, `Woolly Rhinoceros38`'s Puncture dealt 3 (Hibbertopterus 5 → 2 HP), and `Hibbertopterus102` dealt 4 (Rhinoceros 6 → 2 HP). Both survived. The other five attackers were unblocked for 12, leaving Tundra at 1.
- Turn 12: drew `Castoroides7` and `Meteor Shower55`; placed `Meteor Shower55` as Biomass; played `Terror Bird27` and `Archaeopteryx23` in Wetlands, both with Haste. Tundra attacked with all five ready creatures: `Smilodon16` (Tundra), `Terror Bird28`, `Woolly Rhinoceros38`, `Terror Bird27`, and `Archaeopteryx23`. Wetlands blocked `Smilodon16` with `Oxalaia107` in Tundra; Puncture dealt 3 (Oxalaia 6 → 3 HP), `Oxalaia107` dealt 5 and killed `Smilodon16`, and `Smilodon16` went to Tundra's Tarpits. The four unblocked attackers dealt `3 + 3 + 3 + 2 = 11`, leaving Wetlands at 14.
- Turn 13: Wetlands attacked with seven creatures. All four of Tundra's surviving creatures were tapped from turn 12 and could not block; the unblocked attack dealt 21 lethal damage.

Tundra ended at 0 health with four creatures still in play, all tapped in Wetlands: `Terror Bird28` (3 HP), `Woolly Rhinoceros38` (2 HP, 0 DEF), `Terror Bird27` (3 HP), and `Archaeopteryx23` (3 HP). It held `Archaeopteryx24`, `Cryolophosaurus3`, `Cryolophosaurus2`, `Dire Wolf9`, `Dire Wolf10`, and `Castoroides7`; had 41 cards in deck, 0 floating Biomass, 6 cards in Biomass (`Evasive Maneuver47`, `Symbiotic Parasite60`, `Thick Skull52`, `Dire Wolf12`, `Osteoderm Armor58`, `Meteor Shower55`) all tapped, 3 in the Tarpits (`Catastrophic Impact49`, `Smilodon15`, `Smilodon16`), and 0 in Exile.

Tundra's damage came in four bursts, but it never had enough board presence to protect itself. `Smilodon15` and `Smilodon16` entered untapped and had to wait a turn before attacking, then both died in blocks. `Terror Bird28` was Tundra's most consistent attacker, dealing 9 unblocked damage before surviving the game at 3 HP. `Terror Bird27` and `Archaeopteryx23` arrived on turn 12 with Haste and added the final 5 damage. Tundra's off-biome lane was thin: its two Smilodons were in Tundra while `Terror Bird28` was exposed and tapped in Wetlands, so Wetlands' attacks on turns 7 and 9 went unblocked. `Woolly Rhinoceros38` arrived on turn 10 and blocked `Hibbertopterus102` on turn 11, but was tapped on the final turn. Tundra never played a Cryolophosaurus, Dire Wolf, Castoroides, Adaptation, or Phenomenon; `Catastrophic Impact49` was its only resolved support card.

## Wetlands Tide perspective

Wetlands kept `Anomalocaris75`, `Trilobite67`, `Ichthyosaurus80`, `Coelacanth62`, `Helicoprion94`, `Hibbertopterus102`, and `Trilobite65`. It placed five Biomass cards from hand on turns 1, 3, 5, 7, and 9, gained a sixth from `Primal Instinct117` (`Xiphactinus84`), gained two more from `Catastrophic Impact`'s search (`Flash Flood112` and `Reinforce116`), deployed ten creatures, and attacked on every Wetlands turn from turn 3 onward.

- Turn 1: drew `Trilobite66`; placed it as Biomass; played `Coelacanth62` in Wetlands; no attack.
- Turn 3: drew `Xiphactinus83` and `Dunkleosteus99`; placed `Trilobite65` as Biomass; played `Xiphactinus83` in Wetlands with Haste; attacked unblocked for 3, leaving Tundra at 37.
- Turn 5: drew `Archelon90` and `Primal Instinct117`; placed `Trilobite67` as Biomass; cast `Primal Instinct117`. It took `Xiphactinus85` into hand, placed `Xiphactinus84` face-down into its Biomass Row, and sent `Helicoprion95` to its Tarpits. Its attempted `openResponseWindow` command was rejected before the cast. It then played `Anomalocaris75` in Wetlands and attacked with `Xiphactinus83` for 3, leaving Tundra at 34.
- Turn 6: `Smilodon15` and `Terror Bird28` were unblocked for 6, leaving Wetlands at 34. `Coelacanth62` was Wetlands' only untapped creature in Wetlands, and it could not block the non-Aquatic `Terror Bird28` there.
- Turn 7: drew `Ichthyosaurus81` and `Hibbertopterus103`; placed `Archelon90` as Biomass; played `Xiphactinus85` (from `Primal Instinct`) and `Ichthyosaurus80` (opening hand) in Wetlands, both with Haste. It attacked with `Xiphactinus83`, `Xiphactinus85`, `Anomalocaris75`, and `Ichthyosaurus80`. Both Xiphactinus copies had 4 ATK from Pack Animal, so the four unblocked attackers dealt `4 + 4 + 3 + 2 = 13`, leaving Tundra at 21.
- Turn 8: during Tundra's turn, `Catastrophic Impact49` sent `Xiphactinus83` to Wetlands' Tarpits. Wetlands' cataclysm compensation search put `Flash Flood112` and `Reinforce116` face-down into its Biomass Row. `Xiphactinus85` lost Pack Animal's +1 ATK and returned to 3 ATK.
- Turn 9: drew `Coelacanth64` and `Castoroides88`; placed `Dunkleosteus99` as Biomass; played `Castoroides88` in Tundra, `Hibbertopterus102` in Wetlands, and `Coelacanth64` in Wetlands. It attacked with `Xiphactinus85`, `Anomalocaris75`, and `Ichthyosaurus80` for `3 + 3 + 2 = 8` unblocked, leaving Tundra at 13.
- Turn 10: blocked Tundra's `Smilodon15` with `Castoroides88` in Tundra. `Castoroides88` took 3 from Puncture but survived at 1 HP and killed `Smilodon15`. `Smilodon16` was unblocked for 3, leaving Wetlands at 25.
- Turn 11: drew `Oxalaia107` and `Mosasaurus109`; played `Ichthyosaurus81` (held since turn 7) in Wetlands and `Oxalaia107` in Tundra. With eight Biomass cards and two `Coelacanth` Feeders, Wetlands had 10 Biomass available, spent 9, and kept 1 floating. It attacked with `Xiphactinus85`, `Anomalocaris75`, `Ichthyosaurus80`, `Ichthyosaurus81`, `Hibbertopterus102`, and `Castoroides88`. Tundra blocked `Hibbertopterus102` with `Woolly Rhinoceros38`; `Hibbertopterus102`'s Crush 2 lowered the Rhinoceros's DEF to 0, the Rhinoceros dealt 3 with Puncture, and `Hibbertopterus102` dealt 4; both survived, so `Hibbertopterus102` dealt no damage to Tundra. The other five attackers dealt `3 + 3 + 2 + 2 + 2 = 12` unblocked, leaving Tundra at 1.
- Turn 12: blocked Tundra's `Smilodon16` with `Oxalaia107` in Tundra. Puncture dealt 3 (Oxalaia 6 → 3 HP), `Oxalaia107` dealt 5 and killed `Smilodon16`, and Oxalaia survived at 3 HP. Tundra's other four attackers dealt 11 unblocked, leaving Wetlands at 14.
- Turn 13: drew `Ammonite72` and `Oxalaia106` and kept both. Wetlands again had 10 floating Biomass from eight Biomass cards plus its two untapped `Coelacanth` Feeders, and spent none. It declared all seven ready creatures; Tundra had no untapped blockers, and the unblocked 21 damage ended the game.

Wetlands finished at 14 health with nine creatures surviving: untapped `Coelacanth62` and `Coelacanth64`, plus tapped `Xiphactinus85` (4 HP), `Anomalocaris75` (2 HP), `Ichthyosaurus80` (4 HP), `Ichthyosaurus81` (4 HP), `Hibbertopterus102` (2 HP), `Castoroides88` (1 HP), and `Oxalaia107` (3 HP). It held `Helicoprion94`, `Hibbertopterus103`, `Mosasaurus109`, `Oxalaia106`, and `Ammonite72`; had 35 cards in deck, 10 floating Biomass, 8 cards in Biomass (`Trilobite66`, `Trilobite65`, `Trilobite67`, `Xiphactinus84`, `Archelon90`, `Flash Flood112`, `Reinforce116`, `Dunkleosteus99`) all tapped, 3 in the Tarpits (`Helicoprion95`, `Xiphactinus83`, `Primal Instinct117`), and 0 in Exile.

Wetlands' curve was efficient: `Coelacanth62` on turn 1, `Xiphactinus83` on turn 3, `Anomalocaris75` on turn 5, the second `Xiphactinus` and `Ichthyosaurus80` on turn 7, and then `Castoroides88`, `Hibbertopterus102`, `Coelacanth64`, `Ichthyosaurus81`, and `Oxalaia107` filled out the board. `Coelacanth62` stayed untapped the entire game and, with `Coelacanth64` from turn 9 onward, provided two extra Biomass on turns 11 and 13. `Primal Instinct117` converted 3 Biomass into `Xiphactinus85` (which dealt 13 damage), an extra Biomass card, and a Tarpits card. `Oxalaia107` was played into Tundra without its Aquatic bonus, but its 6 HP, 5 ATK body blocked and survived a Smilodon on turn 12 and then attacked for 5 on the lethal turn. `Hibbertopterus102`'s Crush 2 and `Woolly Rhinoceros38`'s Puncture both applied in the blocked exchange on turn 11, with both creatures surviving.

## Card value and balance notes

- **The `Xiphactinus` pair was Wetlands' damage core.** `Xiphactinus83` dealt 10 damage over turns 3, 5, and 7 before `Catastrophic Impact49` removed it, and `Xiphactinus85` dealt 13 over turns 7, 9, 11, and 13. They contributed 23 of Wetlands' 60 damage. On turn 7 their Pack Animal bonus gave both 4 ATK, turning a modest board into a 13-damage attack; losing `Xiphactinus83` immediately returned `Xiphactinus85` to 3 ATK. For 3 Biomass, a 4 HP, 3 ATK body with Haste and Frenzied is already efficient, and Pack Animal adds a real burst. One game does not justify a change, but the pair should be watched in every Wetlands Tide match.
- **`Anomalocaris75` was an efficient 2-cost attacker.** It attacked for 3 on turns 7, 9, 11, and 13, dealing 12 damage, and survived at 2 HP. It was never blocked because Tundra never had an untapped eligible blocker in Wetlands; its Hunter feature was not needed. Its 3 ATK for 2 Biomass is high for the cost, but the result also reflects Tundra's poor lane positioning.
- **The `Coelacanth` Feeder pair generated a large resource edge.** Both 1-cost `Coelacanth` cards stayed untapped and produced extra Biomass every turn they were untapped, giving Wetlands 10 available Biomass on turns 11 and 13 from only eight Biomass cards. The turn-11 resources paid for `Ichthyosaurus81` and `Oxalaia107`; the turn-13 surplus of 10 was left unused. The Feeders' 0 ATK meant they did not contribute damage, but they funded Wetlands' entire late-game deployment without any card invested beyond their cheap bodies.
- **`Primal Instinct117` was strong card advantage for Wetlands.** Even after paying 3 Biomass, it produced `Xiphactinus85` to hand, `Xiphactinus84` as a face-down Biomass card, and `Helicoprion95` into the Tarpits. The hand card became the 13-damage second Xiphactinus, and the extra Biomass card directly contributed to the turn-7 board. The requirement to control a dinosaur was satisfied by `Coelacanth62` and `Xiphactinus83`. This is the game's clearest example of support-card value.
- **`Catastrophic Impact49` removed an attacker but compensated its controller.** Sending `Xiphactinus83` to the Tarpits was a good tempo play: it removed a creature that had already dealt 10 damage and was a 4-ATK Pack Animal body, and lowered `Xiphactinus85` from 4 ATK to 3. However, the two-card search gave Wetlands `Flash Flood112` and `Reinforce116` as extra Biomass cards, which were resources for the rest of the game even though they were never castable. The card's compensation is real, and two search targets meant the removal left Wetlands' resource base larger; this card should be tested against decks that can use the compensation.
- **Tundra's `Terror Bird`, `Smilodon`, and Haste finishers did their jobs when they connected.** `Smilodon15` dealt 6 before dying in a block, `Smilodon16` dealt 3 before dying in a block, and `Terror Bird28` dealt 9 while surviving at 3 HP. `Terror Bird27` and `Archaeopteryx23` added 5 on turn 12 immediately with Haste. Tundra's 26 damage in four attacks was respectable; the failure was defensive and positional, not damage efficiency. Its two Smilodons were in Tundra and could not cover Wetlands' Wetlands-side attackers, while `Terror Bird28` had to attack in Wetlands and was tapped on Wetlands' turns 7 and 9.
- **The updated untapped-entry rule mattered on defense.** `Castoroides88` was played on turn 9 and immediately available to block `Smilodon15` on turn 10; `Oxalaia107` was played on turn 11 and available to block `Smilodon16` on turn 12. Both blockers survived and killed their attackers. Tundra's `Smilodon15` (played turn 4) and `Smilodon16` (played turn 8) entered untapped but could not attack on their entry turns, showing the summoning-sickness restriction still applied. No creature blocked on the literal turn it entered play, but the turn cycle allowed both late blockers to trade up against attackers.
- **Wetlands' support and Phenomenon cards were mostly untested.** Its only resolved support was `Primal Instinct117`; `Flash Flood112` and `Reinforce116` were put into Biomass by `Catastrophic Impact` and never cast. `Osteoderm Armor`, `Metabolic Overdrive`, `Starvation`, `Marrow Extraction`, `Scent on the Wind`, `Tectonic Shift`, `Monsoon`, and `The Great Oasis` never resolved. Tundra resolved only `Catastrophic Impact49`; `Evasive Maneuver`, `Symbiotic Parasite`, `Thick Skull`, `Osteoderm Armor`, and `Meteor Shower` went to Biomass, while `Ice Age`, `Flash Flood`, `Territorial Dispute`, `Tar Pit Sinkhole`, `Starvation`, `Tectonic Shift`, `Primal Instinct`, `Shatter Armor`, `Desperate Migration`, `Rapid Cell Division`, and both `Cryolophosaurus`/`Dire Wolf` packages were not in play. The game measures creature curves and basic blocking more than the support suites.
- **Harness limitation and observation quirk.** The automated driver tapped every untapped Biomass card during each Main Phase, so neither pilot could realistically hold up reactive Instants during the opponent's turn; this limits conclusions about reactive Instant play. Also, `Catastrophic Impact49`'s pending-effect preview on the stack showed `targetInstanceId: null` and `targetName: null`, even though the recorded play targeted `Xiphactinus83` and the resolution correctly sent that card to the Tarpits. The board and zone transitions were correct; this appears to be a preview/telemetry gap, not a resolution failure.

## Balance opinion

Wetlands Tide won at 14 health while dealing 60 raw damage, but the game was not as one-sided as that overkill total suggests: Tundra was at 1 after turn 11 and dealt 11 on turn 12 to bring Wetlands to 14, one turn before the lethal 21. Tundra's early `Terror Bird` and `Smilodon` attacks kept it in the game through turn 8, but its board was split between Tundra and Wetlands and it lacked blockers in the Wetlands lane on turns 7 and 9. Wetlands' turn-7 Pack Animal burst for 13 put Tundra at 21, and its turn-9 and turn-11 attacks kept Tundra on a one-turn clock. Tundra's final turn-12 alpha strike was not enough, and its tapped board could not block the turn-13 attack.

The main balance watch items from this game are `Xiphactinus` (23 damage from two 3-cost copies, with Haste, Frenzied, and a Pack Animal burst to 4 ATK), `Anomalocaris` (12 damage for 2 Biomass), the `Coelacanth` Feeder pair's recurring Biomass, and `Primal Instinct`'s three-way card advantage. None of these should be changed from one game, and several of Wetlands' advantages were amplified by Tundra having no ready blocker in Wetlands. Tundra's removal spell also gave Wetlands two extra Biomass cards, so the Impact exchange was not as clean as the one-for-one removal line suggests.

Tundra Ice Age Tempo Control's plan did not come together in this game. It never cast an Adaptation or Phenomenon, never deployed its Cryolophosaurus/Dire Wolf/`Ice Age` engines, and had only one removal spell; its two Smilodons and two Terror Birds were not enough to cover Wetlands' wide, two-biome board. For future tests, swap seats and replay this matchup several times, tracking (1) how much damage the `Xiphactinus` pair produces and how often Pack Animal reaches 4 ATK, (2) how much extra Biomass `Coelacanth` Feeders generate and how often Wetlands converts it, (3) whether Tundra ever casts `Ice Age`, an Adaptation, or `Cryolophosaurus` at instant speed, (4) how often reactive `Flash Flood`/`Evasive Maneuver`/`Thick Skull` lines are possible when Biomass is not auto-tapped, (5) whether `Castoroides`/`Oxalaia` off-biome blockers repeatedly trade with Tundra's attackers, and (6) how often Wetlands' support cards resolve when drawn in the first eight turns. Do not change cards from this single game.

---

# Sharknado vs Herd Blitz: live agent test

Played locally on December 31, 2026 through the agent bridge harness in `/tmp/dinotcg-live-sharknado-herd`, with the validated 60-card decks in `sample-decks/`. Sharknado (`sharknado.json`) was player one; Herd Blitz (`herd-blitz.json`) was player two and moved first. Two isolated subagents on separate channels, `sharknado` and `herd`, made the decisions, with all judgments made by the C# engine. Turn numbers below are the engine's global turn numbers: Herd Blitz took the odd turns 1, 3, 5, 7, 9, and 11, and Sharknado took the even turns 2, 4, 6, 8, 10, and 12.

## Result

**Sharknado (`playerOne`) won on turn 12.** Sharknado began the final combat at 13 health while Herd Blitz was at 5. Sharknado attacked with all six of its ready Wetlands creatures: `Ammonite45` (1), `Tusoteuthis18` (4), `Xiphactinus32` (5), `Beelzubufo4` (2), `Xiphactinus31` (5), and `Xiphactinus33` (5). All six were unblocked for 22 raw damage, killing Herd Blitz from 5 health with 17 overkill. Herd Blitz's creatures were all in Plains, so it had no legal blocker in Wetlands. The engine returned `{"outcome":"playerOneWon","detail":null}`. Sharknado finished at 13 health.

Neither player lost a creature. Every attack by both pilots was unblocked: Herd Blitz kept its board in Plains and Sharknado kept its board in Wetlands, so the two boards never contested the same biome.

| Player | Starting health | Final health | Damage dealt | Creatures lost |
| --- | ---: | ---: | ---: | ---: |
| Sharknado | 40 | 13 | 57 | 0 |
| Herd Blitz | 40 | 0 | 27 | 0 |

Sharknado's 57 damage came from `Tusoteuthis18` (16), `Xiphactinus32` (13), `Xiphactinus31` (10), `Xiphactinus33` (10), `Ammonite45` (4), and `Beelzubufo4` (4). Herd Blitz's 27 damage came from `Hypsilophodon64` (5), `Struthiomimus81` (5), `Gigantspinosaurus92` (6), `Stygimoloch67` (3), `Protoceratops112` (3), `Hypsilophodon63` (2), `Megaloceros76` (2), and `Stygimoloch69` (1).

Sharknado's health progression was 40 → 38 (turn 3) → 36 (turn 5) → 32 (turn 7) → 24 (turn 9) → 13 (turn 11) → 13 (final). Herd Blitz's health progression was 40 → 35 (turn 6) → 27 (turn 8) → 5 (turn 10) → eliminated (turn 12). The engine applies damage without clamping health, so Herd Blitz's raw final total was −17 after the lethal 22; the table records eliminated health as 0.

## Changes from the previous gameplay test

- No engine rules, card data, or decklists changed for this test. It used the current support two-copy limit, draw two cards per turn (one on the first player's first turn), and untapped entry with summoning sickness. Both lists validated as 60 cards before launch.
- This was the first live test after the manual-tapping fix. The bridge did **not** auto-tap Biomass; every `tapBiomass` action was submitted by the pilots. Sharknado deliberately kept `Ammonite45` untapped through its Main Phase to receive the Feeder bonus and then attacked with it later in the same turn; Herd Blitz manually tapped its entire Biomass Row on each of its turns.
- Sharknado redrew its opening hand and put `Liopleurodon11` on the bottom. Herd Blitz kept its opening hand. No actions were rejected: Sharknado submitted 149 actions and Herd Blitz submitted 163, all accepted by the engine.
- Only one support card resolved in the entire match: Herd Blitz's `Emergency Composting116` on turn 5. No Adaptation or Phenomenon was cast by either pilot. There were no blocks, no creature-damage exchanges, and no reactive Instants cast during an opponent's turn.
- The harness used the current catalog and mapping copies in `/tmp/dinotcg-live-sharknado-herd`; no mapping source, engine file, card-data file, or decklist was edited by the test; only this report was appended. The engine shut down cleanly with `playerOneWon`; the bridge's done-marker helper did not fire because the engine disposed the agent processes at game end, which was a driver quirk only.

## Sharknado perspective

Sharknado redrew an opening hand containing `Beelzubufo6`, `Megalodon47`, `Helicoprion16`, `Ammonite45`, `Ichthyosaurus60`, `Megalodon48`, and `Ichthyosaurus59`. It bottomed `Liopleurodon11`; its kept hand was `Liopleurodon10`, `Xiphactinus32`, `Beelzubufo4`, `Tusoteuthis18`, `Ammonite45`, and `Rapid Cell Division8`. It placed five cards into Biomass on turns 2, 4, 6, 8, and 10, deployed six creatures, and attacked on turns 6, 8, 10, and 12.

- Turn 2: placed `Liopleurodon10` as Biomass; no creature and no attack.
- Turn 3: Herd Blitz's `Hypsilophodon64` and `Struthiomimus81` attacked unblocked for 2, leaving Sharknado at 38. Sharknado had no creature in Plains.
- Turn 4: placed `Dunkleosteus38` as Biomass; tapped `Liopleurodon10` and `Dunkleosteus38` for 2 Biomass and played `Ammonite45` in Wetlands. `Ammonite45` entered untapped but could not attack that turn.
- Turn 5: Herd Blitz attacked unblocked for 2, leaving Sharknado at 36.
- Turn 6: placed `Ichthyosaurus57` as Biomass. `Ammonite45`'s Feeder trigger added 1 floating Biomass; Sharknado tapped `Liopleurodon10`, `Dunkleosteus38`, and `Ichthyosaurus57` to reach 4 and played `Tusoteuthis18` in Wetlands with Haste. `Tusoteuthis18` and `Ammonite45` attacked unblocked for `4 + 1 = 5`, leaving Herd Blitz at 35.
- Turn 7: Herd Blitz attacked unblocked for 4, leaving Sharknado at 32.
- Turn 8: placed `Megalodon48` as Biomass. `Ammonite45` added 1 floating; tapping `Liopleurodon10`, `Dunkleosteus38`, `Ichthyosaurus57`, and `Megalodon48` brought Sharknado to 5. It played `Xiphactinus32` (3) and `Beelzubufo4` (2) in Wetlands. `Xiphactinus32` attacked immediately with Haste alongside `Tusoteuthis18` and `Ammonite45` for `4 + 1 + 3 = 8`, leaving Herd Blitz at 27. `Beelzubufo4` could not attack on entry.
- Turn 9: Herd Blitz attacked unblocked for 8, leaving Sharknado at 24.
- Turn 10: placed `Rapid Cell Division8` as Biomass. `Ammonite45` added 1 floating; tapping all five Biomass cards reached 6. Sharknado played `Xiphactinus31` and `Xiphactinus33` in Wetlands, both with Haste. With three Xiphactinus copies in play, Pack Animal gave each copy +2 ATK, raising all three to 5 ATK. Sharknado attacked with all six creatures for `1 + 4 + 5 + 2 + 5 + 5 = 22`, dropping Herd Blitz from 27 to 5.
- Turn 11: Herd Blitz attacked with eight creatures for 11 unblocked, leaving Sharknado at 13. Sharknado's board was tapped from turn 10 and in Wetlands, so it declared no blocks.
- Turn 12: `Ammonite45` added 1 floating Biomass, but Sharknado did not tap any Biomass or play a card. It advanced to Combat and attacked with the same six creatures for 22 raw damage, ending the game.

Sharknado ended at 13 health with six creatures still in play, all tapped in Wetlands after the final attack: `Ammonite45` (2 HP), `Tusoteuthis18` (4 HP), `Xiphactinus32` (4 HP, 5 ATK), `Beelzubufo4` (2 HP), `Xiphactinus31` (4 HP, 5 ATK), and `Xiphactinus33` (4 HP, 5 ATK). It held `Ichthyosaurus58`, `Helicoprion16`, `Adrenaline Surge26`, `Beelzubufo3`, `Flash Flood7`, `Liopleurodon12`, and `Dunkleosteus39`; had 42 cards in deck, 1 floating Biomass, 5 untapped cards in Biomass (`Liopleurodon10`, `Dunkleosteus38`, `Ichthyosaurus57`, `Megalodon48`, `Rapid Cell Division8`), 0 in Tarpits, and 0 in Exile.

Sharknado's plan did not require Waterspout. The Wetlands lane was never contested, so its Haste attackers and Pack Animal scaling could attack unblocked every turn after turn 4. The Feeder trigger from `Ammonite45` supplied 1 extra Biomass on turns 6, 8, 10, and 12; the first three extra Biomass were all spent, while the turn-12 point was left unused. The opening redraw turned two copied Megalodons and a top-heavy hand into a curve with a turn-4 play, and the three-Xiphactinus turn-10 attack decided the game.

## Herd Blitz perspective

Herd Blitz kept `Struthiomimus81`, `Plateosaurus108`, `Protoceratops112`, `Protoceratops113`, `Shatter Armor103`, `Megaloceros76`, and `Emergency Composting116`. It drew `Hypsilophodon64` on turn 1. It placed six cards into Biomass on turns 1, 3, 5, 7, 9, and 11, deployed ten creatures into Plains, and attacked on every Herd turn from turn 3 onward.

- Turn 1: placed `Shatter Armor103` as Biomass; tapped it and played `Hypsilophodon64` in Plains. No attack.
- Turn 3: placed `Tectonic Shift85` as Biomass; tapped `Shatter Armor103` and `Tectonic Shift85`; played `Struthiomimus81` in Plains with Haste. `Hypsilophodon64` and `Struthiomimus81` attacked unblocked for `1 + 1 = 2`, leaving Sharknado at 38.
- Turn 5: placed `Desperate Migration86` as Biomass; tapped `Shatter Armor103`, `Tectonic Shift85`, and `Desperate Migration86` for 3 and played `Stygimoloch67` in Plains for 2. On the following response window it cast `Emergency Composting116` for 1, choosing `Megaloceros74` from its hand. After both players passed priority, the Instant exiled `Megaloceros74` and added 2 Biomass. Herd Blitz then played `Protoceratops112` for 2. `Hypsilophodon64` and `Struthiomimus81` attacked unblocked for 2, leaving Sharknado at 36.
- Turn 7: placed `Plateosaurus108` as Biomass; tapped all four Biomass cards for 4 and played `Gigantspinosaurus92` (3) and `Hypsilophodon63` (1) in Plains. The four untapped returning attackers, `Hypsilophodon64`, `Struthiomimus81`, `Stygimoloch67`, and `Protoceratops112`, each dealt 1 for 4 unblocked damage, leaving Sharknado at 32. The two new creatures could not attack on entry.
- Turn 9: placed `Protoceratops113` as Biomass; tapped all five Biomass cards for 5 and played `Megaloceros76` (3) and `Stygimoloch69` (2) in Plains. `Hypsilophodon64`, `Struthiomimus81`, `Stygimoloch67`, `Protoceratops112`, `Gigantspinosaurus92`, and `Hypsilophodon63` attacked unblocked for `1 + 1 + 1 + 1 + 3 + 1 = 8`, leaving Sharknado at 24. The two new creatures did not attack.
- Turn 11: placed `Hypsilophodon62` as Biomass; tapped all six Biomass cards for 6 and played `Iguanodon98` (4) and `Stygimoloch68` (2) in Plains. Eight creatures attacked unblocked: `Hypsilophodon64` (1), `Struthiomimus81` (1), `Stygimoloch67` (1), `Protoceratops112` (1), `Gigantspinosaurus92` (3), `Hypsilophodon63` (1), `Megaloceros76` (2), and `Stygimoloch69` (1), for 11 total. Sharknado fell from 24 to 13. `Iguanodon98` and `Stygimoloch68` could not attack on entry.
- Turn 12: Herd Blitz had no cards in hand, no untapped Biomass, and no instant-speed action. Sharknado's 22 unblocked damage in Wetlands ended the game.

Herd Blitz was eliminated with ten creatures still in play, all in Plains: `Hypsilophodon64` (2 HP, 4 DEF), `Struthiomimus81` (3 HP), `Stygimoloch67` (2 HP), `Protoceratops112` (3 HP, 5 DEF), `Gigantspinosaurus92` (3 HP), `Hypsilophodon63` (2 HP, 4 DEF), `Megaloceros76` (4 HP, 5 DEF), `Stygimoloch69` (2 HP), `Iguanodon98` (5 HP), and `Stygimoloch68` (2 HP). The first eight were tapped from turn 11; `Iguanodon98` and `Stygimoloch68` were untapped. At the last observation before the lethal attack, Herd Blitz was at 5 health with 0 cards in hand, 42 cards in deck, 6 tapped cards in Biomass (`Shatter Armor103`, `Tectonic Shift85`, `Desperate Migration86`, `Plateosaurus108`, `Protoceratops113`, `Hypsilophodon62`), `Emergency Composting116` in Tarpits, and `Megaloceros74` in Exile.

Herd Blitz's curve worked as a racing plan: it attacked on every turn from turn 3, and its damage grew from turn 7 onward (`2, 2, 4, 8, 11`). Its problem was interaction. Every creature stayed in Plains while Sharknado's entire board stayed in Wetlands; none of the Herd dinosaurs ever blocked or attacked a Sharknado creature. Herd Blitz also had no answer to the turn-10 Pack Animal burst. `Protoceratops`, `Megaloceros`, and `Hypsilophodon` had high effective DEF values from Herd and other effects, but none of that DEF mattered without a block. `Iguanodon98` and `Stygimoloch68`, played on turn 11, were a turn too late to attack before Sharknado's lethal swing.

## Card value and balance notes

- **Three `Xiphactinus` copies produced the decisive burst.** `Xiphactinus32` dealt 3 on turn 8 as the only copy, then 5 on turns 10 and 12 after `Xiphactinus31` and `Xiphactinus33` joined it; the trio dealt 33 of Sharknado's 57 damage. Pack Animal raised each from 3 to 5 ATK, so the three copies dealt 15 damage in each of the turn-10 and turn-12 attacks, 6 more than their 3-ATK base. The engine applied the bonus on the same turn the later copies entered and attacked with Haste. `Xiphactinus` is a clear watch card: three 3-cost Haste bodies scaling each other to 5 ATK is a large damage ceiling, though this game gave them an uncontested lane and no blockers.
- **`Ammonite45` was an efficient Feeder.** For 2 Biomass it produced 1 extra Biomass on each of turns 6, 8, 10, and 12, and still attacked for 4 total damage. The extra Biomass paid for `Tusoteuthis18` on turn 6, both `Xiphactinus32` and `Beelzubufo4` on turn 8, and both new `Xiphactinus` copies on turn 10; the fourth point was unused on turn 12. Holding it untapped through Main and attacking later is exactly the line that manual tapping permits. It should be watched as both a mana engine and a 1-ATK attacker, but one game is not enough to judge its ceiling.
- **`Tusoteuthis18` was a reliable four-cost attacker.** It attacked on turns 6, 8, 10, and 12 for 4 each, totaling 16 damage, and was never blocked. Of its Camo, Grappler, and Haste keywords, only Haste affected this game; the Grappler target was never used because Herd Blitz had no valid dinosaur in the attack lane. The 4 ATK body for 4 Biomass is efficient, and Haste let it contribute immediately on turn 6, but the unblocked lane inflated its value.
- **`Beelzubufo4` was a cheap Amphibious body, not a damage source.** It dealt 4 damage over turns 10 and 12 and first attacked on turn 10 after entering on turn 8 because it has no Haste. It filled the curve alongside the Xiphactinus copies and gave Sharknado an Amphibious body in Wetlands, but it did not need to block or use Gorge.
- **Herd Blitz's damage was spread across small attackers.** Eight creatures contributed 27 damage; `Gigantspinosaurus92` led with 6, and every other attacker dealt 1 or 2. Herd's damage grew from turn 7 onward as more of its board became eligible to attack, but the deck had only `Struthiomimus81` with Haste and no way to attack immediately with the creatures played on turns 7, 9, and 11. The Herd DEF values never mattered because no blocks occurred; if Herd can move creatures into the opposing lane or hold blockers, that part of the deck would be tested.
- **`Emergency Composting116` did real work but cost a card.** Casting it for 1 and exiling `Megaloceros74` produced 2 Biomass, a net gain of 1 floating Biomass, and allowed Herd Blitz to play both `Stygimoloch67` and `Protoceratops112` on turn 5. It was the only support card that resolved in the match. It also removed a live card from Herd's hand to Exile and ended in the Tarpits after resolution, so its value depends on whether the extra tempo converts before the lost card matters.
- **The updated entry rule mattered exactly as intended.** `Tusoteuthis18` (turn 6), `Xiphactinus32` (turn 8), `Xiphactinus31` and `Xiphactinus33` (turn 10), and `Struthiomimus81` (turn 3) attacked on entry because they have Haste. `Ammonite45`, `Beelzubufo4`, `Stygimoloch67`, `Protoceratops112`, `Gigantspinosaurus92`, `Hypsilophodon63`, `Megaloceros76`, `Stygimoloch69`, `Iguanodon98`, and `Stygimoloch68` all entered untapped and waited until a later turn to attack, while remaining legal blockers. No creature blocked on the turn it entered, but the rule changed when each new wave could attack.
- **Lane concentration decided the game before combat.** All six Sharknado creatures and all ten Herd Blitz creatures stayed in their respective home lanes. Sharknado never cast `Waterspout`; Herd Blitz never moved a creature into Wetlands and had `Tectonic Shift85` sitting in its Biomass Row rather than in hand. As a result, Puncture, Crush, Spiked, Grappler, and Gorge were all untested; Pack Animal was exercised only as an attack bonus. The outcome measures racing and lane positioning, not the full combat capabilities of either deck.
- **Manual tapping restored real choices, but neither pilot held up reactive Instants.** Herd Blitz tapped its whole Biomass Row every turn and cast `Emergency Composting116` only on its own turn. Sharknado tapped all available Biomass on its turns 4, 6, 8, and 10 to deploy its curve; it held `Adrenaline Surge26` and `Flash Flood7` late but never cast them. The old auto-tap limitation did not apply, yet the game did not present a reason to hold up a reactive Instant.

## Balance opinion

Sharknado won at 13 health, but the game was close until the turn-10 burst: Herd Blitz led on health through turn 9 and had dealt 27 damage by turn 11, leaving Sharknado only 13. Herd's final attack was one turn short of lethal. Sharknado's three-Xiphactinus Pack Animal turn-10 attack for 22 dropped Herd from 27 to 5, and Herd's turn-11 attack for 11 left Sharknado at 13 before the turn-12 lethal 22. On raw damage Sharknado led 57 to 27, but 22 of Sharknado's 57 came on the final attack after Herd was already at 5.

The main balance watch items from this game are `Xiphactinus` (three 3-cost copies each reaching 5 ATK with Haste and Pack Animal), `Ammonite` (four extra Biomass and four damage for 2 cost), and `Tusoteuthis` (16 unblocked damage over four turns for 4 cost). Herd Blitz's curve delivered steady pressure but lacked a way to interact with an Aquatic board in Wetlands; its high Herd DEF line was completely unused because no blocks happened. None of these findings justifies a card change from one game, especially with an entirely uncontested board.

For future tests, swap seats and replay Sharknado vs Herd Blitz several times, tracking (1) how much damage the `Xiphactinus` trio produces when at least one blocker can contest it and how often three copies are assembled, (2) how much extra Biomass `Ammonite` and other Feeders generate and whether it is converted, (3) whether Herd Blitz ever moves blockers or attackers into Wetlands or draws `Tectonic Shift` in time, (4) how often Sharknado finds and casts `Waterspout` or `Primal Instinct` when the lane is contested, (5) how the new untapped-entry rule changes attacks and blocks in a game with combat, and (6) whether `Emergency Composting` and the other support cards create meaningful decisions when both players can hold up reactive Instants. Do not change cards from this single game.
