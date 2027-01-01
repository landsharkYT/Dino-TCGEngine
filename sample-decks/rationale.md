# Sample deck rationales

Seventeen engine-valid 60-card playtest decks from the schema 3 catalog. These are strategic hypotheses, not measured balance results. Each list follows the current copy limits: four per Dinosaur and two per other card. Players draw two per turn, except that the first player draws one on their first turn. Dinosaurs enter untapped and may block immediately, but summoning sickness normally prevents attacking or paying a tap cost on their entry turn.

## Carnivore Rush

**Current rules revision.** The second Adrenaline Surge replaces Shatter Armor. More reliable entry-turn offense supports the rush plan; the Puncture attackers already cover much of the armor matchup. Extra cards drawn each turn make low-cost Biomass placement easier, but do not let the hand grow past nine at Cleanup.

An aggressive, land-based Carnivore deck. Deploy cheap attackers, use Haste to turn Biomass into immediate damage, and keep opposing blockers out of favorable combats. The list has 48 dinosaurs (four copies of each of 12 cards) and 11 distinct support cards, including two Adrenaline Surge.

### Curve and setup

| Biomass cost | 1 | 2 | 3 | 4 | 5 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Dinosaurs | 8 | 16 | 12 | 8 | 4 |
| Support | 4 | 2 | 6 | 0 | 0 |
| Total | 12 | 18 | 18 | 8 | 4 |

The first turns aim for a one-cost dinosaur, then a two-cost attacker. Compost spare expensive cards when the hand lacks enough Biomass. **Emergency Composting** (one) supplies two Biomass after exiling a card from hand or Tarpits, giving a one-turn tempo boost; **Primal Instinct** (one) can add a card to hand and another to the Biomass Row. Keep a dinosaur in play before using Primal Instinct.

### Core pressure

- **Rhamphorhynchus** and **Compsognathus** (four each) fill the first turn. Rhamphorhynchus flies over grounded blockers; Compsognathus can leave a Poison Counter when it damages a dinosaur in combat.
- **Dimorphodon**, **Velociraptor**, **Smilodon**, and **Guanlong** (four each) are the two-cost attackers. Dimorphodon and Velociraptor have Haste. Smilodon's 3 ATK and Puncture make armored blockers less reliable. Guanlong can enter at Instant speed through Prowler, and enters untapped, although it still cannot attack that turn without Haste.
- **Deinonychus**, **Terror Bird**, and **Archaeopteryx** (four each) carry the three-cost slot. Deinonychus has Puncture and gives other Raptors in its biome +1 ATK. Terror Bird brings 3 ATK, Haste, Puncture, and Runner. Archaeopteryx combines Flying, Haste, and Prowler.
- **Kaprosuchus** and **Utahraptor** (four each) add midgame power. Kaprosuchus has Haste and Grappler; its Ectotherm bonus makes Scorched Earth especially attractive. Utahraptor's Prowler can add a threat in a response window, and same-species copies increase one another's ATK through Pack Animal.
- **Metriacanthosaurus** (four) is the top end. Haste and Hunter let it attack immediately and force an eligible blocker; migration grants +2 ATK for the turn when moving to a better lane is worth the Biomass.

Keep Velociraptor, Deinonychus, and Utahraptor together when their Raptor and Pack Animal bonuses matter. Spread flyers or Haste threats into less defended biomes when that produces more player damage. Smilodon, Terror Bird, and Deinonychus are efficient answers to DEF because Puncture ignores it. Avoid putting Ectotherm Kaprosuchus in Tundra if it must attack there.

### Support

**Scent on the Wind** digs for a Carnivore. **Starvation** is conditional removal, while **Territorial Dispute** can exploit Puncture on Smilodon, Deinonychus, or Terror Bird. **Cornered Beast** rewards a wounded attacker with Puncture and Double Strike. **Crushing Weight** converts Size into combat ATK.

**Adrenaline Surge** (two copies) grants Haste and Frenzied for a sudden attack; its untap matters after a dinosaur has tapped for another reason, not simply because it entered play. **Desperate Migration** repositions two dinosaurs, **Evasive Maneuver** can dodge a pending targeted card, and **Alpha** adds ATK and Apex. Keep a newly played non-Haste dinosaur untapped to block immediately when defense matters more than attacking.

### Weaknesses

Many attackers have low HP or DEF, making damage effects and efficient counterattacks costly. Flying pressure loses value against opposing Flying or Reach dinosaurs. Biome-specific blocking and Hunter choices demand care: a forced blocker must be legal and in the attacker's biome. The deck has no reliable large-board reset or late-game healing, so it should press its early advantage before sturdier dinosaurs dominate combat.

Deck file: [carnivore-rush.json](./carnivore-rush.json)

---

## Herd Guard

**Current rules revision.** Land Bridges, Hold the Line, and Alarm Call replace The Great Oasis, Reinforce, and Metabolic Overdrive. This shifts the support toward actual blocker declaration and damage prevention. Its earlier weak turns also improve because newly played dinosaurs can block immediately.

**Deck revision.** Two Diplocaulus replace the single Edmontosaurus and Pachyrhinosaurus. Alongside four Beelzubufo, this gives the list six early Amphibious defenders without changing its 50-dinosaur composition. The tradeoff is fewer distinct late-game Herd threats.

**Plan.** Establish cheap blockers before building a Herd in Jungle/Plains. Other friendly Herd dinosaurs in that biome add DEF. Use Beelzubufo or Diplocaulus for Wetlands defense and Gallimimus for Biomass. New dinosaurs enter untapped and may block immediately, so develop defenders in the biome that is under attack rather than waiting a turn for them to become ready.

### Key cards and quantities

| Cards | Copies | Role |
| --- | ---: | --- |
| Hypsilophodon | 4 | One Biomass Herd starter; Runner can reposition it at the cost of tapping. |
| Simosuchus | 4 | One Biomass Herbivore blocker with Thick Hide and extra DEF outside Wetlands. It does not have Herd. |
| Dryosaurus, Protoceratops | 4 each | Two Biomass Herd bodies that establish the first shared DEF bonuses. Dryosaurus can be played in a response window through Prowler and enters untapped. |
| Beelzubufo | 4 | Two Biomass Amphibious blocker that can meet Aquatic attackers in Wetlands. It is a Carnivore and does not add to Herd bonuses. |
| Diplocaulus | 2 | One Biomass Amphibious blocker for Wetlands. It cannot be Grappled or Swallowed Whole, but its 2 HP and 0 DEF make it a short-term defense. It does not add to Herd bonuses. |
| Plateosaurus, Sinoceratops | 4 each | Three Biomass Herd core. Plateosaurus supplies Reach against Flying in its biome; Sinoceratops supplies Puncture. |
| Tenontosaurus, Gallimimus | 3 each | Tenontosaurus can tap to help another Herd blocker; Gallimimus is a three Biomass Herbivore with Feeder and Haste, though it does not have Herd. |
| Chasmosaurus, Nodosaurus | 4 each | Four Biomass defense. Chasmosaurus can block Fearsome alone and stop Stampede damage; Nodosaurus has 3 DEF and Feeder while untapped. |
| Parasaurolophus | 2 | Four Biomass Herd and Feeder support that extends its Herd DEF bonus to Herbivores in adjacent biomes. |
| Camarasaurus, Maiasaura, Shantungosaurus, Woolly Mammoth | 1 each | Late-game options retained for different board states, rather than the opening plan. |
| Ten unique support cards | 1 each | Overgrowth, Land Bridges, Herding Call, Primal Instinct, Osteoderm Armor, Rapid Cell Division, Hold the Line, Alarm Call, Starvation, Tectonic Shift. |

### Curve and support

**50 dinosaurs:** 10 at cost 1, 12 at cost 2, 14 at cost 3, 10 at cost 4, 2 at cost 5, and 2 at cost 7. **10 singletons:** 5 Instants, 3 Adaptations, and 2 Phenomena. This version has 22 dinosaurs costing at most 2. Place Biomass normally each turn and prioritize an early Herd body or Simosuchus against land decks, Beelzubufo or Diplocaulus against Aquatic decks. Gallimimus can add Biomass through Feeder once it reaches Main untapped; Nodosaurus and Parasaurolophus offer later Feeder production. Overgrowth is supplementary ramp, not a substitute for early board development.

Overgrowth accelerates the board once Jungle/Plains is occupied. Land Bridges can allow one Size 3 or larger defender in an adjacent land biome to block, subject to every other blocking restriction; it also helps the opponent while active. Hold the Line protects a blocking dinosaur from the next 2 combat damage and adds +1 ATK. Alarm Call rewards having two friendly blockers together by granting the second +2 ATK. Osteoderm Armor and Herding Call strengthen one blocker, while Rapid Cell Division provides slower healing. Starvation offers conditional removal and Tectonic Shift answers a hostile Phenomenon.

### Biome play and weaknesses

Start the main Herd cluster in Jungle/Plains. Place Parasaurolophus there with other Herd dinosaurs when its adjacent-biome bonus is useful. Put Plateosaurus or Camarasaurus in the biome where Flying attackers are a concern. Herd bonuses require the dinosaurs to share a biome; migration can break the defense, and normal migration costs 1 Biomass. In Wetlands, non-Aquatic blockers cannot block Aquatic attackers without Amphibious: four Beelzubufo and two Diplocaulus provide six eligible early blockers, but they do not gain Herd's DEF bonus and all must occupy the threatened biome.

The deck still has little direct removal and depends on multiple dinosaurs surviving together. Simosuchus, Beelzubufo, Diplocaulus, and Gallimimus buy time but do not add Herd DEF. Flying and Apex can bypass the wrong defender, and direct HP damage ignores DEF. Keep Biomass available for Hold the Line or Herding Call when a combat trade matters.

Deck file: [herd-guard.json](./herd-guard.json)

---

## Wetlands Tide

**Current rules revision.** A second Monsoon and Webbed Feet replace Scent on the Wind and Starvation. This increases access to the deck's Flying answer and lets a non-Aquatic Wetlands defender cover an Aquatic attacker. Monsoon remains symmetrical and can be replaced by an opposing Phenomenon.

**Plan:** Establish Wetlands early, earn extra Biomass from small Aquatic Feeders, then turn that resource lead into repeated Aquatic attacks. Keep enough Amphibious dinosaurs in the lane to block land attackers, which ordinary Aquatic dinosaurs cannot block there. The deck has 49 dinosaurs and 11 support cards: two Monsoon and nine other singletons.

### Key cards and quantities

| Cards | Copies | Role |
| --- | ---: | --- |
| Coelacanth, Ammonite | 4 each | Early Aquatic Feeders. Leave them untapped when the extra Biomass is more valuable than attacking or blocking. |
| Trilobite | 3 | One-cost Aquatic blocker; can pay 1 Biomass for extra DEF when it blocks. |
| Diplocaulus, Beelzubufo | 2 each | Cheap Amphibious bodies that can block land dinosaurs in Wetlands. Diplocaulus also resists Grappler and Swallow Whole. |
| Anomalocaris | 3 | Early Aquatic Hunter that can force a legal Aquatic blocker into combat. |
| Ichthyosaurus, Xiphactinus | 4 each | Haste pressure at three Biomass. Ichthyosaurus can blunt a larger Wetlands attacker when blocking; Xiphactinus is the faster damage threat. |
| Castoroides | 3 | Place in Wetlands to prevent enemies from migrating into that biome. It does not prevent enemies from being played there. |
| Archelon, Helicoprion, Tusoteuthis | 3 each | Midgame Aquatic defense and pressure: Archelon can raise its DEF; Helicoprion hunts and damages armor; Tusoteuthis attacks immediately and begins with Camo. |
| Dunkleosteus | 3 | Durable Aquatic combat anchor with Puncture and Thick Hide. |
| Hibbertopterus, Liopleurodon, Oxalaia, Mosasaurus | 2 each | Hibbertopterus and Oxalaia add Amphibious defense; Oxalaia also has Reach in Wetlands. Liopleurodon and Mosasaurus are attacking finishers. |

### Support

Monsoon has two copies and The Great Oasis has one. Monsoon stops Flying attacks and extends the Aquatic blocking restriction to every biome. Oasis heals both players' dinosaurs in its affected biomes. Only one Phenomenon can stay in play at a time; a second Monsoon is a replacement or recovery card, not an additional simultaneous bonus.

The six single-copy Instants are Flash Flood, Metabolic Overdrive, Marrow Extraction, Reinforce, Primal Instinct, and Tectonic Shift. Flash Flood can tap grounded dinosaurs in its chosen biome, including your own. Metabolic Overdrive and Marrow Extraction preserve damaged anchors; Reinforce repairs armor damage. Primal Instinct helps find a card and place Biomass after a dinosaur is present. Tectonic Shift answers Ice Age or another hostile Phenomenon.

Osteoderm Armor gives a durable defender +3 DEF and Thick Hide. Webbed Feet lets an attached non-Aquatic dinosaur block Aquatic attackers in Wetlands; put it on a dinosaur that actually occupies that biome. Neither substitutes for having enough Amphibious defenders when no Adaptation is drawn.

### Curve and play pattern

| Biomass cost | Dinosaur copies | All cards |
| ---: | ---: | ---: |
| 1 | 9 | 11 |
| 2 | 9 | 11 |
| 3 | 11 | 17 |
| 4 | 9 | 10 |
| 5 | 7 | 7 |
| 6 | 2 | 2 |
| 7 | 2 | 2 |
| **Total** | **49** | **60** |

Compost once per turn to grow the Biomass Row. Play a Feeder early and keep it untapped through the start of your Main Phase for its Biomass. Develop Aquatic attackers in Wetlands, with Amphibious defenders and Castoroides behind them. Use that income to play several midcost dinosaurs or a late Mosasaurus. Ordinary Aquatic dinosaurs have no legal normal migration from Wetlands into land biomes, so commit to the lane deliberately.

### Weaknesses

