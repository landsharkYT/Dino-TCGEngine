internal static partial class SmokeTests
{
    private static CardInstance HatchlingParent(
        long id,
        List<string>? traits = null,
        List<KeywordType>? keywords = null)
    {
        var parent = Instance(id, traits, keywords);
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        Check(board.AddCardToBoard(player, parent, BiomeType.Wetlands),
            "The Hatchling parent should enter play for the focused test.");
        return parent;
    }

    private static CardInstance CreateHatchling(CardInstance parent, long id)
    {
        return Hatchling.Create(parent, id);
    }

    private static void HatchlingFactorySmoke()
    {
        var parent = HatchlingParent(
            50000,
            new List<string> { Traits.Herbivore, Traits.Ectotherm, Traits.Aquatic },
            new List<KeywordType> { Keywords.Nesting, Keywords.PackAnimal });
        var hatchling = CreateHatchling(parent, 50001);

        Check(hatchling.IsHatchling() && hatchling.GetInstanceID() == 50001,
            "A valid parent should create a Hatchling with the supplied instance ID.");
        Check(hatchling.GetCurrentHealth() == 1 && hatchling.GetCurrentAttack() == 1 &&
            hatchling.GetCurrentDefense() == 0 && hatchling.GetCurrentSize() == 1 &&
            hatchling.GetCurrentBiomassCost() == 0,
            "A Hatchling should have 1 HP, 1 ATK, 0 DEF, Size 1, and zero Biomass cost.");
        Check(hatchling.GetCurrentKeywords().Count == 0 && hatchling.GetSpeciesKey() == null,
            "A Hatchling should have no keywords and no species.");
        Check(hatchling.HasTrait(Traits.Herbivore) &&
            !hatchling.HasTrait(Traits.Ectotherm) &&
            !hatchling.HasTrait(Traits.Aquatic) &&
            hatchling.GetCurrentTraits().Count == 1,
            "A Hatchling should inherit only its parent's diet.");
    }

    private static void HatchlingFactoryValidationSmoke()
    {
        var outsidePlay = Instance(50002, traits: new List<string> { Traits.Carnivore });
        var outsideRejected = false;
        try { _ = Hatchling.Create(outsidePlay, 50003); }
        catch (InvalidOperationException) { outsideRejected = true; }

        var effect = new CardInstance(new EffectCardData("Effect", TestCardIDs.FromInt(50004), 0, -1, CardType.Instant), 50005);
        var nonDinosaurRejected = false;
        try { _ = Hatchling.Create(effect, 50006); }
        catch (InvalidOperationException) { nonDinosaurRejected = true; }

        var noDiet = HatchlingParent(50007);
        var noDietRejected = false;
        try { _ = Hatchling.Create(noDiet, 50008); }
        catch (InvalidOperationException) { noDietRejected = true; }

        var multipleDiet = HatchlingParent(50009, new List<string> { Traits.Carnivore, Traits.Herbivore });
        var multipleDietRejected = false;
        try { _ = Hatchling.Create(multipleDiet, 50010); }
        catch (InvalidOperationException) { multipleDietRejected = true; }

        Check(outsideRejected && nonDinosaurRejected && noDietRejected && multipleDietRejected,
            "Hatchling creation should reject parents outside play, non-dinosaurs, missing diets, and multiple diets.");
    }

    private static void HatchlingZoneAndLifecycleSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var parent = Instance(50011, traits: new List<string> { Traits.Carnivore });
        Check(board.AddCardToBoard(player, parent, BiomeType.Tundra),
            "The lifecycle parent should enter play.");
        var hatchling = Hatchling.Create(parent, 50012);
        Check(board.AddCardToBoard(player, hatchling, BiomeType.Tundra) &&
            hatchling.IsTapped(),
            "A Hatchling should enter its selected biome tapped unless another rule changes that.");

        Check(!hatchling.SendToBiomass() && !hatchling.SendToExile() &&
            !hatchling.SendToHand() && !hatchling.SendToTarpits(),
            "A Hatchling should reject Biomass, Exile, Hand, and direct Tarpits transfers.");

        Check(hatchling.ModifyCurrentHealth(-1, false) && hatchling.GetCurrentHealth() == 0,
            "The Hatchling should be prepared in a lethal state without leaving play prematurely.");
        Check(board.ResolveLethalCard(hatchling) &&
            hatchling.GetCurrentZoneName() == CardZones.Void &&
            !board.CardsInPlay.Contains(hatchling) &&
            board.GetController(hatchling) == null,
            "A lethal Hatchling should cease to exist in Void and leave board control state.");
        Check(!board.AddCardToBoard(player, hatchling, BiomeType.Tundra),
            "A Hatchling in Void should not be playable again or resurrectable.");

        var normal = Instance(50013);
        Check(board.AddCardToBoard(player, normal, BiomeType.Tundra) &&
            board.SendCardToTarpits(normal) && normal.IsInTarpits() &&
            player.Tarpits.Size() == 1,
            "A normal dinosaur should retain ordinary Tarpits behavior.");
    }

    private static void HatchlingCountingSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var parent = HatchlingParent(50014, new List<string> { Traits.Carnivore },
            new List<KeywordType> { Keywords.PackAnimal, Keywords.Herd, Keywords.BoneCollector });
        var hatchling = Hatchling.Create(parent, 50015);
        Check(board.AddCardToBoard(player, hatchling, BiomeType.Wetlands),
            "The counting Hatchling should enter play.");
        Check(board.GetPackAnimalBonus(parent) == 0 && board.GetPackAnimalBonus(hatchling) == 0 &&
            board.GetBoneCollectorBonus(parent) == 0,
            "A Hatchling should neither provide nor receive Pack Animal bonuses or count for Bone Collector.");
        Check(board.GetHerdBonus(parent) == 0,
            "A Hatchling without Herd should not change Herd counting.");
    }

    private static void HatchlingNestingSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var parent = Instance(50016, traits: new List<string> { Traits.Omnivore },
            keywords: new List<KeywordType> { Keywords.Nesting });
        var opponentParent = Instance(50017, traits: new List<string> { Traits.Carnivore },
            keywords: new List<KeywordType> { Keywords.Nesting });
        Check(board.AddCardToBoard(player, parent, BiomeType.Plains) &&
            board.AddCardToBoard(opponent, opponentParent, BiomeType.Tundra),
            "Both Nesting parents should enter play.");

        var ids = new CardInstanceIDGenerator();
        Check(board.ResolveNesting(player, ids),
            "The active controller's Nesting dinosaur should create one Hatchling.");
        var playerHatchlings = board.GetCardsControlledBy(player).Where(card => card.IsHatchling()).ToList();
        Check(playerHatchlings.Count == 1 && playerHatchlings[0].GetCurrentBiome() == BiomeType.Plains &&
            playerHatchlings[0].HasTrait(Traits.Omnivore) && playerHatchlings[0].IsTapped(),
            "The created Hatchling should use the parent's biome, diet, and normal tapped entry state.");
        Check(board.GetCardsControlledBy(opponent).All(card => !card.IsHatchling()),
            "The opponent should not receive a Hatchling from the active player's Upkeep.");

        var secondParent = Instance(50018, traits: new List<string> { Traits.Omnivore },
            keywords: new List<KeywordType> { Keywords.Nesting });
        Check(board.AddCardToBoard(player, secondParent, BiomeType.Plains) &&
            board.ResolveNesting(player, ids),
            "Each additional Nesting dinosaur should create its own Hatchling.");
        var allPlayerHatchlings = board.GetCardsControlledBy(player).Where(card => card.IsHatchling()).ToList();
        Check(allPlayerHatchlings.Count == 2 &&
            allPlayerHatchlings.Select(card => card.GetInstanceID()).Distinct().Count() == 2,
            "Multiple Nesting parents should create unique Hatchlings.");

        var parentCountBeforeRepeat = allPlayerHatchlings.Count;
        Check(!board.ResolveNesting(player, ids) &&
            board.GetCardsControlledBy(player).Count(card => card.IsHatchling()) == parentCountBeforeRepeat,
            "Repeating the same Upkeep resolution should not create duplicate Hatchlings.");

        Check(board.SendCardToTarpits(parent),
            "The Nesting parent should be removable before a later resolution.");
        var countBeforeRemovedParentResolution = board.GetCardsControlledBy(player).Count(card => card.IsHatchling());
        Check(!board.ResolveNesting(player, ids) &&
            board.GetCardsControlledBy(player).Count(card => card.IsHatchling()) == countBeforeRemovedParentResolution,
            "A parent that left play should not create a Hatchling.");
    }
}
