internal static partial class SmokeTests
{
    private static void HatchlingNestingTimingSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var parent = Instance(50100,
            new List<string> { Traits.Carnivore },
            new List<KeywordType> { Keywords.Nesting, Keywords.Bleed, Keywords.Regeneration });
        Check(board.AddCardToBoard(player, parent, BiomeType.Wetlands) &&
            parent.AddCounter(Counters.Bleed.Name, 1) &&
            parent.ModifyCurrentHealthWithoutDeathResolution(-4, false) &&
            player.AddBiomass(2),
            "The Nesting parent should be prepared for lethal Upkeep Bleed and Regeneration.");

        var ids = new CardInstanceIDGenerator();
        Check(board.ResolveNesting(player, ids),
            "Nesting should resolve before Upkeep damage.");
        var hatchlingsBeforeUpkeep = board.GetCardsControlledBy(player).Where(card => card.IsHatchling()).ToList();
        Check(hatchlingsBeforeUpkeep.Count == 1 &&
            board.ResolveUpkeep(player) &&
            parent.IsInPlay() && parent.GetCurrentHealth() == 5 &&
            board.GetCardsControlledBy(player).Count(card => card.IsHatchling()) == 1,
            "Regeneration should save the parent after its Hatchling is created during the same Upkeep sequence.");