Non-Aquatic attackers can pass ordinary Aquatic blockers in Wetlands; the Amphibious bodies, Castoroides, Monsoon, and Flash Flood cover different parts of that problem. Castoroides stops migration into its biome but does not stop direct plays. Monsoon does not remove Flying or Reach restrictions and does not permit cross-biome blocks. Ice Age is a major threat until Tectonic Shift or a replacement Phenomenon is available. Opponents can also replace Monsoon or Oasis with their own Phenomenon. Oasis heals opposing dinosaurs too, while Flash Flood can tap your own grounded defenders.

Deck file: [wetlands-tide.json](./wetlands-tide.json)

---

## Tundra Ice Age Tempo Control

**Current rules revision.** The second Ice Age and Survey the Terrain replace Shatter Armor and Thick Skull. Ice Age is now an attainable centerpiece rather than a single lucky draw; Survey can find it, but developing an Endotherm board still comes first. Newly entered Endotherms can defend Tundra immediately.

### Plan

Establish a durable Endotherm in Tundra, then play **Ice Age**. All 44 dinosaurs in this list have Endotherm, so they keep their ATK and can attack or block through Ice Age's restrictions. An occupied Tundra turns Ice Age into one extra Biomass on each of your turns when you tap a Biomass card. Use that lead to deploy threats while holding up Instants. The deck still plays normally when its two Ice Ages are not drawn.

**Castoroides** (4) is an early Tundra anchor: 4 HP, 1 DEF, and a rule that prevents enemies from migrating into its biome. Enemies may still be played there. **Cryolophosaurus** (4) can be played in a response window when entering Tundra or while Ice Age is in play; it enters untapped with Haste under either condition. **Pachyrhinosaurus** (3) gains +1 ATK in Tundra or under Ice Age, and **Yutyrannus** (2) gains +2 ATK and gives your dinosaurs +1 DEF in either condition. These bonuses do not double when both conditions hold.

### Board control and card choices

- **Smilodon** (4) supplies early Puncture. **Terror Bird** (4) adds Haste, Puncture and free Runner migration to contest a neighboring biome. **Archaeopteryx** (4) is an Instant speed Flying threat with Haste; its 3 HP keeps it vulnerable.
- **Dire Wolf** (4) gives an aggressive Endotherm body. Multiple Dire Wolves in one biome share Species and gain Pack Animal bonuses; Unearthed offers a costly late return from the Tarpits. **Sinosauropteryx** (4) helps a Size 3 or larger host in its biome survive with Symbiosis; its Keen Eyes can help target a Camo enemy in that biome.
- **Daeodon** (3), **Chalicotherium** (3), and **Pachyrhinosaurus** (3) provide sturdier middle turns. Chalicotherium's Reach covers Flying attackers. **Woolly Rhinoceros** (3) is the main Puncture and Stampede finisher. **Nanuqsaurus** (2) and **Yutyrannus** (2) top the curve without introducing Size 8 or larger dinosaurs.
- **Flash Flood** (1) taps *all* grounded dinosaurs in the chosen Wetlands, Tundra, or Jungle/Plains biome. Use the response window after attack declaration to tap prospective blockers before blockers are declared; it will also tap your grounded dinosaurs there. Tapping a dinosaur already in combat does not remove it from combat.
- **Territorial Dispute** (1) makes two dinosaurs in one biome exchange combat damage. Smilodon or Terror Bird can exploit Puncture in that exchange; choose trades carefully.
- **Tar Pit Sinkhole** (1) removes a tapped dinosaur, including one tapped to attack. **Starvation** (1) removes a dinosaur only while its printed Biomass cost exceeds its controller's Biomass Row count. **Catastrophic Impact** (1) answers a crucial threat at low cost, but may give its controller up to two Biomass cards, so use it for a threat worth that acceleration. **Meteor Shower** (1) clears Size 8 or larger dinosaurs; this deck's largest dinosaur is Size 6.
- **Evasive Maneuver** (1) moves a legal target of a pending Instant or Adaptation. **Desperate Migration** (1) repositions two dinosaurs. **Tectonic Shift** (1) removes an opposing Phenomenon that displaces Ice Age. **Survey the Terrain** (1) can search the deck for Ice Age or another support card, but its four-Biomass cost delays development. This list has no Size 8 dinosaur for Tectonic Shift's conditional draw.
- **Osteoderm Armor** (1) reinforces a blocker with +3 DEF and Thick Hide. **Rapid Cell Division** (1) heals an attached dinosaur for 2 at each of your Upkeeps. **Symbiotic Parasite** (1) is repeatable card draw in exchange for 1 HP each Upkeep; put it on a healthy body and use the healing cards or Symbiosis to sustain it. **Primal Instinct** (1) improves card selection and Biomass when you control a dinosaur.

### Curve and play pattern

There are **44 dinosaurs and 16 other cards**: eight dinosaurs cost 2, twenty cost 3, nine cost 4, three cost 5, two cost 6, and two cost 7. There are no cost 1 dinosaurs. Compost spare late threats when necessary, play a cost 2 dinosaur early, and prioritize a Tundra body before Ice Age. Keep Biomass available for response windows after developing the board; one Phenomenon can be in play at a time.

The deck can lose tempo to early swarms before its cost 3 core arrives. Flying attackers pressure it until Chalicotherium or removal appears. Opposing Endotherm dinosaurs ignore Ice Age's penalties too, and a replacement Phenomenon removes Ice Age and its Biomass bonus. Most removal Instants are singletons with targeting or board state conditions, so spend them on turns where they preserve a key blocker or open an attack.

Deck file: [tempo-control.json](./tempo-control.json)

---

## Poison Attrition

**Current rules revision.** Lingering Toxin and Seeping Wound replace Starvation and Emergency Composting. Both turn an established Poison Counter into faster removal. The list retains 48 dinosaurs, including its repeatable sources; the new cards are follow-through rather than a substitute for the first counter.

**Plan.** Trade time and board space for poison counters and Bleeding, then win with durable midgame attackers after opposing blockers are weakened or removed. The 60 cards are 48 dinosaurs and 12 distinct support cards. This is a slower, mixed-diet control deck: it does not rely on a Haste swarm or a single Phenomenon. Three Poison Counters send a dinosaur to the Tarpits immediately; Bleeding instead costs its controller's dinosaur 1 HP each Upkeep. Neither status damages the opposing player directly, so the finishers matter.

### Core cards and curve

| Biomass cost | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dinosaurs | 6 | 11 | 12 | 9 | 7 | 2 | 1 |
| Support | 1 | 6 | 5 | 0 | 0 | 0 | 0 |
| Total | 7 | 17 | 17 | 9 | 7 | 2 | 1 |

- **Compsognathus** (3) and **Pulmonoscorpius** (4) are the repeatable poison source. Pulmonoscorpius has Puncture, so its 1 ATK can reduce HP through DEF and trigger Venomous 1. Its damage also gives the enemy −1 ATK through the opponent's next turn. Compsognathus is cheaper but fragile and has no Puncture.
- **Dilophosaurus** (4) places a Poison Counter on a dinosaur in its own biome for 2 Biomass and a tap. It enters untapped, but summoning sickness prevents paying its tap cost on that entry turn without Haste. Later activations cost tempo; it is most valuable behind a blocker or when a target already has counters. Its Corrosive Spit also strips Adaptations from an opposing dinosaur when it blocks or becomes blocked.
- **Kentrosaurus** (4) makes the attacker it blocks Bleeding before combat damage, and Spiked deals 2 damage ignoring DEF at block declaration. **Stygimoloch** (3) is a cheaper Spiked blocker; **Simosuchus** (3) is a low-cost land blocker with Thick Hide and extra DEF outside Wetlands. **Armadillosuchus** (3) can Scavenge back to full HP and gains DEF while injured. These cards buy the turns poison and Bleeding need.
- **Megalania** (3) uses Hunter to pull a legal blocker into combat and applies Bleed if it reduces that blocker's HP. Grappler can hinder a smaller opposing dinosaur in the same biome. **Allosaurus** (2) adds a larger Bleed attacker. **Therizinosaurus** (2) supplies Double Strike, Bleed, and a Territorial bonus when alone in its biome; its two hits can also trigger Venomous twice if **Venom Glands** is attached and both hits reduce a dinosaur's HP.
- **Gorgonops** (3) is the bridge to a win: its 4 ATK pressures the player and, on a combat kill, can return a cost 2 or cheaper dinosaur from your Tarpits to your hand. **Carnotaurus** (2) becomes cheaper as Tarpits fill and attacks through thin defenses with Fearsome. **Carcharodontosaurus** (1) is the late Hunter/Gorge finisher; its 7 ATK can either clear an eligible blocker or reach the player if the lane opens. These threats convert removal into player damage rather than waiting for the opponent to lose to statuses.

### Biomes and sequence

Establish early blockers in Jungle/Plains or Scorched Earth, where Simosuchus gains DEF; avoid Tundra for Ectotherm Pulmonoscorpius, Simosuchus, Armadillosuchus, and Megalania when they need to attack. Place Dilophosaurus in the lane with the enemy you intend to poison, since its ability cannot reach across biomes. **Borealopelta** (2) can hold a land lane with recurring Camo. **Oviraptor** (2) gains Bone Collector DEF as the Tarpits fill and can lend that bonus to another dinosaur in its biome. **Chungkingosaurus** (2) produces Hatchlings each Upkeep to supply expendable blockers. **Sinosauropteryx** (2) can heal a Size 3 or larger host in its biome through Symbiosis. Keep a separate lane for Territorial Therizinosaurus when possible.

Compost a redundant high-cost card on the first turns, play a one- or two-cost defender, then develop Pulmonoscorpius and Dilophosaurus. Hold 2 Biomass when an untapped Dilophosaurus can place the second or third counter. Use **Toxic Spores** during the opponent's Combat Phase to put one Poison Counter on each dinosaur that attacked that turn and is still in play at that phase's end; playing it on your own attack turn also poisons your own attackers. **Territorial Dispute** can make Pulmonoscorpius deal combat damage outside an attack, applying Puncture and Venomous if it reduces enemy HP. Once their best blockers are gone or bleeding out, attack with Gorgonops and the upper curve in the least defended lane.

**The Great Oasis** heals both players' dinosaurs in Wetlands and Jungle/Plains at Upkeep. **Rapid Cell Division**, **Marrow Extraction**, and **Metabolic Overdrive** preserve a key survivor; Metabolic Overdrive stops that dinosaur attacking for the turn. **Osteoderm Armor** protects a blocker, while **Symbiotic Parasite** draws cards at an HP cost. **Primal Instinct** advances Biomass. **Lingering Toxin** can add a Poison Counter each Upkeep to an already poisoned enemy in its host's biome for 1 Biomass; **Seeping Wound** adds another counter when that target shares a biome with your Venomous dinosaur.

### Weaknesses

Poison needs three counters, and Venomous triggers only when combat damage reduces HP. DEF, immunity, and evasive attackers can delay the plan. Dinosaurs now enter untapped and can block immediately, but Dilophosaurus still cannot pay a tap cost on its entry turn without Haste. Lingering Toxin and Seeping Wound both need an existing counter; do not treat them as the first Poison source. Great Oasis may also heal an opponent's board.

Deck file: [poison-attrition.json](./poison-attrition.json)

---

## Sky Lane Pressure

**Current rules revision.** The second Tectonic Shift and Second Wind replace Starvation and Scent on the Wind. This gives the Flying strategy a more reliable Monsoon answer and one persistent way to attack without abandoning defense. Newly played flyers can block immediately, though most still cannot attack without Haste on entry.

**Deck revision.** Two Meganeuropsis replace two Hatzegopteryx. This preserves the Flying plan while moving two slots from seven Biomass to two; Quetzalcoatlus stays at four because it can be played even when its optional entry target is unavailable. Meganeuropsis has Haste, but only 1 HP and no DEF, so it trades durability for an earlier clock.

**Plan.** Attack through empty air lanes while placing Reach defenders where opposing flyers can retaliate. This is a 47-dinosaur, 13-support list: 41 dinosaurs have Flying, six have Reach. It relies on Flying's blocking restriction and biome positioning, not on Ice Age or a Tundra resource engine. Most opposing grounded dinosaurs cannot block a flyer even when they share its biome. Flying and Reach defenders still can, and Reach does not block across biomes.

### Core cards and curve

| Card | Copies | Job |
| --- | ---: | --- |
| Rhamphorhynchus | 4 | One-Biomass evasive opener; also hits Aquatic dinosaurs harder if combat occurs. |
| Tapejara, Dimorphodon | 4 each | Two-Biomass Haste flyers. Tapejara's Runner can reposition for free by tapping, while Dimorphodon must attack if able because of Frenzied. |
| Meganeuropsis | 2 | Two-Biomass Flying Haste attacker. Its combat bonus against a Flying or Size 1 enemy applies when it attacks that dinosaur, not to every unblocked attack. Its 1 HP makes it vulnerable to direct damage. |
| Pteranodon, Pelagornis, Archaeopteryx | 4 each | Three-Biomass air core. Pteranodon's Keen Eyes permits targeting Camo enemies in its biome; Pelagornis gains ATK after migration and moves normally into Wetlands for free; Archaeopteryx adds Haste, Prowler, and Endotherm. |
| Tropeognathus | 4 | Four-Biomass flyer. Hunter can force a *legal* Flying or Reach blocker; its extra combat damage helps against Aquatic or small dinosaurs. |
| Argentavis | 4 | Five-Biomass, 4 ATK flyer with six HP; Gorge heals it after its combat damage destroys an enemy dinosaur. |
| Quetzalcoatlus, Hatzegopteryx | 4 and 1 | Late aerial threats. Quetzalcoatlus attacks on entry; Intimidate and Swallow Whole can affect eligible enemies after it enters, but their absence does not prevent it from being played. Hatzegopteryx has Apex and Puncture to challenge eligible blockers. |
| Plateosaurus, Chalicotherium, Amargasaurus | 2 each | Reach coverage in the lanes most likely to receive a counterattack. Amargasaurus damages a Flying attacker before combat damage when it blocks. |
| Anurognathus | 2 | Zero-ATK Flying blocker and Symbiosis healer for a Size 3 or larger host in the same biome, especially Argentavis or Quetzalcoatlus. |

