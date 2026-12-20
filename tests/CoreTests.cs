internal static partial class SmokeTests
{
    private static void CardDataSmoke()
    {
        var dino = Dino();
        var instant = new EffectCardData("Test Instant", TestCardIDs.FromInt(2), 1, 8, CardType.Instant);
        Check(dino.CardType == CardType.Dino && dino.Name == "Testosaurus", "Dino data should retain its type and Name.");
        Check(dino.MaxHealth == 5 && dino.Traits.Count == 0 && dino.Keywords.Count == 0, "Dino data should retain its constructor values.");
        Check(instant.CardType == CardType.Instant && instant.BiomassCost == 1, "Effect data should retain type and cost.");
    }

    private static void CardInstanceIDSmoke()
    {
        var generator = new CardInstanceIDGenerator();
        Check(generator.GetNextID() == 1, "ID generation should start at one.");
        Check(generator.GetNextID() == 2 && generator.GetNextID() == 3, "ID generation should increment by one.");
    }

    private static void KeywordSmoke()
    {
        Check(Keywords.IsValidKeyword("PUNCTURE"), "Keyword validation should be case-insensitive.");
        Check(!Keywords.IsValidKeyword("not a keyword"), "Unknown keyword should be rejected.");
        Check(new KeywordType("puncture", 1) == new KeywordType("puncture", 1), "Keyword records should compare by value.");
        var threw = false;
        try { _ = new KeywordType("bad", 0); } catch (ArgumentOutOfRangeException) { threw = true; }
        Check(threw, "Keyword levels below one should be rejected.");
    }

    private static void KeywordLevelSmoke()
    {
        var card = Instance();
        Check(card.AddKeyword("crush", 2), "Crush 2 should be addable.");
        Check(card.GetKeywordLevel("crush") == 2, "Crush level should be readable.");
        Check(card.AddKeyword("crush", 4), "A second Crush value should be addable.");
        Check(card.GetKeywordLevel("crush") == 4, "The highest Crush value should be used.");
        Check(!card.AddKeyword("crush", 4), "An identical Crush value should not be duplicated.");
        Check(card.GetKeywordLevel("stampede") == 0, "Missing keywords should return level zero.");

        var effect = new CardInstance(new EffectCardData("Effect", TestCardIDs.FromInt(2), 1, 1, CardType.Instant), 2);
        Check(effect.GetKeywordLevel("crush") == 0, "Non-dinosaur cards should report keyword level zero.");
    }

    private static void TraitAndZoneSmoke()
    {
        Check(Traits.IsValidTrait("CARNIVORE"), "Trait validation should be case-insensitive.");
        Check(!Traits.IsValidTrait("flying dinosaur"), "Unknown trait should be rejected.");
        Check(CardZones.IsValidZone("HAND"), "Known zones should be case-insensitive.");
        Check(!CardZones.IsValidZone("discard"), "Rules use tarpits rather than a discard Zone.");
        Check(new CardZoneType("hand", BiomeType.None).Zone == "hand", "Card Zone should retain its Name.");
    }

    private static void CounterSmoke()
    {
        Check(Counters.IsValidCounter(new CounterType("POISON", 1)), "Poison should be valid case-insensitively.");
        Check(Counters.IsValidCounter(new CounterType("bleed", 1)), "Bleed should be valid.");
        Check(!Counters.IsValidCounter(new CounterType("poison", 2)), "Unsupported counter amounts should be rejected.");
    }

    private static void BiomeSmoke()
    {
        Check(!global::Biome.IsPlayableBiome(BiomeType.None) && global::Biome.IsPlayableBiome(BiomeType.Tundra), "biome playability should be defined.");
        Check(Biome.AreAdjacent(BiomeType.Tundra, BiomeType.Wetlands), "Tundra and Wetlands should be adjacent.");
        Check(Biome.AreAdjacent(BiomeType.Wetlands, BiomeType.Plains), "Wetlands and Plains should be adjacent.");
        Check(Biome.AreAdjacent(BiomeType.Plains, BiomeType.Scorched_Earth), "Plains and Scorched Earth should be adjacent.");
        Check(!Biome.AreAdjacent(BiomeType.Tundra, BiomeType.Plains), "Migration should not skip a biome.");
    }

    private static void DeckSmoke()
    {
        var first = Instance(1);
        var second = Instance(2);
        var Deck = new Deck();
        Check(Deck.Size() == 0 && Deck.Push(first) && Deck.Push(second), "deck should accept cards.");
        Check(!Deck.Push(null!), "deck should reject null cards.");
        Check(Deck.Peek() == second && Deck.Pop() == second, "Peek and Pop should use the top card.");
        Check(Deck.DrawFromBottom() == first && Deck.Size() == 0, "Bottom draw should remove the bottom card.");
        var threw = false;
        try { Deck.Pop(); } catch (InvalidOperationException) { threw = true; }
        Check(threw, "Popping an empty deck should throw.");
    }

    private static void DeckUtilitySmoke()
    {
        var first = Instance(1); var second = Instance(2); var third = Instance(3); var Deck = new Deck();
        Deck.Push(first); Deck.Push(second); Deck.Push(third);
        Check(Deck.SearchCard(card => card.GetInstanceID() == 2) == second, "Search should find without removing.");
        Check(Deck.SearchAndRemove(card => card.GetInstanceID() == 2) == second, "SearchAndRemove should remove a match.");
        Check(!Deck.Remove(second) && Deck.Remove(first), "remove should distinguish present and absent cards.");
        Deck.Push(first); Deck.FlipDeck();
        Check(Deck.Pop() == third, "Flipdeck should reverse top-to-bottom order.");
        Check(Deck.DrawFromRandom(new Random(7)) != null && Deck.Size() == 0, "Random draw should remove a card.");
    }

    private static void CardInstanceSmoke()
    {
        var card = Instance(10, new List<string> { Traits.Carnivore });
        Check(card.GetInstanceID() == 10 && card.GetCurrentHealth() == 5 && card.GetHealthString() == "5/5", "Dinosaur state should initialize correctly.");
        var effect = new CardInstance(new EffectCardData("Test Instant", TestCardIDs.FromInt(2), 1, 8, CardType.Instant), 11);
        Check(effect.GetHealthString() == "N/A", "Non-dinosaurs should not expose dinosaur health.");
        Check(card.ModifyCurrentHealth(-2, false) && card.GetCurrentHealth() == 3, "Health damage should reduce current health.");
        Check(card.ModifyCurrentHealth(20, false) && card.GetCurrentHealth() == 5, "Healing should be capped.");
        Check(card.ModifyCurrentAttack(-10) && card.GetCurrentAttack() == 0, "attack should not fall below zero.");
        Check(card.ModifyCurrentDefense(-10, false) && card.GetCurrentDefense() == 0, "Defense should not fall below zero.");
        Check(card.ModifyCurrentSize(-10) && card.GetCurrentSize() == 1, "Size should not fall below one.");
        Check(card.AddTrait(Traits.Herbivore) && card.RemoveTrait(Traits.Herbivore), "Traits should be addable and removable.");
        Check(card.AddKeyword("puncture", 1) && card.HasKeyword("PUNCTURE") && !card.AddKeyword("puncture", 1), "Keywords should validate and deduplicate.");
        var unearthed = Instance(12);
        Check(unearthed.GetUnearthedPlayCost() == 4,
            "An unused Unearthed card should cost printed cost plus 2.");
        Check(unearthed.IncrementUnearthedCounter() &&
              unearthed.GetUnearthedCounter() == 1 &&
              unearthed.GetUnearthedPlayCost() == 6 &&
              unearthed.GetCurrentBiomassCost() == 2,
            "The first Unearthed play should track its surcharge without changing normal cost.");
        Check(unearthed.IncrementUnearthedCounter() &&
              unearthed.GetUnearthedCounter() == 2 &&
              unearthed.GetUnearthedPlayCost() == 8 &&
              unearthed.GetCurrentBiomassCost() == 2,
            "Unearthed surcharges should accumulate separately from normal cost.");
        Check(card.SendToHand() && card.SendToBiomass() && card.GetCurrentZoneName() == "biomass", "A hand card should enter biomass.");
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
        Check(feeder.TapCard() && !feeder.CanTriggerFeeder(), "A tapped Feeder dinosaur should not be eligible.");
        var ordinary = Instance(2);
        var effect = new CardInstance(new EffectCardData("Feeder effect", TestCardIDs.FromInt(0), 0, 1, CardType.Instant), 3);
        Check(!ordinary.CanTriggerFeeder() && !effect.CanTriggerFeeder(),
            "A dinosaur without Feeder and a non-dinosaur should not be eligible.");
    }

    private static void RunnerMigrationSmoke()
    {
        var runner = Instance(20, keywords: new List<KeywordType> { Keywords.Runner });
        var biomassOwner = new PlayerState(new Deck());
        Check(runner.DinoEnterPlay(BiomeType.Tundra) && runner.UntapCard(),
            "A Runner should be in play and untapped before using its ability.");
        Check(biomassOwner.AddBiomass(3) && runner.MigrateWithRunner(BiomeType.Wetlands),
            "Runner should migrate to an adjacent biome without a biomass payment.");
        Check(runner.GetCurrentBiome() == BiomeType.Wetlands && runner.IsTapped(),
            "Runner should move to Wetlands and become tapped.");
        Check(biomassOwner.GetCurrentBiomass() == 3 && runner.HasUsedRunnerThisTurn(),
            "Runner migration should not spend biomass and should record its once-per-turn use.");

        Check(runner.UntapCard() && !runner.MigrateWithRunner(BiomeType.Plains),
            "Runner should not be usable twice before ResetForTurn, even after being untapped.");
        Check(runner.GetCurrentBiome() == BiomeType.Wetlands,
            "A rejected second Runner migration should not move the dinosaur.");
        Check(runner.ResetForTurn() && runner.MigrateWithRunner(BiomeType.Plains),
            "ResetForTurn should make Runner available again for the next turn.");

        var distantRunner = Instance(21, keywords: new List<KeywordType> { Keywords.Runner });
        Check(distantRunner.DinoEnterPlay(BiomeType.Tundra) && distantRunner.UntapCard() &&
            !distantRunner.MigrateWithRunner(BiomeType.Plains),
            "Runner should reject a non-adjacent destination.");
        Check(distantRunner.GetCurrentBiome() == BiomeType.Tundra && !distantRunner.IsTapped(),
            "A rejected non-adjacent Runner migration should preserve state.");

        var ordinary = Instance(22);
        Check(ordinary.DinoEnterPlay(BiomeType.Tundra) && ordinary.UntapCard() &&
            ordinary.Migrate(BiomeType.Wetlands) && ordinary.GetCurrentBiome() == BiomeType.Wetlands,
            "Normal migration should continue to work independently of Runner.");
    }

    private static void CounterStateSmoke()
    {
        var card = Instance();
        Check(card.AddCounter("poison", 1) && card.AddCounter("poison", 1) && card.AddCounter("poison", 1), "Poison should accumulate.");
        Check(card.GetCurrentZoneName() == "tarpits", "Three Poison counters should send a dinosaur to tarpits.");
        var immune = Instance(keywords: new List<KeywordType> { Keywords.Immune });
        Check(!immune.AddCounter("poison", 3), "Immune should prevent Poison.");
        var bleeding = Instance();
        Check(bleeding.AddCounter("bleed", 1) && bleeding.UpkeepCounterChecks() && bleeding.GetCurrentHealth() == 4, "Bleed should damage during upkeep.");
        Check(bleeding.RemoveCounter("bleed", 1) && !bleeding.UpkeepCounterChecks(), "Bleed should be removable.");
    }

    private static void AttachmentAndZoneSmoke()
    {
        var host = Instance(1);
        var adaptation = new CardInstance(new EffectCardData("Adaptation", TestCardIDs.FromInt(2), 1, 4, CardType.Adaptation), 2);
        var second = new CardInstance(new EffectCardData("Second Adaptation", TestCardIDs.FromInt(3), 1, 5, CardType.Adaptation), 3);
        Check(host.AttachCard(adaptation) && host.FindAttachedCard(2) == adaptation, "Attachments should be findable.");
        Check(host.AttachCard(second) && host.DetachSpecificCard(3) == second, "Specific attachments should detach.");
        Check(host.DetachCard() && !host.DetachCard() && host.DetachAllCards(), "Attachment removal should handle empty state.");
        Check(host.SendToHand() && !host.SendToHand(), "hand transition should reject duplicates.");
        Check(host.SendToExile() && !host.SendToExile(), "exile transition should reject duplicates.");
        Check(host.SendToTarpits() && !host.SendToTarpits(), "Tarpit transition should reject duplicates.");
    }
}
