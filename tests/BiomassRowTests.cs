internal static partial class SmokeTests
{
    private static CardInstance BiomassDinosaur(long id, bool doubleBiomass = false, bool aquatic = false, bool haste = false)
    {
        var keywords = new List<KeywordType>();
        if (doubleBiomass)
        {
            keywords.Add(Keywords.DoubleBiomass);
        }
        if (haste)
        {
            keywords.Add(Keywords.Haste);
        }
        return Instance(
            id,
            traits: aquatic ? new List<string> { Traits.Aquatic } : new List<string>(),
            keywords: keywords);
    }

    private static bool PutInHand(PlayerState player, CardInstance card)
    {
        return card.SendToHand() && player.Hand.Push(card);
    }

    private static void BiomassPlacementSmoke()
    {
        var player = new PlayerState(new Deck());
        var doubleCard = BiomassDinosaur(32000, doubleBiomass: true);
        var normalCard = BiomassDinosaur(32001);
        Check(PutInHand(player, doubleCard) &&
            player.AddCardToBiomass(doubleCard) &&
            doubleCard.IsInBiomass() &&
            doubleCard.IsFaceUp() &&
            player.GetCurrentBiomass() == 0,
            "Double Biomass should enter the Biomass Row face-up without immediately granting Biomass.");

        var normalPlayer = new PlayerState(new Deck());
        Check(PutInHand(normalPlayer, normalCard) &&
            normalPlayer.AddCardToBiomass(normalCard) &&
            normalCard.IsInBiomass() &&
            !normalCard.IsFaceUp() &&
            normalPlayer.GetCurrentBiomass() == 0,
            "A normal card should enter the Biomass Row face-down without immediately granting Biomass.");
    }

    private static void BiomassProductionSmoke()
    {
        var doublePlayer = new PlayerState(new Deck());
        var doubleCard = BiomassDinosaur(32002, doubleBiomass: true);
        Check(PutInHand(doublePlayer, doubleCard) &&
            doublePlayer.AddCardToBiomass(doubleCard) &&
            doublePlayer.TapBiomassCard(doubleCard) &&
            doublePlayer.GetCurrentBiomass() == 2 &&
            !doublePlayer.TapBiomassCard(doubleCard) &&
            doublePlayer.GetCurrentBiomass() == 2,
            "Tapping Double Biomass should produce exactly 2 Biomass once.");

        var normalPlayer = new PlayerState(new Deck());
        var normalCard = BiomassDinosaur(32003);
        Check(PutInHand(normalPlayer, normalCard) &&
            normalPlayer.AddCardToBiomass(normalCard) &&
            normalPlayer.TapBiomassCard(normalCard) &&
            normalPlayer.GetCurrentBiomass() == 1 &&
            !normalPlayer.TapBiomassCard(normalCard),
            "Tapping a normal Biomass card should produce exactly 1 Biomass and cannot repeat while tapped.");
    }

    private static void BiomassUntapOwnershipSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        var card = BiomassDinosaur(32004, doubleBiomass: true);
        Check(PutInHand(active, card) &&
            active.AddCardToBiomass(card) &&
            active.TapBiomassCard(card) &&
            !opponent.TapBiomassCard(card) &&
            card.IsTapped() &&
            game.AdvancePhase() &&
            !card.IsTapped(),
            "Only the owner should use a Biomass card, and the owner's Untap phase should untap it.");
    }

    private static void BiomassReplayRestrictionsSmoke()
    {
        var sameTurnGame = NewStartedGame(out var sameTurnPlayer, out _);
        AdvanceToMain(sameTurnGame);
        var sameTurn = BiomassDinosaur(32005, doubleBiomass: true);
        Check(PutInHand(sameTurnPlayer, sameTurn) &&
            sameTurnPlayer.AddCardToBiomass(sameTurn) &&
            sameTurnPlayer.AddBiomass(2) &&
            !sameTurnGame.PlayBiomassCard(sameTurnPlayer, sameTurn, BiomeType.Tundra) &&
            sameTurnPlayer.Biomass.Contains(sameTurn),
            "A Double Biomass card should not be replayed during its placement turn.");

        var laterGame = NewStartedGame(out var laterPlayer, out _);
        AdvanceToMain(laterGame);
        var later = BiomassDinosaur(32006, doubleBiomass: true);
        Check(PutInHand(laterPlayer, later) && laterPlayer.AddCardToBiomass(later),
            "The later-play card should be placed into the Biomass Row.");
        laterGame.AdvancePhase();
        EndEmptyCombatTurn(laterGame);
        AdvanceToMain(laterGame);
        laterGame.AdvancePhase();
        EndEmptyCombatTurn(laterGame);
        AdvanceToMain(laterGame);
        Check(laterPlayer.AddBiomass(2) &&
            laterGame.PlayBiomassCard(laterPlayer, later, BiomeType.Tundra) &&
            later.GetCurrentZoneName() == CardZones.InPlay,
            "A Double Biomass card should be playable after its placement turn ends.");
    }

    private static void BiomassReplayStateRestrictionsSmoke()
    {
        var tappedGame = NewStartedGame(out var tappedPlayer, out _);
        AdvanceToMain(tappedGame);
        var tapped = BiomassDinosaur(32007, doubleBiomass: true);
        Check(PutInHand(tappedPlayer, tapped) &&
            tappedPlayer.AddCardToBiomass(tapped),
            "The tapped replay fixture should enter the Biomass Row.");
        tappedGame.AdvancePhase();
        EndEmptyCombatTurn(tappedGame);
        AdvanceToMain(tappedGame);
        tappedGame.AdvancePhase();
        EndEmptyCombatTurn(tappedGame);
        AdvanceToMain(tappedGame);
        Check(tappedPlayer.TapBiomassCard(tapped) &&
            !tappedGame.PlayBiomassCard(tappedPlayer, tapped, BiomeType.Tundra) &&
            tappedPlayer.Biomass.Contains(tapped),
            "A tapped Double Biomass card should not be playable from the Biomass Row.");

        var normalPlayer = new PlayerState(new Deck());
        var normal = BiomassDinosaur(32008);
        Check(PutInHand(normalPlayer, normal) &&
            normalPlayer.AddCardToBiomass(normal) &&
            !normalPlayer.CanPlayFromBiomass(normal),
            "A normal face-down Biomass card should not be playable from the Biomass Row.");
    }

    private static void BiomassReplayCostAndFailureSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var card = BiomassDinosaur(32009, doubleBiomass: true);
        Check(PutInHand(player, card) && player.AddCardToBiomass(card),
            "The replay cost fixture should enter the Biomass Row.");
        game.AdvancePhase();
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        game.AdvancePhase();
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        Check(player.AddBiomass(4) &&
            game.PlayBiomassCard(player, card, BiomeType.Tundra) &&
            player.GetCurrentBiomass() == 2 &&
            !player.Biomass.Contains(card) &&
            card.GetCurrentZoneName() == CardZones.InPlay,
            "Playing from Biomass should spend exactly the card's cost and move it onto the board.");

        var failedGame = NewStartedGame(out var failedPlayer, out _);
        AdvanceToMain(failedGame);
        var failed = BiomassDinosaur(32010, doubleBiomass: true, aquatic: true);
        Check(PutInHand(failedPlayer, failed) && failedPlayer.AddCardToBiomass(failed),
            "The failed replay fixture should enter the Biomass Row.");
        failedGame.AdvancePhase();
        EndEmptyCombatTurn(failedGame);
        AdvanceToMain(failedGame);
        failedGame.AdvancePhase();
        EndEmptyCombatTurn(failedGame);
        AdvanceToMain(failedGame);
        Check(failedPlayer.AddBiomass(3) &&
            !failedGame.PlayBiomassCard(failedPlayer, failed, BiomeType.Tundra) &&
            failedPlayer.GetCurrentBiomass() == 3 &&
            failedPlayer.Biomass.Contains(failed) &&
            failed.GetCurrentZoneName() == CardZones.Biomass,
            "A failed Biomass replay should return the card to the row and refund its spent cost.");
    }

    private static void BiomassReplayEntryRulesSmoke()
    {
        var aquaticGame = NewStartedGame(out var aquaticPlayer, out _);
        AdvanceToMain(aquaticGame);
        var aquatic = BiomassDinosaur(32011, doubleBiomass: true, aquatic: true);
        Check(PutInHand(aquaticPlayer, aquatic) &&
            aquaticPlayer.AddCardToBiomass(aquatic),
            "The Aquatic replay fixture should enter the Biomass Row.");
        aquaticGame.AdvancePhase();
        EndEmptyCombatTurn(aquaticGame);
        AdvanceToMain(aquaticGame);
        aquaticGame.AdvancePhase();
        EndEmptyCombatTurn(aquaticGame);
        AdvanceToMain(aquaticGame);
        Check(aquaticPlayer.AddBiomass(2) &&
            !aquaticGame.PlayBiomassCard(aquaticPlayer, aquatic, BiomeType.Tundra) &&
            aquaticPlayer.GetCurrentBiomass() == 2 &&
            aquaticPlayer.Biomass.Contains(aquatic),
            "Biomass replay should obey Aquatic entry restrictions and refund on rejection.");

        var tappedGame = NewStartedGame(out var tappedPlayer, out _);
        AdvanceToMain(tappedGame);
        var normal = BiomassDinosaur(32012, doubleBiomass: true);
        Check(PutInHand(tappedPlayer, normal) &&
            tappedPlayer.AddCardToBiomass(normal) &&
            normal.IsFaceUp(),
            "The normal replay fixture should enter the Biomass Row.");
        tappedGame.AdvancePhase();
        EndEmptyCombatTurn(tappedGame);
        AdvanceToMain(tappedGame);
        tappedGame.AdvancePhase();
        EndEmptyCombatTurn(tappedGame);
        AdvanceToMain(tappedGame);
        Check(tappedPlayer.AddBiomass(2) &&
            tappedGame.PlayBiomassCard(tappedPlayer, normal, BiomeType.Tundra) &&
            normal.IsTapped() &&
            normal.GetCurrentZoneName() == CardZones.InPlay,
            "A replayed card without Haste should enter tapped.");

        var hasteGame = NewStartedGame(out var hastePlayer, out _);
        AdvanceToMain(hasteGame);
        var haste = BiomassDinosaur(32013, doubleBiomass: true, haste: true);
        Check(PutInHand(hastePlayer, haste) && hastePlayer.AddCardToBiomass(haste),
            "The Haste replay fixture should enter the Biomass Row.");
        hasteGame.AdvancePhase();
        EndEmptyCombatTurn(hasteGame);
        AdvanceToMain(hasteGame);
        hasteGame.AdvancePhase();
        EndEmptyCombatTurn(hasteGame);
        AdvanceToMain(hasteGame);
        Check(hastePlayer.AddBiomass(2) &&
            hasteGame.PlayBiomassCard(hastePlayer, haste, BiomeType.Tundra) &&
            !haste.IsTapped(),
            "A replayed Haste card should enter untapped.");
    }

    private static void BiomassReplayPhaseOwnershipAndGameStateSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        AdvanceToMain(game);
        var activeCard = BiomassDinosaur(32014, doubleBiomass: true);
        var opponentCard = BiomassDinosaur(32015, doubleBiomass: true);
        Check(PutInHand(active, activeCard) &&
            active.AddCardToBiomass(activeCard) &&
            PutInHand(opponent, opponentCard) &&
            !game.BiomassCard(opponent, opponentCard),
            "The active player should place a card while the opponent cannot use the Biomass action.");
        Check(!game.PlayBiomassCard(opponent, activeCard, BiomeType.Tundra) &&
            !game.PlayBiomassCard(active, activeCard, BiomeType.Tundra),
            "A card cannot be replayed during placement turn or by the non-active player.");

        var phaseCard = BiomassDinosaur(32016, doubleBiomass: true);
        Check(PutInHand(active, phaseCard) &&
            active.ResetTurnState() &&
            active.AddCardToBiomass(phaseCard) &&
            !game.PlayBiomassCard(active, phaseCard, BiomeType.Tundra),
            "A Biomass card should not be playable outside the Main phase.");

        var endedGame = NewStartedGame(out var endedPlayer, out _);
        Check(endedPlayer.SetHealth(0) &&
            !endedGame.AdvancePhase() &&
            endedGame.GetCurrentGameStatus == GameInstance.GameStatus.won,
            "The ended-game fixture should reach a terminal state.");
        var endedCard = BiomassDinosaur(32017, doubleBiomass: true);
        Check(PutInHand(endedPlayer, endedCard) &&
            endedPlayer.AddCardToBiomass(endedCard) &&
            !endedGame.PlayBiomassCard(endedPlayer, endedCard, BiomeType.Tundra),
            "A Biomass card should not be played after the game ends.");
    }

    private static void BiomassReplayDuplicateStateSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var card = BiomassDinosaur(32018, doubleBiomass: true);
        Check(PutInHand(player, card) && player.AddCardToBiomass(card),
            "The duplicate-state card should enter the Biomass Row.");
        Check(player.Biomass.Contains(card) &&
            !game.PlayBiomassCard(player, card, BiomeType.Tundra),
            "The card should not be replayed during its placement turn.");

        game.AdvancePhase();
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        game.AdvancePhase();
        EndEmptyCombatTurn(game);
        AdvanceToMain(game);
        Check(!game.PlayBiomassCard(player, card, BiomeType.Tundra) &&
            player.Biomass.Contains(card) &&
            player.GetCurrentBiomass() == 0,
            "A Double Biomass card should not pay its own replay cost.");

        Check(player.AddBiomass(2) &&
            game.PlayBiomassCard(player, card, BiomeType.Tundra) &&
            !player.Biomass.Contains(card) &&
            card.GetCurrentZoneName() == CardZones.InPlay,
            "External Biomass should allow the card to move from the row to the board.");

        Check(!game.PlayBiomassCard(player, card, BiomeType.Tundra) &&
            !player.Biomass.Contains(card) &&
            card.GetCurrentZoneName() == CardZones.InPlay,
            "A Double Biomass card should not be played twice or occupy both zones.");

        Check(player.Biomass.Size() == 0 &&
            card.GetCurrentZoneName() == CardZones.InPlay,
            "A replayed Double Biomass card should not duplicate or return to the row.");
    }
}