The **47 dinosaur copies** curve at cost 1: 4, cost 2: 12, cost 3: 14, cost 4: 6, cost 5: 6, cost 6: 4, and cost 7: 1. The 13 support cards cost 1 to 4 Biomass, including two Tectonic Shift. The one-cost slot is thin, but twelve two-cost dinosaurs give the deck more ways to attack or block early. Compost a late threat when it would delay that opening.

### Biome and gameplay sequence

Lead with Rhamphorhynchus or a two-cost Haste flyer, including Meganeuropsis when immediate damage matters more than its survival. Put early attackers in Wetlands or Jungle/Plains when those biomes have no opposing Flying or Reach dinosaur. In Wetlands, non-Aquatic flyers also benefit from the Aquatic-versus-non-Aquatic blocking restriction. Keep a Reach dinosaur in the lane where an opposing flyer threatens your health; place other flyers in a different lane when the opponent concentrates defenders. Normal migration costs 1 Biomass and can move only one biome per dinosaur each turn; use Pelagornis's free normal migration into Wetlands, Tapejara's Runner, **Insular Dwarfism**, or the one-copy **Desperate Migration** to move threats efficiently. Runner taps Tapejara, so use it to set up a later attack rather than expecting to attack immediately after that move.

**Flash Flood** taps all grounded dinosaurs in a chosen Wetlands, Tundra, or Jungle/Plains biome. In the response window after declaring attackers and before blockers are declared, it can turn off grounded Reach blockers in that lane; it also taps your own grounded dinosaurs there and cannot target Scorched Earth. **Evasive Maneuver** can move the sole dinosaur targeted by a pending Instant or Adaptation to an adjacent biome and return that card to its owner's hand if the move succeeds. **Adrenaline Surge** untaps a freshly played or tapped dinosaur and grants Haste for a surprise attack. **Alpha** adds ATK and Apex to an air threat; **Feathered Coat** gives a key non-Endotherm flyer Endotherm and Insulated; **Symbiotic Parasite** draws cards on a durable flyer, ideally one supported by Anurognathus or Argentavis's Gorge.

**Primal Instinct** develops hand and Biomass after a dinosaur enters play. **Catastrophic Impact** removes an essential blocker but may accelerate its controller. **Tectonic Shift** has two copies because Monsoon can stop most flyers from attacking; Endotherm flyers can still operate under Monsoon. **Second Wind** can untap an attached flyer at the end of a turn in which it attacked, making that attacker available to block on the next turn. The deck carries no Phenomenon of its own.

### Weaknesses

Small flyers, especially Rhamphorhynchus, Dimorphodon, and the 1-HP Meganeuropsis, die easily to direct damage or efficient Flying/Reach blocks. Dimorphodon's forced attacks can expose it in a guarded lane. Hunter cannot force an illegal blocker, so Tropeognathus and Quetzalcoatlus cannot pull an ordinary grounded dinosaur into a Flying fight. Reach defenders cover only their own biome, and deploying them costs attacks or Biomass that could otherwise increase pressure. The remaining five-to-seven-cost flyers demand steady composting, while most of its draw and removal tools remain singletons. Monsoon is a severe check unless an Endotherm flyer, Feathered Coat, or Tectonic Shift is available.

Deck file: [sky-lane-pressure.json](./sky-lane-pressure.json)

---

## Apex Big-Body Ramp

**Current rules revision.** The second Overgrowth replaces Threat Display. The deck is more likely to find its Jungle/Plains acceleration, while summoning sickness now leaves newly played big dinosaurs available as blockers. Overgrowth is still a single active Phenomenon and its bonus depends on keeping a dinosaur in the right biome.

**Plan.** Establish land blockers, gain extra Biomass from Feeders and Overgrowth, then play large attackers whose Size and Apex make ordinary blocks difficult. This is a mixed Herbivore/Carnivore ramp deck rather than a Herd cluster: it invests in single large threats and spreads them to favorable lanes. The list contains 48 dinosaurs and 11 distinct support cards.

### Core and curve

| Biomass cost | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dinosaurs | 4 | 8 | 12 | 10 | 2 | 3 | 5 | 3 | 1 |
| Support | 1 | 3 | 6 | 2 | 0 | 0 | 0 | 0 | 0 |

**Simosuchus** (4) is the one-cost land defender. Outside Wetlands it has an extra DEF and takes no combat damage from Flying dinosaurs, although it lacks Reach and therefore cannot normally block Flying attackers. **Chungkingosaurus** (4) and **Stygimoloch** (4) hold the early ground: Nesting can grow extra blockers after Chungkingosaurus survives to Upkeep, while Stygimoloch's Spiked and Crush 1 punish combat. **Plateosaurus** (4) adds Reach in the threatened biome, and **Pachycephalosaurus** (4) supplies a Size 5 blocker with Crush 2.

**Gallimimus** (4), **Nodosaurus** (4), and **Nigersaurus** (3) are the repeatable Biomass engine. Each has Feeder, which gives 1 Biomass at the beginning of your Main Phase if that dinosaur is untapped then. Gallimimus can attack immediately through Haste or move with Runner; Nodosaurus offers the sturdiest Feeder body. Nigersaurus can recoup the normal Biomass cost of one migration through its once-per-turn movement trigger, making lane changes easier. **Overgrowth** (2) adds another Biomass from one tapped Biomass card each turn while you control a dinosaur in Jungle/Plains. Normal composting still matters every turn; these effects accelerate spending, not the size of the Biomass Row.

**Titanoboa** (3) is the first Apex at four Biomass: its Size 6 keeps smaller blockers away when it attacks, and Swallow Whole removes an opposing Size 2 or smaller dinosaur on entry in its biome. **Ankylosaurus** (2) is a Size 7, 5 DEF bridge to the late game. **Diplodocus** (3) is a Size 8 Reach and Stampede payoff. **Acrocanthosaurus** (3) provides Size 7 Apex and Hunter, **Hatzegopteryx** (2) attacks through both Apex and Flying with Puncture, and **Tyrannosaurus Rex** (2) combines Size 8 Apex with Stampede and reduced blocker DEF. **Brachiosaurus** (1) and **Dreadnoughtus** (1) are the Size 9 and 10 top end; Dreadnoughtus adds Stampede and can destroy a Phenomenon when it attacks.

### Support and sequence

**Emergency Composting** can turn a spare card in hand or the Tarpits into 2 Biomass for one turn. **Primal Instinct** selects a card for hand and adds another to the Biomass Row when you already control a dinosaur. These are singletons, so the opening plan is still to compost normally, play a one- or two-cost defender, and deploy a Feeder on turns three or four. Place an early land dinosaur in Jungle/Plains to enable Overgrowth if drawn; then spend the extra Biomass on a Size 6 to 8 threat while retaining blockers. Newly played dinosaurs can block immediately; protect early Feeders until their next Main Phase to gain Biomass.

**Gigantism** gives a chosen dinosaur +2 Size and +2 HP, improving a later Apex attack or making a midrange body harder to block after **Alpha** grants it Apex and +2 ATK. **Crushing Weight** converts a large dinosaur's Size into ATK for one Combat Phase, especially threatening on a Stampede attacker. **Adrenaline Surge** can untap a freshly played large dinosaur and grant Haste, but also forces it to attack if able. **Osteoderm Armor** and **Metabolic Overdrive** help keep a valuable blocker or finisher alive; Overdrive prevents its target from attacking that turn. **Catastrophic Impact** removes one crucial dinosaur at the cost of potentially giving its controller two Biomass cards. **Tectonic Shift** removes an opposing Phenomenon and draws a card if you have a Size 8 or larger dinosaur.

### Biomes and weaknesses

Jungle/Plains is the initial anchor for Overgrowth. Spread large attackers into adjacent Wetlands or Scorched Earth when that bypasses a same-size blocker, but account for 1 Biomass per normal migration. Keep Plateosaurus or a late Diplodocus/Brachiosaurus in the lane where Reach is needed. This list's dinosaurs are non-Aquatic, so in Wetlands they cannot normally block Aquatic attackers; use another lane to pressure that opponent rather than assuming a land wall covers the water. Titanoboa is Ectotherm and cannot attack in Tundra, so favor warmer lanes for it.

The high curve can strand finishers in hand if early Feeder bodies die or Overgrowth is replaced by another Phenomenon. Apex only stops *smaller* dinosaurs from blocking, and Flying/Reach or equal-size bodies can still meet Hatzegopteryx where their other restrictions allow. The deck has little cheap direct removal and can be overrun before its largest dinosaurs can attack. Catastrophic Impact can speed up the opponent, and opposing Size-based removal such as Meteor Shower punishes a board of Size 8 or larger finishers. Compost excess top end rather than missing early plays.

Deck file: [apex-ramp.json](./apex-ramp.json)

---

## Tarpits Reclamation

**Current rules revision.** A second Consume the Weak replaces Scent on the Wind. That gives the deck another sacrifice and healing outlet without losing three or four extra deck cards to Scent. Masiakasaurus still mills on death; with two cards drawn each turn, monitor deck size before looping it.

**Deck revision.** Four Compsognathus replace two Majungasaurus and two Ceratosaurus. The deck now has a one-cost dinosaur that can trade early, fill the Tarpits when it dies, and be returned by Gorgonops. It retains two Ceratosaurus for Unearthed and two Majungasaurus as later Tarpits outlets.

**Plan.** Trade dinosaurs in combat, stock the Tarpits, and turn those losses into durable defenders, discounted threats, and later plays from the Tarpits. This is a resource grind rather than a fast Carnivore swarm. The deck has **48 dinosaurs** and **11 distinct support cards, including two Consume the Weak**. Its main repeatable value comes from dinosaur abilities, so it does not need to draw a particular singleton.

### Core cards

| Cards | Copies | Role |
| --- | ---: | --- |
| Masiakasaurus | 4 | Two-cost Unearthed threat. When it dies, its top-two-card mill supplies Tarpits material; a first Unearthed replay costs 4 Biomass. Gorgonops can instead return it to hand. Repeated deaths can exhaust the deck, so do not throw away every copy. |
| Dire Wolf | 4 | Three-cost Endotherm attacker with Unearthed and same-species Pack Animal. Its first Unearthed replay costs 5 Biomass, then 7 for that physical card. Keep copies together when the Pack bonus matters. |
| Compsognathus | 4 | One-cost opening Carnivore. It can threaten Poison in combat, trade into the Tarpits, and be returned to hand by Gorgonops as a cheap replacement body. |
| Ceratosaurus | 2 | Five-cost Scavenge body that can be played from the Tarpits later. Its first Unearthed replay costs 7 Biomass. Exile an expendable card to heal it rather than spending a valuable Unearthed target. |
| Arthropleura | 4 | Three-cost, Thick Hide blocker with Decompose. When it enters the Tarpits, gain 1 Biomass for that turn. Sacrificing it to Consume the Weak during your Main Phase converts it into immediate Biomass and healing; combat deaths later in the turn may leave little opportunity to spend the Biomass. |
| Armadillosuchus | 4 | Three-cost Scavenge defender. Once damaged, it has +1 DEF; restoring it to full HP removes that conditional bonus, so time Scavenge around the next likely hit. |
| Oviraptor, Daeodon | 4 each | Bone Collector converts every two Tarpits cards into +1 DEF, capped at +3. Oviraptor can lend its current bonus to another dinosaur in its biome for a turn, losing the bonus itself while it is lent. Daeodon supplies a 6 HP Fearsome body. |
| Gorgonops | 4 | Four-cost combat anchor. When its combat damage reduces an enemy to 0 HP or less, return a dinosaur of printed cost 2 or less from your Tarpits to hand, usually Masiakasaurus or a defensive two-drop. |
| Carnotaurus | 4 | Six-cost printed finisher with Fearsome and Gorge. It costs one less per two cards in your Tarpits, down to 3 Biomass. Build the Tarpits before exiling cards for healing to preserve this discount. |
| Majungasaurus | 2 | Four-cost way to spend a dinosaur card from either Tarpits for a 2 HP heal and +1 ATK until end of turn. Prefer an opponent's card or your own card with no useful replay before consuming a recursion target. |
| Beelzubufo, Pulmonoscorpius | 4 each | Two-cost board presence. Beelzubufo is Amphibious and can cover Wetlands combat against Aquatic dinosaurs. Pulmonoscorpius uses Puncture and Venomous to make small trades costly for the opponent. Either is a Gorgonops return target. |

### Curve, support, and sequence

| Biomass cost | 1 | 2 | 3 | 4 | 5 | 6 | Total |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dinosaurs | 4 | 12 | 12 | 14 | 2 | 4 | 48 |
| Other cards | 2 | 7 | 2 | 0 | 1 | 0 | 12 |
| All cards | 6 | 19 | 14 | 14 | 3 | 4 | 60 |

Compost normally on early turns and establish Compsognathus if drawn, then a two-cost defender or Unearthed body. Trade Compsognathus when protecting health or stocking the Tarpits is worth more than its next attack. **Primal Instinct** puts one of the top three cards into hand, one into the Biomass Row, and one into the Tarpits while you control a dinosaur. It helps supply Unearthed bodies and Bone Collector counts without Scent on the Wind's larger deck loss. The automatic two-card draw each turn already makes self-mill more dangerous in a long game.

Trade on the board to reach two, four, and six Tarpits cards for Bone Collector, then play a discounted Carnotaurus. Hold enough Biomass in later turns to replay Dire Wolf or Ceratosaurus with Unearthed instead of assuming that a lost creature is gone. The Unearthed surcharge rises by 2 each time the *same physical card* is played that way. Gorgonops returning Masiakasaurus or Compsognathus to hand does not add an Unearthed surcharge. **Emergency Composting** can exile an expendable Tarpits or hand card for 2 temporary Biomass; **Marrow Extraction** exiles a Tarpits card to heal 4 HP. These, Scavenge, and Majungasaurus compete with Bone Collector and Carnotaurus, so spend the least valuable Tarpits cards first.