        var lethalParent = Instance(50101,
            new List<string> { Traits.Herbivore },
            new List<KeywordType> { Keywords.Nesting, Keywords.Bleed });
        Check(board.AddCardToBoard(player, lethalParent, BiomeType.Wetlands) &&
            lethalParent.AddCounter(Counters.Bleed.Name, 1) &&
            lethalParent.ModifyCurrentHealthWithoutDeathResolution(-4, false) &&
            board.ResolveNesting(player, ids) &&
            board.ResolveUpkeep(player) &&
            !lethalParent.IsInPlay() &&
            board.GetCardsControlledBy(player).Count(card => card.IsHatchling()) == 2,
            "A parent dying after Nesting should leave its already-created Hatchling independent in play.");
    }

    private static void HatchlingBiomeSnapshotSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var parent = Instance(50102,
            new List<string> { Traits.Omnivore },
            new List<KeywordType> { Keywords.Nesting });
        Check(board.AddCardToBoard(player, parent, BiomeType.Plains) &&
            parent.Migrate(BiomeType.Wetlands),
            "The Nesting parent should migrate before resolution.");
        Check(board.ResolveNesting(player, new CardInstanceIDGenerator()),
            "Nesting should resolve after the parent migrates.");
        var hatchling = board.GetCardsControlledBy(player).Single(card => card.IsHatchling());
        Check(hatchling.GetCurrentBiome() == BiomeType.Wetlands,
            "A Hatchling should use the parent's current biome at creation time.");

        Check(parent.ResetForTurn() && parent.Migrate(BiomeType.Tundra) &&
            hatchling.GetCurrentBiome() == BiomeType.Wetlands,
            "A Hatchling should remain in its original biome when its parent later migrates.");
    }

    private static void HatchlingCountingBoundarySmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var territorial = Instance(50103,
            new List<string> { Traits.Carnivore },
            new List<KeywordType> { Keywords.Territorial });
        Check(board.AddCardToBoard(player, territorial, BiomeType.Tundra),
            "The Territorial parent should enter play alone.");
        var hatchling = Hatchling.Create(territorial, 50104);
        Check(board.AddCardToBoard(player, hatchling, BiomeType.Tundra) &&
            board.GetEffectiveAttack(territorial) == 3 &&
            board.GetEffectiveDefense(territorial) == 2,
            "A Hatchling should count as a dinosaur for Territorial's alone condition.");

        var herd = Instance(50105,
            new List<string> { Traits.Herbivore },
            new List<KeywordType> { Keywords.Herd });
        var pack = Instance(50106,
            new List<string> { Traits.Herbivore },
            new List<KeywordType> { Keywords.PackAnimal });
        var boneCollector = Instance(50107,
            new List<string> { Traits.Herbivore },
            new List<KeywordType> { Keywords.BoneCollector });
        Check(board.AddCardToBoard(player, herd, BiomeType.Wetlands) &&
            board.AddCardToBoard(player, pack, BiomeType.Scorched_Earth) &&
            board.AddCardToBoard(player, boneCollector, BiomeType.Plains),
            "The explicit counting keyword test cards should enter play.");
        var herdHatchling = Hatchling.Create(herd, 50108);
        var packHatchling = Hatchling.Create(pack, 50109);
        var boneHatchling = Hatchling.Create(boneCollector, 50110);
        Check(board.AddCardToBoard(player, herdHatchling, BiomeType.Wetlands) &&
            board.AddCardToBoard(player, packHatchling, BiomeType.Scorched_Earth) &&
            board.AddCardToBoard(player, boneHatchling, BiomeType.Plains),
            "The counting Hatchlings should enter their parents' biomes.");
        Check(board.GetHerdBonus(herd) == 0 && board.GetPackAnimalBonus(pack) == 0 &&
            board.GetBoneCollectorBonus(boneCollector) == 0 &&
            board.GetPackAnimalBonus(packHatchling) == 0,
            "Hatchlings should not provide or receive Herd, Pack Animal, or Bone Collector bonuses.");
    }

    private static void HatchlingCombatAndTriggerBoundarySmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var parent = Instance(50111,
            new List<string> { Traits.Carnivore },
            new List<KeywordType> { Keywords.Nesting });
        Check(board.AddCardToBoard(attackerPlayer, parent, BiomeType.Tundra),
            "The combat parent should enter play.");
        var hatchling = Hatchling.Create(parent, 50112);
        Check(board.AddCardToBoard(attackerPlayer, hatchling, BiomeType.Tundra),
            "The combat Hatchling should enter play.");

        var resolver = new CombatResolver(board);
        resolver.ResolveUnblockedAttack(defenderPlayer, hatchling);
        Check(defenderPlayer.GetHealth() == 39,
            "A Hatchling should participate in ordinary combat and deal its 1 ATK.");
        Check(hatchling.GetCurrentKeywords().Count == 0 &&
            !hatchling.HasKeyword(Keywords.Bleed.Name) &&
            !hatchling.HasKeyword(Keywords.Venomous.Name) &&
            !hatchling.HasKeyword(Keywords.Gorge.Name) &&
            !hatchling.HasKeyword(Keywords.DeathThroes.Name) &&
            !hatchling.HasKeyword(Keywords.Decompose.Name) &&
            !hatchling.HasKeyword(Keywords.Regeneration.Name),
            "A Hatchling should not act as a source for keyword-specific triggers it does not possess.");

        Check(board.SendCardToTarpits(hatchling) &&
            hatchling.GetCurrentZoneName() == CardZones.Void &&
            !board.CardsInPlay.Contains(hatchling),
            "A Hatchling removed through board resolution should cease to exist in Void.");
    }

    private static void HatchlingPartialNestingAndResetSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = Instance(50113,
            new List<string> { Traits.Carnivore },
            new List<KeywordType> { Keywords.Nesting });
        var second = Instance(50114,
            new List<string> { Traits.Herbivore },
            new List<KeywordType> { Keywords.Nesting });
        Check(board.AddCardToBoard(player, first, BiomeType.Tundra) &&
            board.AddCardToBoard(player, second, BiomeType.Wetlands) &&
            board.ResolveNesting(player, new CardInstanceIDGenerator()),
            "Multiple valid Nesting parents should resolve independently.");
        var firstBatch = board.GetCardsControlledBy(player).Where(card => card.IsHatchling()).ToList();
        Check(firstBatch.Count == 2 &&
            firstBatch.Select(card => card.GetInstanceID()).Distinct().Count() == 2,
            "Each successful Nesting parent should create one uniquely identified Hatchling.");
        Check(!board.ResolveNesting(player, new CardInstanceIDGenerator()),
            "The same Nesting parents should not resolve twice in one turn.");
        Check(board.ResolveUntap(player) && board.ResolveNesting(player, new CardInstanceIDGenerator()),
            "Resetting the turn should allow Nesting again.");
        Check(board.GetCardsControlledBy(player).Count(card => card.IsHatchling()) == 4,
            "Each Nesting parent should create one new Hatchling after the next turn reset.");
    }
}
