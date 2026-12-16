internal static partial class SmokeTests
{
    private static void CardDataSmoke()
    {
        var dino = Dino();
        var instant = new EffectCardData("Test Instant", 2, 1, 8, CardType.Instant);
        Check(dino.cardType == CardType.Dino && dino.name == "Testosaurus", "Dino data should retain its type and name.");
        Check(dino.maxHealth == 5 && dino.traits.Count == 0 && dino.Keywords.Count == 0, "Dino data should retain its constructor values.");
        Check(instant.cardType == CardType.Instant && instant.biomassCost == 1, "Effect data should retain type and cost.");
    }

    private static void CardInstanceIDSmoke()
    {
        var generator = new CardInstanceIDGenerator();
        Check(generator.GetNextID() == 1, "ID generation should start at one.");
        Check(generator.GetNextID() == 2 && generator.GetNextID() == 3, "ID generation should increment by one.");
    }

    private static void KeywordSmoke()
    {
        Check(Keywords.isValidKeyword("PUNCTURE"), "Keyword validation should be case-insensitive.");
        Check(!Keywords.isValidKeyword("not a keyword"), "Unknown keyword should be rejected.");
        Check(new KeywordType("puncture", 1) == new KeywordType("puncture", 1), "Keyword records should compare by value.");
        var threw = false;
        try { _ = new KeywordType("bad", 0); } catch (ArgumentOutOfRangeException) { threw = true; }
        Check(threw, "Keyword levels below one should be rejected.");
    }

    private static void KeywordLevelSmoke()
    {
        var card = Instance();
        Check(card.addKeyword("crush", 2), "Crush 2 should be addable.");
        Check(card.GetKeywordLevel("crush") == 2, "Crush level should be readable.");
        Check(card.addKeyword("crush", 4), "A second Crush value should be addable.");
        Check(card.GetKeywordLevel("crush") == 4, "The highest Crush value should be used.");
        Check(!card.addKeyword("crush", 4), "An identical Crush value should not be duplicated.");
        Check(card.GetKeywordLevel("stampede") == 0, "Missing keywords should return level zero.");

        var effect = new CardInstance(new EffectCardData("Effect", 2, 1, 1, CardType.Instant), 2);
        Check(effect.GetKeywordLevel("crush") == 0, "Non-dinosaur cards should report keyword level zero.");
    }

    private static void TraitAndZoneSmoke()
    {
        Check(Traits.isValidTrait("CARNIVORE"), "Trait validation should be case-insensitive.");
        Check(!Traits.isValidTrait("flying dinosaur"), "Unknown trait should be rejected.");
        Check(CardZones.isValidZone("HAND"), "Known zones should be case-insensitive.");
        Check(!CardZones.isValidZone("discard"), "Rules use tarpits rather than a discard zone.");
        Check(new CardZoneType("hand", BiomeType.None).zone == "hand", "Card zone should retain its name.");
    }

    private static void CounterSmoke()
    {
        Check(Counters.isValidCounter(new CounterType("POISON", 1)), "Poison should be valid case-insensitively.");
        Check(Counters.isValidCounter(new CounterType("bleed", 1)), "Bleed should be valid.");
        Check(!Counters.isValidCounter(new CounterType("poison", 2)), "Unsupported counter amounts should be rejected.");
    }

    private static void BiomeSmoke()
    {
        Check(!Biome.isPlayableBiome(BiomeType.None) && Biome.isPlayableBiome(BiomeType.Tundra), "Biome playability should be defined.");
        Check(Biome.AreAdjacent(BiomeType.Tundra, BiomeType.Wetlands), "Tundra and Wetlands should be adjacent.");
        Check(Biome.AreAdjacent(BiomeType.Wetlands, BiomeType.Plains), "Wetlands and Plains should be adjacent.");
        Check(Biome.AreAdjacent(BiomeType.Plains, BiomeType.Scorched_Earth), "Plains and Scorched Earth should be adjacent.");
        Check(!Biome.AreAdjacent(BiomeType.Tundra, BiomeType.Plains), "Migration should not skip a biome.");
    }

    private static void DeckSmoke()
    {
        var first = Instance(1);
        var second = Instance(2);
        var deck = new Deck();
        Check(deck.size() == 0 && deck.push(first) && deck.push(second), "Deck should accept cards.");
        Check(!deck.push(null!), "Deck should reject null cards.");
        Check(deck.Peek() == second && deck.pop() == second, "Peek and pop should use the top card.");
        Check(deck.drawFromBottom() == first && deck.size() == 0, "Bottom draw should remove the bottom card.");
        var threw = false;
        try { deck.pop(); } catch (InvalidOperationException) { threw = true; }
        Check(threw, "Popping an empty deck should throw.");
    }

    private static void DeckUtilitySmoke()
    {
        var first = Instance(1); var second = Instance(2); var third = Instance(3); var deck = new Deck();
        deck.push(first); deck.push(second); deck.push(third);
        Check(deck.SearchCard(card => card.GetInstanceID() == 2) == second, "Search should find without removing.");
        Check(deck.SearchAndRemove(card => card.GetInstanceID() == 2) == second, "SearchAndRemove should remove a match.");
        Check(!deck.remove(second) && deck.remove(first), "Remove should distinguish present and absent cards.");
        deck.push(first); deck.FlipDeck();
        Check(deck.pop() == third, "FlipDeck should reverse top-to-bottom order.");
        Check(deck.drawFromRandom(new Random(7)) != null && deck.size() == 0, "Random draw should remove a card.");
    }

    private static void CardInstanceSmoke()
    {
        var card = Instance(10, new List<string> { Traits.Carnivore });
        Check(card.GetInstanceID() == 10 && card.GetCurrentHealth() == 5 && card.GetHealthString() == "5/5", "Dinosaur state should initialize correctly.");
        var effect = new CardInstance(new EffectCardData("Test Instant", 2, 1, 8, CardType.Instant), 11);
        Check(effect.GetHealthString() == "N/A", "Non-dinosaurs should not expose dinosaur health.");
        Check(card.ModifyCurrentHealth(-2, false) && card.GetCurrentHealth() == 3, "Health damage should reduce current health.");
        Check(card.ModifyCurrentHealth(20, false) && card.GetCurrentHealth() == 5, "Healing should be capped.");
        Check(card.ModifyCurrentAttack(-10) && card.GetCurrentAttack() == 0, "Attack should not fall below zero.");
        Check(card.ModifyCurrentDefense(-10, false) && card.GetCurrentDefense() == 0, "Defense should not fall below zero.");
        Check(card.ModifyCurrentSize(-10) && card.GetCurrentSize() == 1, "Size should not fall below one.");
        Check(card.addTrait(Traits.Herbivore) && card.removeTrait(Traits.Herbivore), "Traits should be addable and removable.");
        Check(card.addKeyword("puncture", 1) && card.hasKeyword("PUNCTURE") && !card.addKeyword("puncture", 1), "Keywords should validate and deduplicate.");
        var unearthed = Instance(12);
        Check(unearthed.incrementUnearthedCounter() && unearthed.GetCurrentBiomassCost() == 4, "Unearthed should increase cost.");
        Check(unearthed.incrementUnearthedCounter() && unearthed.GetCurrentBiomassCost() == 8, "Unearthed increases should accumulate.");
        Check(unearthed.resetUnearthedCounter() && unearthed.GetCurrentBiomassCost() == 2, "Unearthed reset should restore printed cost.");
        Check(card.SendToHand() && card.SendToBiomass() && card.GetCurrentZoneName() == "biomass", "A hand card should enter Biomass.");
        Check(card.SetFaceUp() && !card.SetFaceUp() && card.SetFaceDown() && !card.SetFaceDown(), "Face transitions should reject redundant operations.");
        var armor = Instance(13);
        Check(armor.ApplyArmorDamage(1) && armor.GetCurrentDefense() == 1, "Armor damage should reduce DEF.");
        Check(!armor.ApplyArmorDamage(-1) && armor.GetCurrentDefense() == 1, "Negative armor damage should be rejected without changing DEF.");
        Check(armor.ApplyArmorDamage(5) && armor.GetCurrentDefense() == 0, "Armor damage should not reduce DEF below zero.");
    }

    private static void FeederEligibilitySmoke()
    {
        var feeder = Instance(keywords: new List<KeywordType> { Keywords.Feeder });
        Check(feeder.CanTriggerFeeder(), "An untapped Feeder dinosaur should be eligible.");
        Check(feeder.tapCard() && !feeder.CanTriggerFeeder(), "A tapped Feeder dinosaur should not be eligible.");
        var ordinary = Instance(2);
        var effect = new CardInstance(new EffectCardData("Feeder effect", 0, 0, 1, CardType.Instant), 3);
        Check(!ordinary.CanTriggerFeeder() && !effect.CanTriggerFeeder(),
            "A dinosaur without Feeder and a non-dinosaur should not be eligible.");
    }

    private static void RunnerMigrationSmoke()
    {
        var runner = Instance(20, keywords: new List<KeywordType> { Keywords.Runner });
        var biomassOwner = new PlayerState(new Deck());
        Check(runner.DinoEnterPlay(BiomeType.Tundra) && runner.untapCard(),
            "A Runner should be in play and untapped before using its ability.");
        Check(biomassOwner.addBiomass(3) && runner.migrateWithRunner(BiomeType.Wetlands),
            "Runner should migrate to an adjacent biome without a Biomass payment.");
        Check(runner.GetCurrentBiome() == BiomeType.Wetlands && runner.IsTapped(),
            "Runner should move to Wetlands and become tapped.");
        Check(biomassOwner.GetCurrentBiomass() == 3 && runner.HasUsedRunnerThisTurn(),
            "Runner migration should not spend Biomass and should record its once-per-turn use.");

        Check(runner.untapCard() && !runner.migrateWithRunner(BiomeType.Plains),
            "Runner should not be usable twice before ResetForTurn, even after being untapped.");
        Check(runner.GetCurrentBiome() == BiomeType.Wetlands,
            "A rejected second Runner migration should not move the dinosaur.");
        Check(runner.ResetForTurn() && runner.migrateWithRunner(BiomeType.Plains),
            "ResetForTurn should make Runner available again for the next turn.");

        var distantRunner = Instance(21, keywords: new List<KeywordType> { Keywords.Runner });
        Check(distantRunner.DinoEnterPlay(BiomeType.Tundra) && distantRunner.untapCard() &&
            !distantRunner.migrateWithRunner(BiomeType.Plains),
            "Runner should reject a non-adjacent destination.");
        Check(distantRunner.GetCurrentBiome() == BiomeType.Tundra && !distantRunner.IsTapped(),
            "A rejected non-adjacent Runner migration should preserve state.");

        var ordinary = Instance(22);
        Check(ordinary.DinoEnterPlay(BiomeType.Tundra) && ordinary.untapCard() &&
            ordinary.migrate(BiomeType.Wetlands) && ordinary.GetCurrentBiome() == BiomeType.Wetlands,
            "Normal migration should continue to work independently of Runner.");
    }

    private static void CounterStateSmoke()
    {
        var card = Instance();
        Check(card.addCounter("poison", 1) && card.addCounter("poison", 1) && card.addCounter("poison", 1), "Poison should accumulate.");
        Check(card.GetCurrentZoneName() == "tarpits", "Three Poison counters should send a dinosaur to Tarpits.");
        var immune = Instance(keywords: new List<KeywordType> { Keywords.Immune });
        Check(!immune.addCounter("poison", 3), "Immune should prevent Poison.");
        var bleeding = Instance();
        Check(bleeding.addCounter("bleed", 1) && bleeding.UpkeepCounterChecks() && bleeding.GetCurrentHealth() == 4, "Bleed should damage during upkeep.");
        Check(bleeding.removeCounter("bleed", 1) && !bleeding.UpkeepCounterChecks(), "Bleed should be removable.");
    }

    private static void AttachmentAndZoneSmoke()
    {
        var host = Instance(1);
        var adaptation = new CardInstance(new EffectCardData("Adaptation", 2, 1, 4, CardType.Adaptation), 2);
        var second = new CardInstance(new EffectCardData("Second Adaptation", 3, 1, 5, CardType.Adaptation), 3);
        Check(host.AttachCard(adaptation) && host.FindAttachedCard(2) == adaptation, "Attachments should be findable.");
        Check(host.AttachCard(second) && host.DetachSpecificCard(3) == second, "Specific attachments should detach.");
        Check(host.DetachCard() && !host.DetachCard() && host.DetachAllCards(), "Attachment removal should handle empty state.");
        Check(host.SendToHand() && !host.SendToHand(), "Hand transition should reject duplicates.");
        Check(host.SendToExile() && !host.SendToExile(), "Exile transition should reject duplicates.");
        Check(host.SendToTarpits() && !host.SendToTarpits(), "Tarpit transition should reject duplicates.");
    }
}