**Consume the Weak** (two copies) sacrifices a different dinosaur at resolution to heal a target; Arthropleura is the most useful sacrifice during your Main Phase because Decompose returns 1 Biomass for the current turn. **Shatter Armor** and **Territorial Dispute** help Gorgonops win a same-biome exchange and trigger its recovery ability, but Dispute deals combat damage to both dinosaurs. **Starvation** removes a dinosaur only when its printed cost exceeds its controller's Biomass Row count. **Catastrophic Impact** is unconditional removal but lets that controller add up to two Biomass cards from their deck. **Tar Pit Sinkhole** removes a tapped dinosaur for 5 Biomass, including one tapped to attack. Save these expensive or conditional answers for a threat that would otherwise break the grind.

### Biome plan and weaknesses

Start the Ectotherm defenders Arthropleura, Armadillosuchus, Beelzubufo, and Pulmonoscorpius in **Scorched Earth** when the +2 ATK hot-biome bonus will turn trades in your favor. Cluster Dire Wolves in one biome for Pack Animal. Place Gorgonops where it can fight smaller defenders and return a two-cost body. Use **Beelzubufo in Wetlands** to cover Aquatic combat: most of this deck's non-Aquatic dinosaurs cannot block Aquatic attackers there. Dire Wolf and Daeodon have Endotherm and can contest Tundra without the usual cold attack restriction; the Ectotherms should generally avoid attacking there.

The four Compsognathus improve the first turn, but a one-cost body cannot hold a lane against a developed attacker by itself. Bone Collector and Carnotaurus need Tarpits cards, while Scavenge, Marrow Extraction, Emergency Composting, and Majungasaurus consume them. Unearthed replays become expensive, and Masiakasaurus's death mill plus extra draw can cause a deck-out loss in a very long game. Flying threats can bypass most defenders because this list has no Flying or Reach dinosaur. Most of its removal and draw support are singletons, so protect the board and choose trades with Gorgonops or Decompose in mind.

Deck file: [tarpits-reclamation.json](./tarpits-reclamation.json)

---

## Sharknado

**Current rules revision.** A second Waterspout and Survey the Terrain replace Starvation and Shatter Armor. This directly improves the odds of finding the deck's essential Phenomenon. Survey costs four Biomass, so build the Wetlands board first and use the tutor when it does not forfeit necessary defense.

**Plan.** Draw through your own deck to find one of two **Waterspout** copies, then move an established Aquatic board out of Wetlands and into vulnerable lanes. Until then, build Biomass and pressure Wetlands rather than waiting to play. The list has **48 dinosaurs** (40 Aquatic and eight Amphibious) and **11 distinct support cards**. Here “mill faster” means reaching Waterspout sooner; the deck wins through combat damage.

### Key cards and quantities

| Cards | Copies | Role |
| --- | ---: | --- |
| Coelacanth, Ammonite | 4 each | One- and two-cost Aquatic Feeders. An untapped copy produces an extra Biomass at the start of your Main Phase. Coelacanth has 0 ATK, so it is a resource starter. |
| Diplocaulus, Beelzubufo | 4 each | Cheap Amphibious coverage. They can contest Aquatic dinosaurs in Wetlands and defend land lanes before Waterspout arrives. Diplocaulus cannot be Grappled or Swallowed Whole. |
| Ichthyosaurus, Xiphactinus | 4 each | Three-cost Aquatic Haste attackers. Xiphactinus has Pack Animal value beside another copy, but Frenzied makes it attack when able. Ichthyosaurus can reduce a larger Wetlands attacker's ATK when blocking. |
| Tusoteuthis, Helicoprion | 4 each | Four-cost pressure. Tusoteuthis has Haste, Camo, and Grappler. Helicoprion has Hunter and Crush 1, plus extra damage against enemies with 0 DEF. |
| Dunkleosteus, Liopleurodon | 4 each | Five-cost fighting bodies. Dunkleosteus has 4 DEF, Puncture, and Thick Hide. Liopleurodon has Haste and Hunter and hits wounded dinosaurs harder. |
| Tylosaurus | 4 | Six-cost Haste threat. When blocked, it lowers its blockers' ATK; Crush 1 wears down DEF. |
| Megalodon | 4 | Size 9, 9-ATK finisher with Fearsome, Bleed, and Crush 2. Each damaged or Bleeding enemy dinosaur reduces its printed 8-Biomass cost by one, to a minimum of 5. |
| Waterspout | 2 | The central Phenomenon. It opens land entry and long-distance normal migration for Aquatic dinosaurs while granting Amphibious and Reach and preventing Beached. Only one Phenomenon can be in play at once. |

### Curve and finding Waterspout

| Biomass cost | 1 | 2 | 3 | 4 | 5 | 6 | 8 | Total |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dinosaurs | 8 | 8 | 8 | 8 | 8 | 4 | 4 | 48 |
| Support | 2 | 3 | 3 | 2 | 2 | 0 | 0 | 12 |
| All cards | 10 | 11 | 11 | 10 | 10 | 4 | 4 | 60 |

Compost spare expensive cards, start Coelacanth or Diplocaulus at one Biomass, and establish an Aquatic Feeder when you can leave it untapped for your next Main Phase. Use Haste dinosaurs to contest Wetlands while looking for Waterspout. Sixteen dinosaurs cost at most 2, so the list can develop before the five-cost Phenomenon appears. If Waterspout reaches your hand early, keep it rather than placing it face-down in Biomass.

**Primal Instinct** looks at three cards and can put Waterspout into hand when a dinosaur is in play. **Survey the Terrain** searches the deck directly for a Phenomenon, Adaptation, or Instant; its four-Biomass cost means the first turns still need board and Biomass. **Symbiotic Parasite** draws an additional card each Upkeep but costs its host 1 HP; **Rapid Cell Division** can heal a host. Ordinary two-card draws make the two Waterspouts easier to find, but neither copy is guaranteed on schedule. **Scent on the Wind** remains omitted because it can send Waterspout to the Tarpits.

### Waterspout turns and support

With Waterspout active, you can play Aquatic dinosaurs directly into land biomes or migrate an existing one normally to **any other** biome. Normal migration still costs 1 Biomass and uses that dinosaur's once-per-turn migration. Amphibious lets your Aquatics meet non-Aquatic dinosaurs in Wetlands; Reach lets them block Flying attackers in the same biome. Move a defender to the threatened lane when that protects more health than another attack would gain. Waterspout does not cancel temperature rules, so Ectotherm Coelacanth and Ammonite still need care in cold biomes.

**Emergency Composting** supplies temporary Biomass toward Waterspout or a follow-up play. **Adrenaline Surge** grants Haste and Frenzied for an immediate attack; **Flash Flood** taps grounded dinosaurs in its chosen biome, including yours. **Desperate Migration** and **Evasive Maneuver** move dinosaurs to adjacent legal destinations but do not independently grant Aquatic land entry. **Tectonic Shift** removes an opposing Phenomenon; targeting your own Waterspout would destroy it.

### Weaknesses

Waterspout has two copies, and neither Primal Instinct nor Symbiotic Parasite guarantees drawing it early. Before it arrives, the 40 Aquatic dinosaurs are concentrated in Wetlands, so opponents can attack other lanes. Waterspout is global and can also free opposing Aquatics. If another Phenomenon replaces it while your Aquatics are on land, they may become Beached and lose normal attack and migration access. Four six-cost Tylosaurus and four eight-cost Megalodon can clog an opening hand unless Megalodon's discount is active. Compost excess copies, and avoid drawing recklessly into an empty-deck loss in a long match.

Deck file: [sharknado.json](./sharknado.json)

---

## Herd Blitz — design rationale

**Current rules revision.** Herd Charge replaces Cornered Beast. With two Herbivores attacking from the same biome, the attached dinosaur can push excess damage past blockers. The immediate-block rule makes the cheap Herd bodies useful defenders as soon as they enter, even though they cannot attack on entry without Haste.

### Plan

Herd Blitz is a 60-card, attack-first Herbivore deck. Commit cheap Herd dinosaurs to one primary lane, then attack every turn that produces a favorable exchange or direct damage. Eight natural Haste dinosaurs (four Struthiomimus and four Gallimimus) create pressure on the turn they are played. Sinoceratops and Gigantspinosaurus punish blocks; Woolly Rhinoceros and Shantungosaurus provide the small top end. The deck does not wait for a defensive board or a healing engine. Herd's extra DEF is useful because attackers can survive a block and attack again, but the win condition is repeated combat damage to the opposing player.

Use a normal Biomass placement each Main Phase until three Biomass. Favor composting an extra copy of a high-cost threat or a situational support card over missing a one- or two-cost play. After three, place Biomass when it enables two plays in one turn, a combat instant, or a five- to seven-cost finisher. Emergency Composting is a tempo burst when a card can be exiled profitably; it does not replace the normal placement. Primal Instinct provides one card to hand and another to the Biomass Row when a dinosaur survives. No Phenomenon occupies a turn that could develop attackers.

### Counts and curve

| Type | Cards |
| --- | ---: |
| Dinosaur | 50 |
| Instant | 8 |
| Adaptation | 2 |
| Phenomenon | 0 |
| **Total** | **60** |

| Printed Biomass cost | Cards | Dinosaurs | Support |
| ---: | ---: | ---: | ---: |
| 1 | 10 | 8 | 2 |
| 2 | 19 | 16 | 3 |
| 3 | 24 | 19 | 5 |
| 4 | 3 | 3 | 0 |
| 5 | 2 | 2 | 0 |
| 6 | 0 | 0 | 0 |
| 7 | 2 | 2 | 0 |
| **Total** | **60** | **50** | **10** |

Forty-three dinosaurs cost three or less, and 28 dinosaurs have Herd. The low curve supports a turn-one play, a turn-two follow-up, and multiple attackers before the first expensive threat is cast.

### Card package and quantities

| Role | Cards |
| --- | --- |
| One-cost start, 8 | Aquilops ×4; Hypsilophodon ×4 |
| Two-cost pressure, 16 | Dryosaurus ×4; Protoceratops ×4; Struthiomimus ×4; Stygimoloch ×4 |
| Three-cost attack core, 19 | Sinoceratops ×4; Gallimimus ×4; Megaloceros ×4; Gigantspinosaurus ×4; Plateosaurus ×3 |
| Higher-cost closers, 7 | Iguanodon ×3; Woolly Rhinoceros ×2; Shantungosaurus ×2 |
| Attack and lane tools, 10 | Alpha ×1; Adrenaline Surge ×1; Herd Charge ×1; Crushing Weight ×1; Desperate Migration ×1; Emergency Composting ×1; Evasive Maneuver ×1; Primal Instinct ×1; Shatter Armor ×1; Tectonic Shift ×1 |

Aquilops becomes a two-ATK one-drop when another Herbivore shares its biome. Hypsilophodon is a cheap Herd count with Runner, so it can help choose the fight. Dryosaurus supplies two ATK and Prowler; play it on the opponent's turn when that timing helps preserve Biomass or makes a block awkward. Struthiomimus attacks immediately and can reposition later. Stygimoloch's Crush and Spiked make early blocks costly. Gallimimus is the second Haste threat and can generate Biomass on later turns when left untapped. Sinoceratops has three ATK, Puncture, and a migration attack bonus; it is the key anti-armor attacker. Gigantspinosaurus adds a second Puncture body. Megaloceros is a two-ATK Herd body with Endotherm. Plateosaurus provides three Reach bodies without moving into the defensive top end.

Iguanodon has three ATK and makes a lethal block costly through Death Throes. Woolly Rhinoceros combines Puncture and Stampede to turn blocks into potential player damage. Shantungosaurus is the late closer; Fearsome and Intimidate can break a stalled lane. Alpha's +2 ATK and Apex, Crushing Weight's combat ATK burst, and Shatter Armor turn an otherwise safe block into a poor one. Herd Charge gives an attached attacking Herbivore Stampede when another friendly Herbivore attacks from its biome. Adrenaline Surge grants Haste for an entry-turn attack; it can also ready a dinosaur tapped by an effect before combat. Evasive Maneuver protects against a single-target trick by moving its target; choose an adjacent legal biome. Desperate Migration moves up to two attackers before combat without paying normal migration costs. Tectonic Shift removes an opposing Phenomenon that impedes the attack plan.

### Early turns

- **Opening hand:** Keep at least one one- or two-cost dinosaur and a path to a second play. Favor a one-drop plus Struthiomimus or Dryosaurus. Put a seven-cost Shantungosaurus at the bottom on a mulligan when the rest of the hand cannot develop quickly.
- **Turn 1:** Compost once and play Aquilops or Hypsilophodon into Jungle/Plains. If the opponent has committed there already, place the first unit in Scorched Earth and treat that as the pressure lane.
- **Turn 2:** Compost to two in Main. Play Struthiomimus so it can attack that turn, preferably alongside Aquilops for its bonus, or play Dryosaurus/Protoceratops to grow the primary lane. In Combat, attack with the turn-one dinosaur if the block is favorable or absent. A Runner's movement does not tap it if migrated normally for 1 Biomass; its free Runner movement does tap it, so use the free move when repositioning matters more than attacking this turn.
- **Turn 3:** Compost to three. Add Gallimimus for a same-turn attack, or add Sinoceratops/Gigantspinosaurus to threaten armored blockers next turn. When playing a cheaper dinosaur, use remaining Biomass for a second cheap play if the hand permits. In Combat, attack with surviving early dinosaurs and any Haste newcomer. A turn-three Sinoceratops can block immediately, but without Haste it attacks on a later turn.
- **Turns 4–5:** In Main, deploy Iguanodon or Woolly Rhinoceros when they add real pressure. Migrate Sinoceratops before combat when a neighboring lane has a better target or a clear path; its first migration that turn adds +1 ATK. In Combat, attack with Puncture or Crush threats where a block is likely, and push open-lane damage with the cheap bodies. Use a combat trick to win the exchange that matters. Shantungosaurus is a later closer if the opponent stabilizes.

