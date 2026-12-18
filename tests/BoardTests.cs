internal static partial class SmokeTests
{
    private static void BoardSmoke()
    {
        var board = new BoardState(); var player = new PlayerState(new Deck()); var card = Instance();
        Check(board.AddCardToBoard(player, card, BiomeType.Tundra), "A dinosaur should enter a playable biome.");
        Check(board.GetController(card) == player && board.GetCardsInBiome(BiomeType.Tundra).Count == 1, "board should record controller and biome.");
        Check(!board.AddCardToBoard(player, card, BiomeType.Wetlands), "Duplicate cards should be rejected.");
        Check(board.MigrateCard(card, BiomeType.Wetlands) && !board.MigrateCard(card, BiomeType.Scorched_Earth), "board migration should enforce adjacency.");
        Check(board.RemoveCardFromBoard(card) && board.GetController(card) == null, "board removal should clear controller state.");
    }

    private static void BoardRejectionSmoke()
    {
        var board = new BoardState(); var player = new PlayerState(new Deck()); var card = Instance();
        Check(!board.AddCardToBoard(player, null!, BiomeType.Tundra), "board should reject null cards.");
        Check(!board.AddCardToBoard(player, card, BiomeType.None), "board should reject None biome.");
        Check(!board.MigrateCard(card, BiomeType.Wetlands) && !board.RemoveCardFromBoard(card), "Unregistered cards should not migrate or remove.");
        Check(board.GetController(card) == null && board.GetCardsInBiome(BiomeType.Scorched_Earth).Count == 0, "Unregistered and empty lookups should be safe.");
    }

    private static void AquaticEntryBiomeSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var aquatic = Instance(900, traits: new List<string> { Traits.Aquatic });

        Check(!board.AddCardToBoard(player, aquatic, BiomeType.Tundra),
            "Aquatic dinosaurs should not enter Tundra.");
        Check(aquatic.GetCurrentZoneName() != CardZones.InPlay,
            "A rejected Aquatic placement should not enter play.");
        Check(board.AddCardToBoard(player, aquatic, BiomeType.Wetlands),
            "Aquatic dinosaurs should enter Wetlands.");
        Check(aquatic.Migrate(BiomeType.Plains),
            "Aquatic dinosaurs should be able to migrate out of Wetlands.");
    }

    private static void BaseBiomeEnvironmentSmoke()
    {
        var board = new BoardState();
        var tundra = board.GetBiomeEnvironment(BiomeType.Tundra);
        var wetlands = board.GetBiomeEnvironment(BiomeType.Wetlands);
        var plains = board.GetBiomeEnvironment(BiomeType.Plains);
        var scorched = board.GetBiomeEnvironment(BiomeType.Scorched_Earth);

        Check(tundra.Temperature == BiomeTemperature.Cold,
            "Tundra should report Cold.");
        Check(wetlands.Temperature == BiomeTemperature.Neutral &&
            plains.Temperature == BiomeTemperature.Neutral,
            "Wetlands and Plains should report Neutral.");
        Check(scorched.Temperature == BiomeTemperature.Hot,
            "Scorched Earth should report Hot.");
        Check(!tundra.AllowsAquaticEntry && wetlands.AllowsAquaticEntry &&
            !plains.AllowsAquaticEntry && !scorched.AllowsAquaticEntry,
            "Only Wetlands should allow Aquatic entry.");
        Check(tundra.AllowsFlyingEntry && wetlands.AllowsFlyingEntry &&
            plains.AllowsFlyingEntry && scorched.AllowsFlyingEntry,
            "All current biomes should allow Flying entry.");
        Check(!tundra.AppliesAquaticCombatRestrictions &&
            wetlands.AppliesAquaticCombatRestrictions &&
            !plains.AppliesAquaticCombatRestrictions &&
            !scorched.AppliesAquaticCombatRestrictions,
            "Only Wetlands should apply Aquatic combat restrictions.");
    }

    private static void AquaticEntryMatrixSmoke()
    {
        var rejectedBiomes = new[] { BiomeType.Tundra, BiomeType.Plains, BiomeType.Scorched_Earth };
        var board = new BoardState();
        var player = new PlayerState(new Deck());

        for (var index = 0; index < rejectedBiomes.Length; index++)
        {
            var aquatic = Instance(910 + index, traits: new List<string> { Traits.Aquatic });
            Check(!board.AddCardToBoard(player, aquatic, rejectedBiomes[index]) &&
                aquatic.GetCurrentZoneName() != CardZones.InPlay &&
                !board.CardsInPlay.Contains(aquatic),
                $"Aquatic entry should be rejected cleanly in {rejectedBiomes[index]}.");
        }

        var aquaticInWetlands = Instance(914, traits: new List<string> { Traits.Aquatic });
        Check(board.AddCardToBoard(player, aquaticInWetlands, BiomeType.Wetlands),
            "Aquatic dinosaurs should enter Wetlands.");
        Check(aquaticInWetlands.GetCurrentBiome() == BiomeType.Wetlands,
            "A successful Aquatic entry should use Wetlands.");

        foreach (var Biome in rejectedBiomes.Append(BiomeType.Wetlands))
        {
            var ordinary = Instance(920 + (int)Biome);
            Check(board.AddCardToBoard(player, ordinary, Biome),
                $"A non-Aquatic dinosaur should enter {Biome}.");
        }
    }

    private static void AquaticMigrationEnvironmentSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var aquatic = Instance(930, traits: new List<string> { Traits.Aquatic });
        Check(board.AddCardToBoard(player, aquatic, BiomeType.Wetlands),
            "The Aquatic migration test card should enter Wetlands.");
        Check(aquatic.Migrate(BiomeType.Plains) &&
            aquatic.GetCurrentBiome() == BiomeType.Plains,
            "Aquatic dinosaurs should migrate from Wetlands to Plains.");
        Check(aquatic.ResetForTurn() &&
            aquatic.Migrate(BiomeType.Scorched_Earth) &&
            aquatic.GetCurrentBiome() == BiomeType.Scorched_Earth,
            "Aquatic migration should not require returning to Wetlands.");
        Check(aquatic.ResetForTurn() &&
            !aquatic.Migrate(BiomeType.Tundra) &&
            aquatic.GetCurrentBiome() == BiomeType.Scorched_Earth,
            "A failed Aquatic migration should preserve its original biome.");
    }

    private static void BoardCombatLifecycleSmoke()
    {
        var board = new BoardState(); var player = new PlayerState(new Deck()); var card = Instance(1);
        Check(board.AddCardToBoard(player, card, BiomeType.Tundra), "A card should enter for lifecycle testing.");
        Check(board.GetCardsControlledBy(player).Count == 1, "board should list controlled cards.");
        Check(card.IsTapped() && card.Migrate(BiomeType.Wetlands), "Entry tap and migration should work.");
        Check(board.ResolveUntap(player) && !card.IsTapped() && card.Migrate(BiomeType.Plains), "Untap should reset tap and migration state.");
        var bleeding = Instance(2);
        Check(board.AddCardToBoard(player, bleeding, BiomeType.Plains) && bleeding.AddCounter("bleed", 1), "A Bleeding card should enter the board.");
        Check(board.ResolveUpkeep(player) && bleeding.GetCurrentHealth() == 4, "Upkeep should resolve Bleed damage.");
        Check(board.SendCardToTarpits(bleeding) && player.Tarpits.Size() == 1 && board.GetController(bleeding) == null, "Tarpit transfer should update board and player.");
        Check(board.CollectCardsSentToTarpits(), "Tarpit collection should be idempotent after transfer.");
    }

    private static void BleedUpkeepIgnoresDefenseSmoke()
    {
        var board = new BoardState(); var player = new PlayerState(new Deck()); var bleeding = Instance(3);
        Check(board.AddCardToBoard(player, bleeding, BiomeType.Plains) && bleeding.AddCounter("bleed", 1), "A Bleeding dinosaur should enter play.");
        Check(bleeding.GetCurrentDefense() == 2 && board.ResolveUpkeep(player), "Bleed upkeep should resolve for the controller.");
        Check(bleeding.GetCurrentHealth() == 4 && bleeding.GetCurrentDefense() == 2, "Bleed should remove 1 HP without reducing DEF.");
    }

    private static void BoardRegenerationSmoke()
    {
        var noRegenerationBoard = new BoardState();
        var noRegenerationPlayer = new PlayerState(new Deck());
        var noRegeneration = Instance(20);
        Check(noRegenerationBoard.AddCardToBoard(noRegenerationPlayer, noRegeneration, BiomeType.Tundra) &&
            noRegeneration.ModifyCurrentHealthWithoutDeathResolution(-5, false),
            "A non-Regeneration dinosaur should become lethally damaged while remaining on the board.");
        Check(noRegenerationBoard.ResolveLethalCard(noRegeneration) &&
            noRegeneration.GetCurrentZoneName() == CardZones.Tarpits,
            "A lethal dinosaur without Regeneration should go to the tarpits.");

        var regenerationBoard = new BoardState();
        var regenerationPlayer = new PlayerState(new Deck());
        var regenerated = Instance(21, keywords: new List<KeywordType> { Keywords.Regeneration });
        Check(regenerationBoard.AddCardToBoard(regenerationPlayer, regenerated, BiomeType.Tundra) &&
            regenerated.UntapCard() &&
            regenerationPlayer.AddBiomass(2) &&
            regenerated.ModifyCurrentHealthWithoutDeathResolution(-5, false),
            "A Regeneration dinosaur should be prepared for lethal boardState resolution.");
        Check(regenerationBoard.ResolveLethalCard(regenerated),
            "boardState should resolve Regeneration when sufficient biomass is available.");
        Check(regenerated.GetCurrentHealth() == 5 &&
            regenerated.GetCurrentZoneName() == CardZones.InPlay &&
            regenerationBoard.CardsInPlay.Contains(regenerated) &&
            regenerated.IsTapped(),
            "Successful boardState Regeneration should restore maximum HP, stay in play, and tap the dinosaur.");
        Check(regenerationPlayer.GetCurrentBiomass() == 0,
            "Regeneration should consume exactly 2 biomass.");

        var preservedBoard = new BoardState();
        var preservedPlayer = new PlayerState(new Deck());
        var preserved = Instance(22, keywords: new List<KeywordType> { Keywords.Regeneration });
        Check(preservedBoard.AddCardToBoard(preservedPlayer, preserved, BiomeType.Tundra) &&
            preserved.UntapCard() &&
            preservedPlayer.AddBiomass(2) &&
            preserved.AddCounter(Counters.Poison.Name, 1) &&
            preserved.AddCounter(Counters.Bleed.Name, 1) &&
            preserved.ApplyArmorDamage(1) &&
            preserved.ModifyCurrentHealthWithoutDeathResolution(-5, false) &&
            preservedBoard.ResolveLethalCard(preserved),
            "boardState Regeneration should resolve a dinosaur with counters and armor damage.");
        Check(preserved.HasCounter(Counters.Poison.Name) &&
            preserved.HasCounter(Counters.Bleed.Name) &&
            preserved.GetCurrentDefense() == 1,
            "boardState Regeneration should preserve Poison, Bleed, and armor damage.");

        var insufficientBoard = new BoardState();
        var insufficientPlayer = new PlayerState(new Deck());
        var insufficient = Instance(23, keywords: new List<KeywordType> { Keywords.Regeneration });
        Check(insufficientBoard.AddCardToBoard(insufficientPlayer, insufficient, BiomeType.Tundra) &&
            insufficient.UntapCard() &&
            insufficientPlayer.AddBiomass(1) &&
            insufficient.ModifyCurrentHealthWithoutDeathResolution(-5, false),
            "The insufficient-biomass dinosaur should be prepared for lethal resolution.");
        Check(insufficientBoard.ResolveLethalCard(insufficient) &&
            insufficient.GetCurrentZoneName() == CardZones.Tarpits &&
            insufficientPlayer.GetCurrentBiomass() == 1,
            "Insufficient Biomass should send the lethal dinosaur to the tarpits without spending biomass.");

        var nonlethalBoard = new BoardState();
        var nonlethalPlayer = new PlayerState(new Deck());
        var nonlethal = Instance(24, keywords: new List<KeywordType> { Keywords.Regeneration });
        Check(nonlethalBoard.AddCardToBoard(nonlethalPlayer, nonlethal, BiomeType.Tundra) &&
            nonlethal.UntapCard() &&
            nonlethalPlayer.AddBiomass(2) &&
            nonlethal.ModifyCurrentHealthWithoutDeathResolution(-1, false) &&
            !nonlethalBoard.ResolveLethalCard(nonlethal),
            "boardState should reject regeneration resolution for a nonlethal dinosaur.");
        Check(nonlethal.GetCurrentHealth() == 4 &&
            nonlethal.GetCurrentZoneName() == CardZones.InPlay &&
            nonlethalPlayer.GetCurrentBiomass() == 2,
            "A rejected nonlethal resolution should preserve health, Zone, and biomass.");
    }

    private static void BoardRegenerationFromBleedSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var bleeding = Instance(25, keywords: new List<KeywordType> { Keywords.Regeneration });
        Check(board.AddCardToBoard(player, bleeding, BiomeType.Tundra) &&
            bleeding.UntapCard() &&
            player.AddBiomass(2) &&
            bleeding.AddCounter(Counters.Bleed.Name, 1) &&
            bleeding.ModifyCurrentHealthWithoutDeathResolution(-4, false),
            "A Regeneration dinosaur should be prepared to die from Bleed during Upkeep.");
        Check(board.ResolveUpkeep(player),
            "boardState should resolve the controller's Bleed during Upkeep.");
        Check(bleeding.GetCurrentHealth() == 5 &&
            bleeding.GetCurrentZoneName() == CardZones.InPlay &&
            board.CardsInPlay.Contains(bleeding) &&
            bleeding.IsTapped() &&
            player.GetCurrentBiomass() == 0 &&
            bleeding.HasCounter(Counters.Bleed.Name),
            "Regeneration should save a dinosaur from lethal Bleed, tap it, spend 2 biomass, and preserve Bleed.");
    }

    private static void BoardRegenerationOverkillSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var overkilled = Instance(26, keywords: new List<KeywordType> { Keywords.Regeneration });
        Check(board.AddCardToBoard(player, overkilled, BiomeType.Tundra) &&
            overkilled.UntapCard() &&
            player.AddBiomass(2) &&
            overkilled.ModifyCurrentHealthWithoutDeathResolution(-6, false),
            "A Regeneration dinosaur should be prepared with health below zero.");
        Check(board.ResolveLethalCard(overkilled) &&
            overkilled.GetCurrentHealth() == 5 &&
            overkilled.GetCurrentZoneName() == CardZones.InPlay,
            "Regeneration should also save a dinosaur whose health is below zero, not only exactly zero.");
    }

    private static void FeederBoardResolutionSmoke()
    {
        var board = new BoardState();
        var feeder = Instance(10, keywords: new List<KeywordType> { Keywords.Feeder });
        var secondFeeder = Instance(11, keywords: new List<KeywordType> { Keywords.Feeder });
        var tappedFeeder = Instance(12, keywords: new List<KeywordType> { Keywords.Feeder });
        var ordinary = Instance(13);
        var controller = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());

        Check(board.AddCardToBoard(controller, feeder, BiomeType.Tundra) &&
            board.AddCardToBoard(controller, secondFeeder, BiomeType.Tundra) &&
            board.AddCardToBoard(controller, tappedFeeder, BiomeType.Tundra) &&
            board.AddCardToBoard(controller, ordinary, BiomeType.Tundra) &&
            board.AddCardToBoard(opponent, Instance(14, keywords: new List<KeywordType> { Keywords.Feeder }), BiomeType.Tundra),
            "Feeder resolution should have a mixed controlled board.");
        Check(feeder.UntapCard() && secondFeeder.UntapCard() && ordinary.UntapCard(),
            "The eligible cards should be untapped before resolution.");

        Check(board.ResolveFeeder(controller) && controller.GetCurrentBiomass() == 2,
            "Each untapped controlled Feeder should grant exactly one biomass.");
        Check(tappedFeeder.IsTapped() && controller.GetCurrentBiomass() == 2,
            "A tapped Feeder should be skipped without being changed.");
        Check(!feeder.IsTapped() && !secondFeeder.IsTapped() && ordinary.IsTapped() == false,
            "Feeder resolution should not tap eligible Feeders or ordinary cards.");
        Check(opponent.GetCurrentBiomass() == 0,
            "An opponent's Feeder should not grant biomass to this player.");

    }
}
