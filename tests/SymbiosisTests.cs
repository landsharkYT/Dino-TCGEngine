internal static partial class SmokeTests
{
    private static CardInstance SymbiosisDinosaur(long id, int size = 2)
    {
        return new CardInstance(
            new DinoCardData(
                $"Symbiosis {id}", TestCardIDs.FromInt(1), 2, 6, 3, 2, size, 7, "species-12", (int)TribeType.Tyrannosaurs,
                new List<string> { Traits.Herbivore },
                new List<KeywordType> { Keywords.Symbiosis }),
            id);
    }

    private static CardInstance SymbiosisHost(long id, int size = 3)
    {
        return new CardInstance(
            new DinoCardData(
                $"Host {id}", TestCardIDs.FromInt(1), 2, 6, 3, 2, size, 8, "species-13", (int)TribeType.Tyrannosaurs,
                new List<string> { Traits.Herbivore },
                new List<KeywordType>()),
            id);
    }

    private static void PutSymbiosisCardInHand(PlayerState player, CardInstance card)
    {
        Check(card.SendToHand() && player.Hand.Push(card),
            "The Symbiosis card should be prepared in its owner's hand.");
    }

    private static void SymbiosisEntrySelectionSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var symbiote = SymbiosisDinosaur(52000);
        var validHost = SymbiosisHost(52001);
        var smallHost = SymbiosisHost(52002, 2);
        var otherBiomeHost = SymbiosisHost(52003);
        var opposingHost = SymbiosisHost(52004);
        var offBoardHost = SymbiosisHost(52005);
        var normalDinosaur = Instance(52006);
        var phenomenon = new CardInstance(
            new EffectCardData("Symbiosis Phenomenon", TestCardIDs.FromInt(52007), 0, 1, CardType.Phenomenon),
            52007);
        var nonSymbiote = Instance(52008);

        Check(board.AddCardToBoard(owner, symbiote, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, validHost, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, smallHost, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, otherBiomeHost, BiomeType.Wetlands) &&
            board.AddCardToBoard(opponent, opposingHost, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, normalDinosaur, BiomeType.Tundra),
            "Symbiosis entry fixtures should enter play under their intended controllers and biomes.");

        Check(board.CanChooseSymbiosisHost(owner, symbiote, validHost, BiomeType.Tundra) &&
            board.ResolveSymbiosisEntry(owner, symbiote, validHost) &&
            board.GetSymbiosisHost(symbiote) == validHost,
            "A Symbiosis dinosaur should accept one same-controller, same-biome Size 3 host.");

        Check(!board.CanChooseSymbiosisHost(owner, symbiote, smallHost, BiomeType.Tundra) &&
            !board.CanChooseSymbiosisHost(owner, symbiote, otherBiomeHost, BiomeType.Tundra) &&
            !board.CanChooseSymbiosisHost(owner, symbiote, opposingHost, BiomeType.Tundra) &&
            !board.CanChooseSymbiosisHost(owner, symbiote, symbiote, BiomeType.Tundra) &&
            !board.CanChooseSymbiosisHost(owner, symbiote, offBoardHost, BiomeType.Tundra) &&
            !board.CanChooseSymbiosisHost(owner, symbiote, phenomenon, BiomeType.Tundra) &&
            !board.CanChooseSymbiosisHost(owner, null!, validHost, BiomeType.Tundra) &&
            !board.CanChooseSymbiosisHost(owner, symbiote, null!, BiomeType.Tundra) &&
            !board.CanChooseSymbiosisHost(owner, nonSymbiote, validHost, BiomeType.Tundra),
            "Symbiosis should reject small, distant, opposing, self, off-board, non-Dinosaur, null, and non-Symbiosis selections.");

        Check(!board.ResolveSymbiosisEntry(owner, symbiote, validHost) &&
            board.GetSymbiosisHost(symbiote) == validHost,
            "An already-assigned Symbiosis dinosaur should not receive a second host.");
    }

    private static void SymbiosisEntryHealingSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var symbiote = SymbiosisDinosaur(52010);
        var host = SymbiosisHost(52011);
        Check(board.AddCardToBoard(owner, symbiote, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            host.UntapCard() &&
            host.ModifyCurrentHealthWithoutDeathResolution(-4, false) &&
            host.ApplyArmorDamage(1) &&
            host.AddCounter("Poison", 1) &&
            board.ResolveSymbiosisEntry(owner, symbiote, host),
            "Selecting a valid host should resolve Symbiosis entry healing.");
        Check(host.GetCurrentHealth() == 5 &&
            symbiote.GetCurrentHealth() == 6 &&
            host.GetCurrentDefense() == 1 &&
            host.HasCounter("Poison") &&
            !host.IsTapped(),
            "Initial Symbiosis healing should heal only the host, cap at maximum, and preserve armor, counters, and tap state.");
    }

    private static void SymbiosisGamePlaySmoke()
    {
        var game = NewStartedGame(out var player, out var opponent);
        AdvanceToMain(game);
        var board = GameBoard(game);
        var host = SymbiosisHost(52020);
        var symbiote = SymbiosisDinosaur(52021);
        var invalid = SymbiosisHost(52022, 2);
        Check(board.AddCardToBoard(player, host, BiomeType.Tundra),
            "The hand-play Symbiosis host should enter play first.");
        PutSymbiosisCardInHand(player, symbiote);
        Check(player.AddBiomass(2), "The hand-play Symbiosis fixture should receive payment Biomass.");
        Check(player.Hand.Contains(symbiote), "The hand-play Symbiosis card should be in its owner's hand.");
        Check(board.CanChooseSymbiosisHost(player, symbiote, host, BiomeType.Tundra),
            "The hand-play Symbiosis fixture should pass host validation before play.");
        Check(game.PlayCard(player, symbiote, BiomeType.Tundra, host),
            $"A Symbiosis dinosaur should play from hand with a valid host (phase {game.GetCurrentPhase}, biomass {player.GetCurrentBiomass()}, hand {player.Hand.Contains(symbiote)}, zone {symbiote.GetCurrentZoneName()}, board {board.GetCardsInPlay().Contains(symbiote)}, controller {board.GetController(symbiote) == player}).");
        Check(board.GetSymbiosisHost(symbiote) == host && board.GetCardsInPlay().Contains(symbiote),
            "A hand-played Symbiosis dinosaur should retain its host relationship on the board.");

        var hostless = SymbiosisDinosaur(52023);
        PutSymbiosisCardInHand(player, hostless);
        Check(player.AddBiomass(2) && game.PlayCard(player, hostless, BiomeType.Tundra) &&
            board.GetSymbiosisHost(hostless) == null,
            "A Symbiosis dinosaur should be allowed to enter hostless when no target is supplied.");

        var rejected = SymbiosisDinosaur(52024);
        PutSymbiosisCardInHand(player, rejected);
        Check(board.AddCardToBoard(opponent, invalid, BiomeType.Tundra),
            "The invalid Symbiosis host should enter under the opposing controller.");
        Check(player.AddBiomass(1), "The invalid Symbiosis play should receive a deliberately insufficient payment pool.");
        Check(!game.PlayCard(player, rejected, BiomeType.Tundra, invalid),
            "An invalid supplied host should reject play before removing the card or Biomass.");
        Check(player.Hand.Contains(rejected) && rejected.GetCurrentZoneName() == CardZones.Hand &&
            player.GetCurrentBiomass() == 1,
            "An invalid supplied host should leave the card and Biomass unchanged.");

        var phenomenon = new CardInstance(
            new EffectCardData("Not a Dinosaur Host", TestCardIDs.FromInt(52025), 0, 1, CardType.Phenomenon),
            52025);
        Check(!game.PlayCard(player, rejected, BiomeType.Tundra, phenomenon),
            "A Phenomenon should not be accepted as a Symbiosis host.");
    }

    private static void SymbiosisBiomassReplaySmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var board = GameBoard(game);
        var host = SymbiosisHost(52030);
        var symbiote = SymbiosisDinosaur(52031);
        symbiote.AddKeyword(Keywords.DoubleBiomass.Name, 1);
        Check(board.AddCardToBoard(player, host, BiomeType.Tundra),
            "The Biomass replay host should enter play.");
        PutSymbiosisCardInHand(player, symbiote);
        Check(player.AddCardToBiomass(symbiote) && symbiote.IsFaceUp(),
            "The Symbiosis dinosaur should be placed face-up in the Biomass Row.");
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        Check(player.AddBiomass(2) &&
            game.PlayBiomassCard(player, symbiote, BiomeType.Tundra, host) &&
            board.GetSymbiosisHost(symbiote) == host &&
            !player.Biomass.Contains(symbiote),
            "A Symbiosis dinosaur should replay from the Biomass Row with a valid host.");
    }

    private static void SymbiosisUpkeepHealingSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var symbiote = SymbiosisDinosaur(52040);
        var host = SymbiosisHost(52041);
        Check(board.AddCardToBoard(owner, symbiote, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            host.ModifyCurrentHealthWithoutDeathResolution(-4, false) &&
            host.AddCounter("Bleed", 1) &&
            host.AddCounter("Poison", 1) &&
            host.ApplyArmorDamage(1) &&
            board.ResolveSymbiosisEntry(owner, symbiote, host) &&
            host.ModifyCurrentHealthWithoutDeathResolution(-2, false) &&
            board.ResolveSymbiosisUpkeep(owner),
            "A valid same-biome relationship should heal during its controller's Upkeep.");
        Check(host.GetCurrentHealth() == 6 &&
            host.HasCounter("Bleed") && host.HasCounter("Poison") &&
            host.GetCurrentDefense() == 1,
            "Upkeep Symbiosis healing should affect only host HP and preserve counters and armor damage.");
        Check(!board.ResolveSymbiosisUpkeep(opponent),
            "The opposing player's Upkeep should not heal another player's Symbiosis relationship.");
        Check(host.ModifyCurrentHealthWithoutDeathResolution(-2, false) &&
            symbiote.Migrate(BiomeType.Wetlands) &&
            !board.ResolveSymbiosisUpkeep(owner) &&
            symbiote.ResetForTurn() &&
            symbiote.Migrate(BiomeType.Tundra) &&
            board.ResolveSymbiosisUpkeep(owner),
            "Healing should pause across biomes and resume when both cards return to the same biome.");
    }

    private static void SymbiosisHostReplacementSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var symbiote = SymbiosisDinosaur(52050);
        var host = SymbiosisHost(52051);
        var replacement = SymbiosisHost(52052);
        var wrongController = SymbiosisHost(52053);
        Check(board.AddCardToBoard(owner, symbiote, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, replacement, BiomeType.Tundra) &&
            board.AddCardToBoard(new PlayerState(new Deck()), wrongController, BiomeType.Tundra) &&
            board.ResolveSymbiosisEntry(owner, symbiote, host) &&
            board.SendCardToTarpits(host),
            "The original Symbiosis host should be removable from play.");
        Check(board.GetSymbiosisHost(symbiote) == replacement &&
            host.IsInTarpits() &&
            replacement.GetCurrentHealth() == 6,
            "A departing host should immediately select an eligible same-controller replacement without healing it.");
        Check(!board.ResolveSymbiosisUpkeep(owner) || replacement.GetCurrentHealth() == 6,
            "A replacement should not be healed by the reassignment itself.");
    }

    private static void SymbiosisMovementAndSeparationSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var symbiote = SymbiosisDinosaur(52060);
        var host = SymbiosisHost(52061);
        Check(board.AddCardToBoard(owner, symbiote, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.ResolveSymbiosisEntry(owner, symbiote, host) &&
            host.Migrate(BiomeType.Wetlands) &&
            board.GetSymbiosisHost(symbiote) == host &&
            !board.ResolveSymbiosisUpkeep(owner) &&
            symbiote.Migrate(BiomeType.Wetlands) &&
            board.ResolveSymbiosisUpkeep(owner),
            "Moving either member should pause healing without removing the relationship, and healing should resume when they reunite.");
    }

    private static void SymbiosisCleanupAndMultiplicitySmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var symbiote = SymbiosisDinosaur(52070);
        var secondSymbiote = SymbiosisDinosaur(52071);
        var host = SymbiosisHost(52072);
        var replacement = SymbiosisHost(52073);
        Check(board.AddCardToBoard(owner, symbiote, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, secondSymbiote, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, replacement, BiomeType.Tundra) &&
            board.ResolveSymbiosisEntry(owner, symbiote, host) &&
            board.ResolveSymbiosisEntry(owner, secondSymbiote, host) &&
            board.SendCardToTarpits(symbiote),
            "Multiple Symbiosis dinosaurs should be able to share a host and one relationship should be removable independently.");
        Check(board.GetSymbiosisHost(symbiote) == null &&
            board.GetSymbiosisHost(secondSymbiote) == host,
            "Removing one Symbiosis dinosaur should not affect an unrelated relationship using the same host.");
        Check(board.SendCardToTarpits(host) &&
            board.GetSymbiosisHost(secondSymbiote) == replacement,
            "Removing a shared host should reassign each remaining Symbiosis relationship independently.");
        Check(board.SendCardToTarpits(secondSymbiote) &&
            board.GetSymbiosisHost(secondSymbiote) == null &&
            board.SendCardToTarpits(replacement) &&
            !board.SendCardToTarpits(replacement),
            "Symbiosis cleanup should clear mappings and repeated removal should remain safe.");
    }

    private static void SymbiosisHostExileAndHandReplacementSmoke()
    {
        var exileBoard = new BoardState();
        var exileOwner = new PlayerState(new Deck());
        var exileSymbiote = SymbiosisDinosaur(52080);
        var exileHost = SymbiosisHost(52081);
        var exileReplacement = SymbiosisHost(52082);
        Check(exileBoard.AddCardToBoard(exileOwner, exileSymbiote, BiomeType.Tundra) &&
            exileBoard.AddCardToBoard(exileOwner, exileHost, BiomeType.Tundra) &&
            exileBoard.AddCardToBoard(exileOwner, exileReplacement, BiomeType.Tundra) &&
            exileBoard.ResolveSymbiosisEntry(exileOwner, exileSymbiote, exileHost) &&
            exileHost.SendToExile() &&
            exileBoard.RemoveCardFromBoard(exileHost),
            "An original Symbiosis host should be removable to Exile.");
        Check(exileBoard.GetSymbiosisHost(exileSymbiote) == exileReplacement,
            "Exiling a host should immediately select an eligible replacement.");

        var handBoard = new BoardState();
        var handOwner = new PlayerState(new Deck());
        var handSymbiote = SymbiosisDinosaur(52083);
        var handHost = SymbiosisHost(52084);
        var handReplacement = SymbiosisHost(52085);
        Check(handBoard.AddCardToBoard(handOwner, handSymbiote, BiomeType.Tundra) &&
            handBoard.AddCardToBoard(handOwner, handHost, BiomeType.Tundra) &&
            handBoard.AddCardToBoard(handOwner, handReplacement, BiomeType.Tundra) &&
            handBoard.ResolveSymbiosisEntry(handOwner, handSymbiote, handHost) &&
            handHost.SendToHand() &&
            handBoard.RemoveCardFromBoard(handHost),
            "An original Symbiosis host should be removable to Hand.");
        Check(handBoard.GetSymbiosisHost(handSymbiote) == handReplacement,
            "Returning a host to Hand should immediately select an eligible replacement.");
    }

    private static void SymbiosisHostlessAndReentrySmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var symbiote = SymbiosisDinosaur(52090);
        var host = SymbiosisHost(52091);
        Check(board.AddCardToBoard(owner, symbiote, BiomeType.Tundra) &&
            board.ResolveSymbiosisUpkeep(owner) == false &&
            board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.ResolveSymbiosisUpkeep(owner) == false,
            "A hostless Symbiosis dinosaur should not repeatedly search for a later host during Upkeep.");
        Check(board.SendCardToTarpits(symbiote) &&
            board.GetSymbiosisHost(symbiote) == null &&
            board.AddCardToBoard(owner, symbiote, BiomeType.Tundra) &&
            board.GetSymbiosisHost(symbiote) == null,
            "A Symbiosis dinosaur returning to play should not retain an old host relationship.");
    }
}