### Biome and combat plan

Jungle/Plains is the default primary lane: it has two adjacent escape routes, and its position lets the herd shift toward an undefended Wetlands or Scorched Earth. Keep Aquilops with another Herbivore and keep most Herd bodies together for DEF. Put a Runner or a new Haste body into Scorched Earth when the opponent overcommits to the center; forcing a defender to cover two lanes is more valuable than keeping every dinosaur in a single pile. Prefer migration during Main before combat. A dinosaur moved out of combat stops dealing damage, so Desperate Migration is for setting up an attack lane, not for adding combat damage after blockers are declared.

Against ordinary ground blockers, lead with Stygimoloch's Crush, Sinoceratops or Gigantspinosaurus's Puncture, or the larger body's combat trick. Against a single large blocker, Shatter Armor or Alpha can make an attack viable; if neither is available, pressure the adjacent biome instead of feeding creatures into it. Stampede on Woolly Rhinoceros matters only after enough damage is assigned to defeat blockers. Shantungosaurus forces at least two legal blockers unless another effect changes that restriction. Plateosaurus can block Flying enemies in its own biome, but the deck should normally race rather than hold back the whole herd.

Wetlands can be used as an evasive route against Aquatic defenders: Aquatic and non-Aquatic dinosaurs normally cannot block each other there. The same rule can expose this deck to Aquatic attackers, so do not move the full herd there unless racing is favorable. Tundra is a secondary lane when the opponent leaves it open; Endotherm Megaloceros and Woolly Rhinoceros are especially useful under Ice Age. Tectonic Shift is the main answer to a Phenomenon that shuts down the planned lane.

### Weaknesses and matchup expectations

This is a pressure plan, not a tested match record. Its main failure mode is losing the first two waves of small dinosaurs before they connect. Sweepers, repeatable damage, and efficient blockers with high HP can exhaust the hand; Primal Instinct offers limited refill. Flying pressure is another concern because only three Plateosaurus have Reach. Aquatic decks can be difficult to block in Wetlands, and Ice Age reduces ATK on most of this list. Against slow ramp or control, the cheap curve and two-lane pressure should force early answers. Against opposing rush, the Herd DEF bonus, Spiked Stygimoloch, and strong early body count can preserve attackers, but racing decisions matter. Against armor-heavy midrange, keep Puncture attackers alive and reserve Shatter Armor or Crushing Weight for a pivotal combat.

### Why this is distinct from Herd Guard

Herd Guard's list invests in Chasmosaurus, Nodosaurus, Tenontosaurus, Parasaurolophus, protection, DEF Adaptations, and Overgrowth. Herd Blitz instead uses a more aggressive package and uses four Aquilops, four Struthiomimus, four Stygimoloch, four Megaloceros, four Gigantspinosaurus, three Iguanodon, and two Woolly Rhinoceros to raise the number of early attacks and meaningful blocks. It also runs four Gallimimus rather than three and adds Alpha, Adrenaline Surge, Herd Charge, Crushing Weight, Desperate Migration, Evasive Maneuver, Emergency Composting, and Shatter Armor as attack tools. The play pattern is to choose and attack a lane early, force a second lane when contested, and spend tricks to convert blocks into damage.

Deck file: [herd-blitz.json](./herd-blitz.json)

---

## Spiked Herbivores: Thornline Crush

**Current rules revision.** Hold the Line and Protective Ribs replace Metabolic Overdrive and Shatter Armor. The Spiked plan benefits from surviving a declared block and punishing Puncture attackers; new dinosaurs can now make such blocks on their entry turn.

**Deck revision.** Two Chungkingosaurus make the Spiked opening less dependent on reaching three Biomass. Two Beelzubufo give the deck Amphibious blockers in Wetlands. One Amargasaurus replaces a Diplodocus as an earlier Reach blocker that deals 2 damage ignoring DEF when it blocks a Flying attacker. These are playtest changes, not measured improvements yet.

### Plan and route to victory

Play a compact Herbivore combat deck, mostly in Jungle/Plains. Establish low-cost attackers with Crush and keep Spiked bodies ready to block on the opponent's turn. An opponent who blocks a Crush attacker loses current DEF before combat damage, and that armor damage persists. An opponent who attacks into a ready Spiked defender takes 2 damage ignoring DEF before combat damage; Kentrosaurus adds Bleeding, Sauropelta deals 3 to Size 3 or smaller attackers, and Shunosaurus also applies Crush 1 when it counterattacks. These exchanges make both attacking and blocking expensive, but the deck must still attack: trade armor and HP away, then convert a favorable lane into player damage.

The clearest finish is Woolly Rhinoceros (3): Puncture defeats defenders through their remaining armor, and Stampede carries excess ATK to the opposing player. Alpha gives one Rhinoceros +2 ATK and Apex; Crushing Weight turns its Size into an additional combat-phase ATK burst. Diplodocus (1) offers another Stampede threat and Reach. Therizinosaurus (2) supplies a separate threat: in an otherwise empty friendly biome its Territorial bonus makes it a 6-ATK Double Strike attacker that can force substantial damage or a bad block. Gigantspinosaurus (4) is an efficient Puncture attacker against heavily armored boards. Continue to send unblocked attackers through a second lane rather than waiting indefinitely behind a defensive wall.

### Composition and curve

60 cards: 48 Dinosaurs, 8 Instants, 4 Adaptations, 0 Phenomena. Printed Biomass cost curve across all 60 cards: cost 1: 7; cost 2: 12; cost 3: 18; cost 4: 12; cost 5: 10; cost 6: 1. Dinosaur curve alone: cost 1: 4; cost 2: 8; cost 3: 13; cost 4: 12; cost 5: 10; cost 6: 1. Twelve dinosaurs now cost at most 2 instead of eight. Composting, Gallimimus Feeder, and Emergency Composting support the remaining four- and five-cost bodies.

### Key cards and quantities

- Early bodies: Aquilops ×4, Stygimoloch ×4, Chungkingosaurus ×2, Beelzubufo ×2, Gallimimus ×2. Aquilops can start the damage race; Stygimoloch is the first Spiked/Crush hinge. Chungkingosaurus adds a cheap Spiked blocker and later Nesting. Beelzubufo is Amphibious, so it can block Aquatic attackers in Wetlands, but it does not have Spiked or the Herbivore trait. Gallimimus is a flexible Feeder, not the primary threat.
- Armor-breaking attackers: Pachycephalosaurus ×4 (Crush 2), Castoroides ×3 (Crush 1 and denies enemy migration into its biome), Shunosaurus ×4 (Crush 1, Spiked, and Crush on its counterattack), Ankylosaurus ×2 (Crush 2 and 5 DEF).
- Spiked line: Gigantspinosaurus ×4 (Puncture and cannot be Grappled), Styracosaurus ×3, Kentrosaurus ×3 (Bleeding on block), Sauropelta ×2 (Intimidate and extra Spiked damage against small attackers), Stegosaurus ×2 (4 ATK, 3 DEF). The Spiked keyword is defensive only: these dinosaurs must actually be declared as blockers to deal its precombat damage.
- Finishers and Flying defense: Woolly Rhinoceros ×3, Therizinosaurus ×2, Diplodocus ×1, Amargasaurus ×1. Rhinoceros combines Puncture and Stampede; Therizinosaurus rewards an isolated attacking lane; Diplodocus adds Stampede and a late Reach blocker. Amargasaurus has Reach at five Biomass and damages a Flying attacker before combat damage when it blocks in the same biome.
- Instants, one each: Crushing Weight for a Stampede burst; Adrenaline Surge for Haste/Frenzied; Emergency Composting for temporary Biomass; Primal Instinct for card selection and Biomass; Evasive Maneuver to escape a targeted effect; Tectonic Shift against a Phenomenon; Reinforce for armor damage; Hold the Line to give a blocker +1 ATK and prevent its next 2 combat damage.
- Adaptations, one each: Alpha, Osteoderm Armor, Rapid Cell Division, Protective Ribs. Protective Ribs reduces Puncture combat damage to its attached blocker by 1; keep it on a dinosaur that can block in the contested biome.

### Early turns

- Turn 1: Compost; play Aquilops if drawn. It enters untapped and may block immediately, though it cannot attack that turn without Haste. Prefer Jungle/Plains for a land-based main lane.
- Turn 2: Compost and play Stygimoloch or Chungkingosaurus into the contested biome. Either can block immediately if it enters untapped. Play Beelzubufo in Wetlands when an Aquatic attack needs covering. Attack with Aquilops if it can do profitable damage.
- Turn 3: Compost; play Gigantspinosaurus to threaten armored blockers, Pachycephalosaurus to strip DEF on attacks, or Castoroides to hold an important biome against enemy migration. If Gallimimus is the available play, keep it untapped when its next Main Phase Feeder matters more than a 1-ATK attack.
- Turn 4: Compost and deploy Shunosaurus, Styracosaurus, Kentrosaurus, or Sauropelta based on the opposing board. Attack with a ready Crush dinosaur to wear down a blocker. Keep a ready Spiked dinosaur available for the opponent's next combat when that prevents more damage than its own attack would deal.
- Turn 5 onward: Add Stegosaurus, Ankylosaurus, Woolly Rhinoceros, Therizinosaurus, or Amargasaurus. Put Amargasaurus in the Flying attacker's biome if its block trigger can matter. Spend a trick only when it changes the race or secures a kill. A turn of Rhino plus a later Crushing Weight can end a stalled lane; do not spend the single copy into an opponent's open response without a reason.

### Biomes and combat

Jungle/Plains is the default assembly lane. Put a second threat in Wetlands or Scorched Earth when a defender can be bypassed or the opponent has concentrated blockers elsewhere. Normal migration costs 1 Biomass and is once per dinosaur per turn; plan its cost in the Main Phase. Castoroides can stop enemies from migrating into its biome, helping preserve a route to the opponent. A blocker must be in the attacker's biome, so spreading threats can make a board of expensive defenders less effective. None of the chosen dinosaurs is Aquatic, so Wetlands does not expose them to Beached. Put Beelzubufo in Wetlands to block Aquatic attackers; ordinary Herbivores still cannot make that block. Beelzubufo is Ectotherm, so avoid relying on its attack in cold Tundra.

Crush triggers after blockers are declared and leaves persistent armor damage. This matters against thick defenders even if the first attack does little HP damage. Spiked triggers when declared as a blocker and deals damage before ordinary combat; an attacker killed by that trigger cannot deal its normal combat damage. Shunosaurus is the rare bridge between the two plans: its text also makes Crush 1 apply when it counterattacks as a blocker. Do not assume other Crush dinosaurs strip armor merely by blocking. Stampede on Rhinoceros and Diplodocus converts a won block into player damage; without Stampede, a blocked attacker deals no player damage if its blocker leaves combat.

### Weaknesses and matchups

Fast Flying attacks remain a pressure point because only Amargasaurus and Diplodocus have Reach, at five and six Biomass. Amargasaurus can punish one Flying attacker in its biome, but neither Reach dinosaur covers every lane. Beelzubufo gives the deck two Amphibious blockers for Aquatic attackers in Wetlands; two copies are not a guaranteed early draw and the other dinosaurs still cannot make those blocks. Removal and Adaptation destruction can break up the one-card finishing combinations. Large HP/DEF walls may demand repeated Crush attacks before Rhino can push damage through. The added two-cost dinosaurs improve the opening, but its ten five-cost dinosaurs can still make a slow hand.

Against small ground rush, ready Stygimoloch, Sauropelta, and Kentrosaurus make attacks costly while Aquilops and Gigantspinosaurus race back. Against armored midrange, use repeated Pachycephalosaurus/Ankylosaurus Crush attacks and Gigantspinosaurus Puncture. Against passive defense, split biomes and close with Rhinoceros Stampede or Territorial Therizinosaurus. Do not play as a pure stall deck: the opponent can choose not to attack into Spiked blockers, so pressure must come from your attacks.

### Distinction from existing decks

The existing Herd Guard list relies on Herd scaling, Nodosaurus/Chasmosaurus-style defensive bodies, and broad durability. This list has no Herd engine and only two Gallimimus from that dinosaur suite. Its central cards are Shunosaurus, Stygimoloch, Pachycephalosaurus, Gigantspinosaurus, and the other Spiked/Crush bodies; its victory line uses Puncture/Stampede and an isolated Double Strike attacker. It also differs from Herd Blitz by playing for persistent armor damage and punishing counterattacks instead of maximizing early Herd attacks. The GUID-plus-quantity deck list was checked against all existing sample-decks JSON lists and matched none exactly.

Deck file: [spiked-herbivores.json](./spiked-herbivores.json)

---

## Feeder Herbivores

**Current rules revision.** The second Overgrowth and Land Bridges replace Starvation and Shatter Armor. The deck now finds its ramp Phenomenon more often and can defend adjacent land lanes with its larger dinosaurs. Feeder still checks at the beginning of Main Phase, so entering untapped does not grant Biomass immediately.

**Deck revision.** Four Beelzubufo replace one each of Argentinosaurus, Triceratops, Stegosaurus, and Ankylosaurus. This trades redundant expensive bodies for early Amphibious blockers without reducing the 15-card Feeder engine. Beelzubufo is a Carnivore, so it cannot receive Herding Call's Herbivore-only bonus; Osteoderm Armor can still attach to it.

### Plan

Build a survivable board, then use untapped Feeder Herbivores to cast large bodies ahead of the normal one-Biomass-per-turn curve. The core is four Gallimimus, four Nodosaurus, four Nigersaurus, and three Parasaurolophus: 15 Feeder cards. Keep these alive and untapped at the beginning of the Main Phase; they pay for Diplodocus, Apatosaurus, and Dreadnoughtus. Overgrowth and Primal Instinct provide additional ramp. Spending Feeder Biomass on new bodies is preferable to spending it on minor attacks or routine migration.

The deck has 60 cards: 49 dinosaurs, 7 Instants, 1 Adaptation, and 3 Phenomenon cards. Printed cost curve across all cards: cost 1: 6; cost 2: 13; cost 3: 16; cost 4: 15; cost 5: 3; cost 6: 3; cost 7: 2; cost 9: 2. There are 35 cards at cost 1 to 3; seven cards cost 6 or more. Fifteen dinosaurs cost at most 2, up from eleven.

### Key cards and quantities

- Early board: Simosuchus 4, Beelzubufo 4, Protoceratops 3, Chungkingosaurus 2, Stygimoloch 2, Pachycephalosaurus 3, Plateosaurus 2, Gigantspinosaurus 2, Castoroides 2. Simosuchus is a cheap blocker outside Wetlands; Beelzubufo can block Aquatic attackers in Wetlands and ordinary land attackers, but is not a Herbivore. Stygimoloch's Spiked and Pachycephalosaurus's Crush make attacks costly. Plateosaurus adds Reach. Chungkingosaurus can produce Hatchlings on later Upkeeps for additional bodies, though these are not Biomass cards.
- Feeder engine: Gallimimus 4, Nodosaurus 4, Nigersaurus 4, Parasaurolophus 3. Gallimimus enters untapped and can start feeding on the next turn if it survives. Nodosaurus's printed 3 DEF and Thick Hide help retain the resource engine. Nigersaurus has 6 HP and can shift lanes when needed; its migration trigger refunds the normal 1 Biomass migration cost once per turn. Parasaurolophus also supports nearby Herbivores' DEF when it gains Herd bonuses, but its main job here is Feeder.
- Bridge and threats: Triceratops 1, Ankylosaurus 1, Stegosaurus 1, Diplodocus 3, Apatosaurus 2, Dreadnoughtus 2. The remaining five-cost dinosaurs stabilize combat while ramp is assembled. Diplodocus's Stampede, Apatosaurus's attack damage and Reach, and Dreadnoughtus's Stampede and Devastate turn extra Biomass into pressure. The two Dreadnoughtus are now the nine-cost top end.
- Support: Overgrowth 2, Land Bridges 1, Primal Instinct 1, Emergency Composting 1, Evasive Maneuver 1, Herding Call 1, Osteoderm Armor 1, Tectonic Shift 1, Flash Flood 1, Crushing Weight 1. Overgrowth rewards a dinosaur in Jungle/Plains. Land Bridges can let a Size 3 or larger dinosaur block an attacker in an adjacent land biome, if all other restrictions permit it; opponents also benefit while it is active. Primal Instinct supplies a hand card and Biomass when a dinosaur is present. Emergency Composting gives one-turn acceleration.

### Opening turns

1. Compost a card each turn when possible. On turn one, play Simosuchus if available, preferably outside Wetlands so it gains its printed defensive bonus. Otherwise retain an early dinosaur and avoid composting the only playable one.
2. On turn two, use Protoceratops, Stygimoloch, Chungkingosaurus, or Beelzubufo to occupy the lane being attacked. Beelzubufo belongs in Wetlands when an Aquatic attack needs covering. Preserve a Feeder and a large payoff in hand when choosing compost material. A second early body matters more than an early attack into a losing trade.
3. On turn three, play Gallimimus when possible; Haste permits an immediate attack, while it can also block on entry. A block or attack taps it. Pachycephalosaurus, Plateosaurus, and Castoroides are defensive alternatives. Primal Instinct is best after a dinosaur is already in play and when the next Biomass threshold matters.
4. On turn four, an untapped Gallimimus makes four Biomass Row cards produce an effective five for the turn. Play Nodosaurus, Nigersaurus, or Parasaurolophus and preserve the board. Overgrowth is an option if Jungle/Plains will remain occupied; it competes with playing another Feeder now.
5. From turn five, one surviving Feeder plus five Row cards reaches Diplodocus at six. Two Feeders reach Apatosaurus at seven. At turn six, three Feeders plus six Row cards reach a nine-cost finisher, subject to actually drawing and retaining those pieces. These are conditional targets, not guaranteed curves. Continue normal composting so the deck can cast threats even if Feeders die.

Feeder checks untapped status at the beginning of Main Phase, after the normal turn untap. A Feeder that blocked on the previous opponent turn normally untaps in time; a Feeder played during the current Main Phase missed that phase's beginning and cannot produce that turn. Biomass gained during Main Phase does not carry to later turns.

### Biomes and combat

Jungle/Plains is the default center lane: it enables Overgrowth and connects to Wetlands and Scorched Earth. Put Simosuchus on land for its extra DEF and Beelzubufo in Wetlands when Aquatic attackers are present. Place early blockers in the opponent's active lane rather than concentrating every body in one biome. A surviving Plateosaurus or later Apatosaurus can cover Flying attacks in its own biome through Reach. Feeder creatures should block when needed to protect health, but avoid exposing them to low-value trades when a different blocker can absorb the attack.

Use the remaining five-cost armored dinosaurs to hold a biome while the late Longnecks enter untapped and can block immediately. Diplodocus and Dreadnoughtus carry Stampede, so blocking them does not always stop player damage. Apatosaurus clears small enemies in its biome when it attacks. Migration costs 1 and does not tap; avoid it solely for positioning when it delays a key cast. Nigersaurus's once-per-turn migration Biomass refunds that normal cost, but does not itself increase available Biomass after paying for the migration.

### Weaknesses and matchups

Fast aggressive decks can attack before turn-three and turn-four Feeders begin producing. The four Beelzubufo improve the early curve and cover Aquatic attackers in Wetlands, but each is a small blocker and an ordinary Herbivore still cannot block an Aquatic attacker there. Prioritize early blockers and use Flash Flood or a timely Land Bridges block against other threats. Flying pressure is harder to contain until Plateosaurus or Apatosaurus is placed in the correct biome; Flash Flood is a temporary answer, not permanent coverage. Removal aimed at Feeder cards can delay nine-cost threats several turns, so keep composting and use the five- and six-cost bodies as the backup curve. A resolved Meteor Shower threatens the largest dinosaurs. Opposing control decks that replace Overgrowth or remove the first large threat demand measured deployment; Tectonic Shift answers a Phenomenon. Cutting one copy each of several expensive bridges leaves fewer redundant late plays if an early blocker fails.

### Distinction from Herd decks

Herd Guard emphasizes Herd-based DEF, protection, and a dense defensive formation; this list's defining engine is 15 Feeders plus Overgrowth and Primal Instinct, followed by three six-cost, two seven-cost, and two nine-cost dinosaurs. Its early creatures preserve health until those casts, rather than being the primary win condition. Herd Blitz instead concentrates on cheap attacks and early combat pressure. This list accepts some slower starts to cast large Stampede and Reach threats, while Beelzubufo supplies an earlier Wetlands defense. The exact GUID-and-quantity list is distinct from every existing sample deck checked.

Deck file: [feeder-herbivores.json](./feeder-herbivores.json)

---

## Support Toolbox

**Current rules revision.** A second Tectonic Shift, Survey the Terrain, and Hold the Line replace Thick Skull, Meteor Shower, and Scent on the Wind. This keeps the 30/30 experiment while giving it a repeatable Phenomenon answer, a support tutor, and a blocker trick. Thirty support cards can still clog hands without a dinosaur; the extra draw helps locate one but does not make support cards playable without targets.

### Plan

This 60-card deck splits evenly between 30 dinosaurs and 30 non-dinosaur cards. Its main threat is a small, repeatable board of cheap attackers; its varied Instants and Adaptations turn those attackers into favorable combats, keep them alive, or clear a lane. This is a tempo and interaction deck, not a plan to hold spells until one large dinosaur arrives. Compost narrow cards when their matchup is absent; the eight one-cost dinosaurs and eight two-cost dinosaurs give the support cards reliable targets.

Establish a dinosaur in Jungle/Plains when possible to turn on Overgrowth and Ambush. Use The Great Oasis instead when a damaged board needs repeated healing. Only one Phenomenon can remain in play, so these are alternate phases of a game, not a simultaneous engine. Overgrowth's extra Biomass helps hold an Instant after playing a body. Gallimimus supplies another Biomass when it reaches your Main Phase untapped; attacking it every turn sacrifices that benefit.

### Counts and cost curve

| Type | Cards | Cost 1 | Cost 2 | Cost 3 | Cost 4 | Cost 5 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Dinosaur | 30 | 8 | 8 | 8 | 6 | 0 |
| Instant | 20 | 6 | 5 | 6 | 2 | 1 |
| Adaptation | 8 | 2 | 5 | 1 | 0 | 0 |
| Phenomenon | 2 | 0 | 0 | 1 | 1 | 0 |
| **Total** | **60** | **16** | **18** | **16** | **9** | **1** |

There are no cards above cost 5. The dinosaur curve has 16 cards at cost 1–2. Most support cards appear once; Tectonic Shift has two copies to protect against a hostile Phenomenon. The 30 support slots retain breadth while Survey the Terrain can find a particular answer.

### Key cards and quantities

- **4 Compsognathus, 4 Rhamphorhynchus:** cost-one board presence. Compsognathus threatens Poison Counters when its combat damage gets through to a dinosaur. Rhamphorhynchus supplies a cheap Flying lane and can block Flying attackers in its biome.
- **4 Guanlong, 4 Smilodon:** cost-two pressure. Guanlong's Prowler gives a response-window dinosaur play; Smilodon is a 3-ATK attacker that rewards a cleared lane. These provide useful early bodies for the support spells.
- **4 Gallimimus, 4 Pachycephalosaurus:** Gallimimus is a Haste threat or an untapped Feeder for future Biomass. Pachycephalosaurus is a 3-HP, 2-DEF blocker with Crush 2 that can anchor an Adaptation and force useful combats.
- **4 Tropeognathus, 2 Titanoboa:** finishers at cost four. Tropeognathus attacks through a Flying lane and fights Aquatic or small dinosaurs well. Titanoboa's Apex and Grappler pressure larger ground lanes; its 3 HP means protection matters.
- **1 each Alpha, Feathered Coat, Gigantism, Insular Dwarfism, Osteoderm Armor, Rapid Cell Division, Symbiotic Parasite, Venom Glands:** the eight Adaptations have distinct jobs. Put Armor or Cell Division on a body likely to stay. Parasite draws cards but costs its host 1 HP each Upkeep, so favor a healthy Tropeognathus or a protected/healing host. Gigantism helps a survivor and enlarges an Apex blocker restriction; Insular Dwarfism is for free migration when size is less important.
- **1 each Overgrowth and The Great Oasis:** choose Biomass acceleration or repeated healing according to the board. Both reward the central biomes; Oasis also heals both players' dinosaurs there, so replace it or avoid it when it benefits the opponent more.
- **1 each Shatter Armor, Crushing Weight, Cornered Beast, Territorial Dispute, Catastrophic Impact, Tar Pit Sinkhole:** combat and removal tools. Shatter Armor supports a high-ATK trade; Crushing Weight scales with Size during Combat; Cornered Beast turns a wounded survivor into a Puncture/Double Strike threat. Territorial Dispute requires two legal dinosaurs in the same biome. Catastrophic Impact gives its target's controller optional Biomass, so reserve it for a threat whose removal is worth that cost. Sinkhole needs a tapped target.
- **1 each Evasive Maneuver, Desperate Migration, Adrenaline Surge, Primal Instinct, Emergency Composting, Survey the Terrain:** protection, lane changes, tempo, and card selection. Evasive Maneuver requires a pending one-target Instant or Adaptation and a legal move. Primal Instinct requires a dinosaur at resolution. Survey the Terrain searches for a support card and shuffles, but costs four Biomass.
- **1 each Ambush, Flash Flood, Marrow Extraction, Shedding, Starvation, Hold the Line**, plus **2 Tectonic Shift:** matchup tools. Flash Flood can tap friendly grounded dinosaurs too; Marrow Extraction needs a card in your Tarpits to exile. Shedding removes all Adaptations from its target. Hold the Line protects one blocking dinosaur from the next 2 combat damage and adds +1 ATK. Tectonic Shift answers opposing Phenomena, and its second copy makes that answer more accessible.

### Early turns

1. **Turn 1:** Compost a narrow matchup card or an expensive card that cannot be played soon. Play Compsognathus or Rhamphorhynchus if available, usually in Jungle/Plains. The first player draws one card on their first turn, so preserve a playable dinosaur in the opener; use the allowed opening-hand redraw if the hand has only support.
2. **Turn 2:** Add Guanlong or Smilodon, or hold Guanlong for a response window when timing matters. Keep one Biomass available for a cheap Instant only when it has a live use; building the board takes priority over pretending a conditional trick is always active. A one-cost Adaptation can protect an established target or improve positioning.
3. **Turn 3:** Use Gallimimus for immediate Haste pressure or leave it untapped to gain Feeder Biomass on your next Main Phase. Pachycephalosaurus gives a defensive center and a safe place for Armor or Cell Division. Primal Instinct can convert a stable board into a card, Biomass, and a Tarpits card.
4. **Turn 4 and after:** Deploy Tropeognathus or Titanoboa, or play Overgrowth with a dinosaur already in Jungle/Plains. Keep Biomass for removal or combat tricks when a threatening attack/block is imminent. Use Oasis to repair a damaged board, understanding that it replaces Overgrowth.

### Biomes and combat

Jungle/Plains is the default anchor because Overgrowth needs a friendly dinosaur there and Oasis heals it. Spread a Flying attacker into an unguarded lane when that gives damage, but keep enough defense in the lane an opponent can attack. Wetlands is a useful Oasis/Ambush lane for non-Aquatic dinosaurs, yet non-Aquatic blockers cannot normally stop Aquatic attackers there; rely on removal or shift the fight to a land biome. Tundra and Scorched Earth are flanking lanes when the opponent leaves them open. Migration costs 1 Biomass and each dinosaur normally migrates only once per turn; use Insular Dwarfism or Desperate Migration when repositioning is worth a card.

Declare attacks with the opponent's available same-biome blockers in mind. Hold Shatter Armor or Crushing Weight until a real combat can be won, and use Cornered Beast only when its target has at most 2 HP remaining. A blocked attacker without Stampede does not hit the player even if its blocker leaves play, so clear a blocking lane before declaration if face damage is the goal. Flying attackers still need to account for Flying or Reach blockers. Keep a healthy, untapped Gallimimus when Feeder Biomass and a defensive blocker matter more than one attack.

### Weaknesses and matchups

Twenty-nine different support cards still create uneven draws, although Tectonic Shift has two copies and Survey the Terrain can search for a needed category. Some are dead until the opponent presents the right target, and playing multiple Adaptations on one dinosaur risks losing all of them when it leaves. The deck also has only 30 dinosaurs, so an opening hand with no playable body can strand Primal Instinct and several buffs. Compost narrow answers, protect a durable host, and avoid putting every Adaptation on one threat.

Against early swarms, the cheap bodies and combat tricks contest lanes, but several one-HP dinosaurs die easily and a crowded ground biome can make Flash Flood symmetrical. Against large Apex/ramp threats, Starvation can catch a threat ahead of its Biomass Row, targeted removal buys time; Catastrophic Impact can accelerate that opponent, so use it carefully. Against Flying decks, Rhamphorhynchus and Tropeognathus can block in the same biome, and targeted removal covers gaps. Against Aquatic decks, do not depend on ordinary non-Aquatic Wetlands blocks; Tropeognathus's Aquatic combat bonus and the Instants matter more. Against Phenomenon-centered decks, Tectonic Shift is the direct answer, while either of our Phenomena can replace the current one if timing allows.

### Why it is distinct from Herd Guard

Herd Guard uses 50 dinosaurs and 10 non-dinosaur cards, stacking Herbivore/Herd defense and fielding several large bodies. Support Toolbox uses 30 dinosaurs and 30 non-dinosaur cards, mostly small Carnivore and Flying threats, and spends its slots on migration, draw, removal, protection, and combat timing. Its defense is a small number of durable blockers plus response-window decisions; it wins by opening a lane and keeping tempo, rather than accumulating Herd bonuses.

Deck file: [support-toolbox.json](./support-toolbox.json)

---

## Reactive Prowler Tempo

Deck: [reactive-prowler-tempo.json](./reactive-prowler-tempo.json)

### Plan and exact packages

Play cheap Carnivores into the biome the opponent is likely to contest, then use Prowlers and Instants to turn declared attacks, blockers, and targeted effects into favorable trades. The deck has 34 dinosaurs and 26 Instants. Its 18 Prowlers are 4 Guanlong (2 Biomass), 4 Troodon (3), 4 Archaeopteryx (3), 4 Utahraptor (4), and 2 Concavenator (4). Guanlong supplies the cheapest surprise blocker. Troodon brings Camo and Corrosive Spit, so it can punish an Adaptation-bearing attacker when it blocks. Archaeopteryx offers a flying blocker and Haste; Concavenator has 5 ATK in Wetlands and can attack the turn it enters there. Utahraptor gives a sturdier 4-cost body. Prowler permits entry during an Instant response window, including after attackers are declared and before blockers are declared. A Prowler entering after blockers are declared cannot join that combat.

The 16 supporting dinosaurs are 4 Compsognathus (1), 4 Velociraptor (2), 4 Smilodon (2), and 4 Deinonychus (3). Compsognathus gives an actual turn-one play; Velociraptor gives Haste pressure; Smilodon gives 3 ATK and Puncture against DEF; Deinonychus gives a larger attack and its +1 ATK bonus to other Raptors in its biome. Pack Animal itself counts matching Species, so do not assume Velociraptor, Deinonychus, and Utahraptor boost one another through that keyword.

The 26 Instants are exactly 2 each of Emergency Composting, Evasive Maneuver, Scent on the Wind, Hold the Line, Starvation, Shatter Armor, Desperate Migration, Apex Roar, Catastrophic Impact, Lost Trail, Crushing Weight, Territorial Dispute, and Primal Instinct. Emergency Composting converts an exiled card plus 1 Biomass into 2 Biomass for the current turn, enabling a response that otherwise costs one more than the untapped row can supply. Scent on the Wind finds the Carnivore body the hand lacks, and Primal Instinct adds a card and a Biomass-row card if a dinosaur is already in play. Evasive Maneuver and Apex Roar answer single-target effects; Hold the Line and Lost Trail improve blocking trades. Desperate Migration can reposition up to two dinosaurs, including a blocker already in combat, while Shatter Armor, Crushing Weight, and Territorial Dispute help win contested biomes. Starvation catches dinosaurs played ahead of their controller's row size. Catastrophic Impact is the emergency answer to a large threat, with the real cost of potentially giving its controller two Biomass-row cards.

### Curve and Biomass

The 60-card cost curve is 10 cards at 1, 26 at 2, 18 at 3, and 6 at 4 Biomass; nothing costs more than 4. Of the dinosaurs, 4 cost 1, 12 cost 2, 12 cost 3, and 6 cost 4. Compost a card on each early Main Phase if possible. Biomass taps only when paying a cost, and unspent Biomass disappears at the end of that turn; reserve **untapped cards in the row**, rather than pre-generating Biomass. A row card tapped during your own turn stays tapped through the opponent's following turn until your next Untap. At 3 row cards, playing a 2-cost body on your Main Phase leaves one untapped for Evasive Maneuver, Scent, or Emergency Composting. At 4 row cards, a 2-cost body can coexist with a held 2-cost answer or Guanlong. If a particular response requires all available Biomass, leave it all untapped instead of spending speculatively.

### Opening turns and response discipline

Keep an opening hand with early compost material and a cheap dinosaur, ideally Compsognathus or a 2-cost body. On turn one, compost and play Compsognathus when available. On turn two, deploy Guanlong, Velociraptor, or Smilodon during your Main Phase when the opponent is declining combat, or reserve two untapped Biomass for Guanlong at an actual response window. On turns three and four, develop Troodon/Deinonychus or Archaeopteryx, then leave one or two Biomass available when a combat trick or instant-speed Prowler would change the next attack. Archaeopteryx can attack the turn it enters because of Haste; a newly played ordinary Prowler can block but cannot attack that turn.

Response windows arise from plays, abilities, and the combat declaration steps. If the opponent does not offer a useful window, use the next own Main Phase to build the board and compost; do not plan to hold a Prowler in hand indefinitely. If the opponent passes without attacking, saved Biomass is a tempo cost, so preserve it only when the threatened play justifies that cost. After attackers are declared, a Prowler can enter in that window before blocker declaration; place it in the attacker's biome and obey any Flying, Apex, and Wetlands blocking restrictions. Evasive Maneuver only returns an unresolved Instant or Adaptation with exactly one dinosaur target if the target can move to a legal adjacent biome. Apex Roar only redirects an unresolved enemy Instant with exactly one dinosaur target. Do not bank on either as general counterspells.

### Biomes, combat, and matchups

Concentrate Guanlong, Troodon, Utahraptor, and Deinonychus where a ground fight is likely. Use the Wetlands for Concavenator's +1 ATK and entry Haste, but remember that these non-Aquatic bodies cannot ordinarily block Aquatic attackers there. Archaeopteryx can pressure over ground blockers or guard against Flying, and its Endotherm makes Tundra less awkward. Put Velociraptor beside other Raptors when Deinonychus is active. In combat, declare a surprise Prowler before blockers, then use Hold the Line, Lost Trail, or Crushing Weight after blocks if the cost is still available. Shatter Armor and Smilodon help against DEF-heavy creatures; Territorial Dispute is useful when a favorable same-biome exchange is available.

This list is best against ground-focused creature decks that commit to attacking and against single-target removal or Adaptations that open a response window. It is less comfortable against Aquatic attackers established in Wetlands, wide Flying pressure beyond four Archaeopteryx, and opponents who avoid giving profitable windows. Large Apex bodies can demand Catastrophic Impact or a carefully set-up combat, and that removal may accelerate the opponent. Resource-hungry hands with several 3- and 4-cost Prowlers may have to compost a spell or a duplicate body; low-cost spells are only useful when enough row cards remain untapped to pay for them.

---

## Nesting Tokens

[Deck: nesting-tokens.json](./nesting-tokens.json)

### Plan and payoff

Build a durable Herbivore board, keep Nesting parents alive through successive Upkeeps, and convert their Hatchlings into blockers and attackers. The decisive payoff is **3 Woolly Mammoth**: each other Herbivore or Endotherm you control gives it +1 ATK, including Herbivore Hatchlings from Chungkingosaurus, Maiasaura, and Saltasaurus, regardless of biome. **4 Aquilops** get +1 ATK while attacking beside another Herbivore, including a Hatchling. **2 Herd Charge** give an attached Herbivore Stampede when it attacks with another Herbivore from the same biome; a surviving Hatchling can be that partner. The Hatchlings themselves are 1/1/0 Size 1 tokens, so treat their combat presence as expendable, not as a self-sustaining army.

### Exact packages (60 cards)

| Package | Cards | Count |
| --- | --- | ---: |
| Nesting parents | 4 Chungkingosaurus, 4 Maiasaura, 2 Saltasaurus | 10 |
| Token and combat payoffs | 4 Aquilops, 3 Woolly Mammoth, 2 Herd Charge | 9 |
| Early Herbivore board | 4 Simosuchus, 3 Hypsilophodon, 3 Protoceratops | 10 |
| Midgame bodies, reach, and Biomass | 3 Plateosaurus, 3 Sinoceratops, 4 Gallimimus, 3 Nodosaurus | 13 |
| Death trigger and protection | 2 Archimylacris, 2 Rapid Cell Division, 2 Osteoderm Armor, 2 Hold the Line, 2 Herding Call | 10 |
| Acceleration and removal | 2 Primal Instinct, 2 Overgrowth, 2 Emergency Composting, 2 Catastrophic Impact | 8 |

This is **40 dinosaurs and 20 other cards**. Each dinosaur is at three or four copies where it is central, except two Saltasaurus at the expensive end. Every non-dinosaur is at the two-copy limit. The curve by printed Biomass cost is **15 at 1, 19 at 2, 12 at 3, 5 at 4, 4 at 5, 2 at 6, and 3 at 7**. The dinosaur-only curve is 11/7/10/3/4/2/3 for costs 1 through 7. The cheap bodies make normal per-turn composting less painful; the seven-cost Mammoth is a finisher rather than an opening keep.

### Biomass and opening turns

Compost once per Main Phase as needed: one row card can pay for Aquilops or Simosuchus on turn one; two can pay for Chungkingosaurus on turn two; three reach Gallimimus, Plateosaurus, or Sinoceratops on turn three. A turn-two Chungkingosaurus produces its first Hatchling at the beginning of turn three Upkeep, before the draw and Main Phase. That new token has summoning sickness that turn, but it can block. It must survive until a later turn to attack alongside a Herd Charge bearer.

Gallimimus and Nodosaurus have Feeder; if they are untapped at the beginning of Main Phase, each supplies 1 Biomass for that turn. Primal Instinct can add a card to the Biomass Row while replacing itself with a card in hand, provided a dinosaur is already in play. Overgrowth can increase one Biomass tap per turn while you control a dinosaur in Jungle/Plains. These are the main routes to Maiasaura at five and then Saltasaurus or Woolly Mammoth at six or seven. Emergency Composting is a one-turn bridge at the cost of exiling a hand or Tarpits card. Do not assume that Biomass gained after combat carries into the next turn: unspent Biomass expires at the end of the current turn.

### Biomes, combat, and token deaths

Start a Chungkingosaurus nest in Jungle/Plains when practical, where a parent also enables Overgrowth. Put Aquilops, Herd Charge's bearer, and at least one Nesting parent together for the same-biome attack requirements. A different nest in Wetlands or an adjacent lane spreads blocks; Woolly Mammoth still counts Herbivores across all biomes. Plateosaurus supplies Reach against Flying attackers in its own biome. Chungkingosaurus's Spiked punishes a ground attacker it blocks, while Saltasaurus's Thick Hide makes the later nest harder to remove through combat. Maiasaura can, on your Main Phase after summoning sickness ends, tap to grant other Herbivores in its biome and adjacent biomes +1 DEF until the start of your next turn; that includes Herbivore Hatchlings. Keep a Feeder untapped when its next Main Phase Biomass matters more than attacking or blocking with it.

Attach **Archimylacris** to a durable parent in the nest you expect to defend. When *another dinosaur in that biome dies*, it grants 1 Biomass. A Hatchling whose destination would be the Tarpits counts as dying, so its combat death or sacrifice can trigger Archimylacris even though the token ceases to exist. It **does not enter the Tarpits**: effects requiring Tarpits entry, a dinosaur card there, or a card to exile get nothing from that token. Archimylacris also triggers from other qualifying dinosaur deaths in the biome, including enemy deaths. The Biomass is most useful during a response window for an Instant such as Hold the Line or Catastrophic Impact; a death after Main Phase does not fund a later dinosaur play. If the attached parent dies, Archimylacris has its separate option to return to its owner's hand.

### Limits and matchups

The deck is slower than direct rush: it needs a parent to survive until Upkeep, and its new Hatchling cannot attack immediately. Area damage or maximum-HP reduction can clear 1-HP Hatchlings, and removal of a parent stops future production. Flying pressure is awkward outside Plateosaurus's biome; distribute the parent bodies and use Hold the Line where a legal block is available. Against fast ground attackers, the low-cost Herbivores, Spiked Chungkingosaurus, and disposable Hatchling blocks buy time. Against slower large-dinosaur decks, repeated tokens grow Woolly Mammoth's ATK, while Herd Charge helps convert a two-Herbivore attack into damage through a blocker. Catastrophic Impact answers a large target but may give its controller two face-down Biomass cards, so reserve it for a threat worth accelerating the opponent to remove.

**Plague of Gigatitan is excluded.** It costs five, occupies the single Phenomenon slot, and summons Gigatitan tokens into all four biomes, but its text gives no Herbivore identity to those tokens. They therefore are not a documented source of Woolly Mammoth or Herd Charge's Herbivore payoff. Its temporary enemy ATK reduction does not justify replacing a Nesting parent or other support slot here. In contrast, Archimylacris has a rules-backed token-death trigger, with the timing and Tarpits limits above.

---

## Adaptation Threat

Deck: [adaptation-threat.json](./adaptation-threat.json)

### Plan

Commit one durable attacker to a contested biome, then invest in attachments that let it survive repeated combats and keep pressure on the opponent. Carbonemys is the primary carrier: at 5 Biomass it has 6 HP, 3 DEF, Thick Hide, Amphibious, and immunity to Grappler. Triceratops is the second carrier: 6 HP, 4 DEF, Size 7, and Puncture make its attacks dangerous through opposing DEF. The deck does not need every Adaptation on one dinosaur. Spread attachments when targeted removal or Shedding is likely.

### Exact packages (60 cards)

- Early blockers, 16: 4 Simosuchus, 4 Chungkingosaurus, 4 Pachycephalosaurus, 4 Gigantspinosaurus. Simosuchus has 2 DEF outside Wetlands and takes no combat damage from Flying dinosaurs there. Chungkingosaurus and Gigantspinosaurus have Spiked; Pachycephalosaurus has 2 DEF. These are real turn-one to turn-three plays rather than attachments with no host.
- Midgame bridge, 10: 3 Nigersaurus, 3 Chasmosaurus, 4 Styracosaurus. Nigersaurus provides Feeder Biomass while untapped. Chasmosaurus can block Fearsome alone and stop Stampede damage while blocking. Styracosaurus supplies a Size 6, 5 HP, 2 DEF Spiked body that can carry attachments if a main threat is delayed.
- Primary threats, 8: 4 Carbonemys and 4 Triceratops. Eight five-cost hosts make it plausible to find one without filling the entire deck with expensive dinosaurs.
- Adaptations, 16: 2 Alpha, 2 Gigantism, 2 Osteoderm Armor, 2 Rapid Cell Division, 2 Second Wind, 2 Shed Skin, 2 Tail Autotomy, 2 Upward Strike. Alpha gives +2 ATK and Apex; Gigantism gives +2 Size and +2 HP. Osteoderm Armor gives +3 DEF and Thick Hide, best on Triceratops or a bridge body because Carbonemys already has Thick Hide. Rapid Cell Division heals 2 HP each Upkeep. Second Wind untaps an attached dinosaur at the end of a turn in which it attacked, allowing it to block on the opponent's turn; it does not grant an extra attack. Shed Skin gives +1 HP and returns to hand at end of turn if it reached the Tarpits because its host died and remains there. Tail Autotomy can sacrifice itself to leave its host at 1 HP against lethal combat damage. Upward Strike grants Reach to answer Flying attackers in the carrier's biome.
- Instants, 10: 2 Bojophlebia prokopi, 2 Emergency Composting, 2 Evasive Maneuver, 2 Hold the Line, 2 Marrow Extraction. The heal cards offset persistent HP damage; Marrow Extraction needs a card in the Tarpits to exile. Hold the Line protects a blocker during combat. Evasive Maneuver can move a targeted host to an adjacent legal biome and return a single-target Instant or Adaptation to its owner's hand. Emergency Composting exiles a card from hand or Tarpits for a temporary two-Biomass boost, useful when the fifth Biomass is one turn away.

### Curve and Biomass

Printed Biomass curve: cost 1 = 14 cards, cost 2 = 16, cost 3 = 12, cost 4 = 10, cost 5 = 8. The deck has 34 dinosaurs, 16 Adaptations, and 10 Instants. Compost a redundant attachment or a late extra host each turn as needed. Fourteen one-cost cards and sixteen two-cost cards keep early deployment possible. Nigersaurus's Feeder yields 1 Biomass at the beginning of your Main Phase while it is untapped, so it can help play a five-cost carrier earlier if it survives. Emergency Composting produces two temporary Biomass after its one-Biomass cost, but it spends another card; use it to accelerate a carrier or protect one, not as a lasting Biomass-row increase. Do not rush attachments into an empty board.

### Opening turns and biome combat

Turn one: compost and deploy Simosuchus on land when possible. It is especially useful in Jungle/Plains or Scorched Earth against Flying combat damage. Turn two: add Chungkingosaurus or another blocker, preferably where the opponent is committing attackers. Turn three: Pachycephalosaurus or Gigantspinosaurus blocks with meaningful DEF or a Spiked trigger. Turns four and five: play a bridge body or Nigersaurus, then Carbonemys or Triceratops. Attack only when the carrier is favored in combat; attach Rapid Cell Division for sustained trading, Alpha for pressure, or Second Wind if the same body needs to defend next turn. Once established, use Gigantism and Alpha to raise Size and make Apex blocking harder; Triceratops's Puncture ignores opposing DEF in dinosaur combat.

Carbonemys has Amphibious, so it can contest Wetlands Aquatic attackers as well as land lanes. Other non-Aquatic bodies cannot ordinarily block Aquatic attackers in Wetlands. Concentrate blockers in a lane that needs defense, and use normal migration at 1 Biomass during the Main Phase when the opponent changes lanes. Upward Strike gives Reach but does not permit cross-biome blocks; position that carrier in the Flying threat's biome. Second Wind untaps only at the end of your turn after an attack, so it protects the following defense rather than letting the dinosaur attack twice.

### Weaknesses and matchups

The deck is vulnerable to instant-speed removal or Shedding after multiple Adaptations have been invested in one host. Evasive Maneuver can answer some single-target cards if there is a legal adjacent destination, but it returns the card to hand rather than destroying it. Overpopulation removes every Adaptation on the board, and Corrosive Spit strips Adaptations when its dinosaur blocks or becomes blocked; avoid stacking into those effects. Poison, Bleeding, and direct damage can bypass the high DEF plan, so heal or move before the carrier is exhausted. Tail Autotomy only prevents lethal combat damage, not a send-to-Tarpits effect. Fast evasive decks can attack across several biomes before a five-cost carrier arrives; early blockers and the two Reach attachments are the main answer. Against slow ground decks, Carbonemys's DEF and Triceratops's Puncture create repeated favorable combats. Against Aquatic Wetlands decks, Carbonemys is the preferred carrier because Amphibious removes the Aquatic blocking mismatch; the other hosts should pressure or defend land lanes.

---

## Beached Control

Deck: [beached-control.json](./beached-control.json)

### Plan

Play a land-based midrange game with Amphibious dinosaurs holding Wetlands, mobile Flying attackers pressuring open lanes, and sturdy land creatures holding Jungle/Plains and Tundra. Bank Collapse is the reliable single-target aquatic disruption: during our Main Phase, move an Aquatic from Wetlands to Tundra or Jungle/Plains. Without Amphibious or ongoing land permission, it becomes Beached, cannot attack or migrate normally, and will lose 1 HP at the beginning of its controller's future Upkeeps if it remains Beached. This is a tempo play, not instant removal: a Beached creature can still block eligible non-Flying attackers. Choose the land destination where it cannot profitably block or where our board can beat it.

Receding Floodwaters provides a second axis against wide Aquatic boards. At each player's Upkeep, only a player with at least three Aquatic dinosaurs in Wetlands faces its choice: pay 1 Biomass or move one to Tundra or Jungle/Plains. The payment taps a Biomass card before that player's Main Phase; a dinosaur that becomes Beached during this Upkeep will not take Beached HP loss until a later Upkeep. The opponent chooses which dinosaur and destination, so this is a resource tax and board disruption rather than a guaranteed answer. Our 15 Amphibious dinosaurs and all other dinosaurs are non-Aquatic, so we never need the three-Aquatic condition to execute our own plan. Only one Phenomenon can remain in play; the second Receding Floodwaters is replacement insurance or compost material, never a second stacked trigger.

### Exact packages

- **One Biomass, 10 dinosaurs:** 4 Diplocaulus, 4 Rhamphorhynchus, 2 Simosuchus. Diplocaulus can contest Aquatics in Wetlands through Amphibious; the Flying Rhamphorhynchus attacks in the lane Aquatic bodies usually cannot block and can defend against enemy flyers; Simosuchus is a cheap ground holder, stronger outside Wetlands.
- **Two Biomass, 8 dinosaurs:** 3 Beelzubufo, 3 Smilodon, 2 Tapejara. Beelzubufo supplies another early Amphibious body; Smilodon supplies Puncture on land; Tapejara adds Haste, Flying, and Runner pressure.
- **Three Biomass, 8 dinosaurs:** 3 Castoroides, 3 Pelagornis, 2 Terror Bird. Castoroides discourages enemy migration into its biome, Pelagornis can migrate into Wetlands for 0 Biomass and attacks through the air, and Terror Bird is immediate land pressure.
- **Four Biomass, 7 dinosaurs:** 3 Concavenator, 2 Tropeognathus, 2 Kaprosuchus. Concavenator gets +1 ATK in Wetlands and Haste when played there; Tropeognathus is a durable Flying threat, while Kaprosuchus fights Aquatics directly and can Grapple smaller enemies.
- **Five and six Biomass, 6 dinosaurs:** 2 Rhamphosuchus, 2 Ichthyovenator, 2 Suchomimus. Rhamphosuchus covers Flying with Reach and hits Aquatics harder; Ichthyovenator weakens enemy ATK when it migrates into a biome; Suchomimus is the top-end Wetlands combat threat against Aquatics. All six are Amphibious.
- **Aquatic and biome control, 8 cards:** 2 Bank Collapse, 2 Receding Floodwaters, 2 Webbed Feet, 2 Flash Flood. Webbed Feet lets a chosen non-Amphibious defender block Aquatic attackers in Wetlands. Flash Flood taps grounded dinosaurs in Wetlands or an adjacent biome; aim it before combat at an opposing concentration without tapping the ground attackers we intend to use. It also works against non-Aquatic ground boards.
- **Combat and interaction, 12 cards:** 2 Bojophlebia prokopi, 2 Hold the Line, 2 Shatter Armor, 2 Territorial Dispute, 2 Tectonic Shift, 2 Tar Pit Sinkhole. Bojophlebia heals an Amphibious body and draws a card; Hold the Line makes a defensive trade safer; Shatter Armor opens protected targets; Territorial Dispute turns a favorable shared-biome stat matchup into removal; Tectonic Shift answers a hostile Phenomenon, especially one that reverses Beached pressure; Tar Pit Sinkhole removes a tapped threat in any biome.
- **Selection, 1 card:** 1 Survey the Terrain finds the relevant Instant, Adaptation, or Phenomenon for the current board.

The deck has **39 dinosaurs, 17 Instants, 2 Adaptations, and 2 Phenomena**. Dinosaur cost curve: **10 / 8 / 8 / 7 / 4 / 2** at costs 1 through 6. Full-deck printed cost curve: **14 / 12 / 14 / 12 / 6 / 2**. There are 18 dinosaurs at cost 1 or 2, so an opening hand can establish a blocker while still composting each turn. The high end stops at six to avoid relying on ramp. Normal composting gives one additional Biomass card each turn; budget for a one-cost creature on turn one, a two-cost creature or pair of ones on turn two, and a three-cost defender or Bank Collapse on turn three. At four Biomass, play Receding Floodwaters only when its trigger is likely to matter; otherwise develop a four-cost dinosaur. Keep a spare Biomass card untapped when a response Instant matters. Draw-two turns replenish compost fodder, but an opening hand with no affordable creature should use the one-time mulligan.

### Biome and combat lines

Deploy early Amphibious bodies in Wetlands when Aquatic pressure is likely. They can fight there across the Aquatic blocking divide, while Webbed Feet turns a selected non-Amphibious defender into another Wetlands blocker. Use Flying attackers in Wetlands for player damage or to challenge opposing flyers, while Smilodon, Castoroides, and Terror Bird establish land pressure. Stage Endotherms such as Smilodon, Castoroides, Pelagornis, and Terror Bird in Tundra when the cold attack restriction would stop an Ectotherm. Place Ectotherm threats in Wetlands or warmer lanes. Castoroides prevents enemy migration into its occupied biome, which helps maintain a land lane, but does not stop a dinosaur from being played there or movement granted by a separate effect.

Bank Collapse is a Main Phase play, so cast it before combat rather than counting on it as a response to an Aquatic attack. It can also move a non-Aquatic blocker out of Wetlands to open Flying or Amphibious attacks, provided the destination is legal. Territorial Dispute and Suchomimus handle Aquatics that stay in Wetlands; Shatter Armor and Tar Pit Sinkhole handle durable or tapped blockers on land. Tectonic Shift can clear an opposing Waterspout, which otherwise lets Aquatics stay on land without becoming Beached, or another hostile Phenomenon; replacing it with Receding Floodwaters is another option when available.

### Matchups and limitations

Against Aquatic swarms, make them spend Biomass on Receding Floodwaters, then isolate a key creature with Bank Collapse while Amphibious dinosaurs contest Wetlands. A sparse Aquatic board never triggers Receding Floodwaters, so lean on Bank Collapse, direct Amphibious combat, and ordinary midrange attacks. Back to the Water or Waterspout can undo Beached pressure, and the opponent chooses the Floodwaters move; do not treat the condition as a lock.

Against non-Aquatic ground decks, compost an unneeded Floodwaters or second Bank Collapse and use the broad interaction: Flash Flood to open a lane, Hold the Line for combat, Shatter Armor or Territorial Dispute for favorable trades, and Tar Pit Sinkhole for tapped finishers. Against Flying pressure, Rhamphorhynchus, Tapejara, Pelagornis, Tropeognathus, and Rhamphosuchus provide Flying or Reach coverage. The deck can still lose to very fast starts before four Biomass, large Apex attackers that evade small blockers, or removal of its key Amphibious defenders. Tar Pit Sinkhole is expensive and needs a tapped target; Flash Flood taps our own grounded dinosaurs in its chosen biome too. Preserve cheap blockers and select lanes carefully rather than spending all early Biomass on disruption.
