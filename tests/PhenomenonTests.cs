internal static partial class SmokeTests
{
    private static CardInstance Phenomenon(long id = 1, int cost = 1)
    {
        return new CardInstance(
            new EffectCardData($"Phenomenon {id}", TestCardIDs.FromInt((int)id), cost, 900, CardType.Phenomenon),
            id);
    }

    private static void PutPhenomenonInHand(PlayerState player, CardInstance card)
    {
        Check(card.SendToHand() && player.Hand.Push(card),
            "The Phenomenon should be placed in the player's hand.");
    }

    private static void PhenomenonInitialStateSmoke()
    {
        var board = new BoardState();

        Check(board.CurrentPhenomenon != null &&
            !board.IsCurrentPhenomenon(board.CurrentPhenomenon),
            "A board should start with the null Phenomenon.");
        Check(board.CurrentPhenomenon!.GetCurrentZoneName() != CardZones.InPlay,
            "The null Phenomenon should not be in play.");
        Check(board.DestroyCurrentPhenomenon() == false,
            "Destroying the null Phenomenon should return false.");
    }

    private static void PhenomenonPlayAndStateSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var phenomenon = Phenomenon(41000, 2);
        PutPhenomenonInHand(player, phenomenon);

        Check(player.AddBiomass(2) && game.PlayCard(player, phenomenon, BiomeType.Tundra),
            "A player should be able to play a Phenomenon during Main.");
        var board = GameBoard(game);
        Check(board.IsCurrentPhenomenon(phenomenon) &&
            board.CurrentPhenomenon == phenomenon,
            "Playing a Phenomenon should set CurrentPhenomenon.");
        Check(phenomenon.GetCurrentZoneName() == CardZones.InPlay &&
            board.GetController(phenomenon) == player,
            "The Phenomenon should enter InPlay and retain its controller mapping.");
        Check(!board.GetCardsInPlay().Contains(phenomenon) &&
            phenomenon.GetCurrentBiome() == BiomeType.None,
            "A Phenomenon should not enter CardsInPlay or receive a biome.");
        Check(game.GetCurrentGameStatus == GameInstance.GameStatus.active,
            "Playing a Phenomenon should leave the active game status intact.");
    }

    private static void PhenomenonPlayValidationSmoke()
    {
        var game = NewStartedGame(out var player, out var opponent);
        var instant = new CardInstance(
            new EffectCardData("Not a Phenomenon", TestCardIDs.FromInt(41001), 1, 901, CardType.Instant),
            41001);
        var board = GameBoard(game);

        Check(!board.AddPhenomenonToBoard(null!, Phenomenon(41002)) &&
            !board.AddPhenomenonToBoard(player, null!),
            "Null Phenomenon players and cards should be rejected.");
        Check(!board.AddPhenomenonToBoard(player, instant),
            "A non-Phenomenon should not be accepted by AddPhenomenonToBoard.");
        Check(!board.MigrateCard(Phenomenon(41003), BiomeType.Tundra),
            "A Phenomenon should not be migrated as a Dinosaur.");

        AdvanceToMain(game);
        var insufficient = Phenomenon(41004, 3);
        PutPhenomenonInHand(player, insufficient);
        Check(player.AddBiomass(2) &&
            !game.PlayCard(player, insufficient, BiomeType.Tundra) &&
            player.Hand.Contains(insufficient) &&
            insufficient.GetCurrentZoneName() == CardZones.Hand &&
            player.GetCurrentBiomass() == 2,
            "An underfunded Phenomenon should stay in hand and preserve the player's Biomass.");

        var outsideMainGame = NewStartedGame(out var outsideMainPlayer, out _);
        var outsideMain = Phenomenon(41005);
        PutPhenomenonInHand(outsideMainPlayer, outsideMain);
        Check(!outsideMainGame.PlayCard(outsideMainPlayer, outsideMain, BiomeType.Tundra) &&
            outsideMainPlayer.Hand.Contains(outsideMain),
            "A Phenomenon should not be playable outside Main.");

        var opponentCard = Phenomenon(41006);
        PutPhenomenonInHand(opponent, opponentCard);
        Check(opponent.AddBiomass(1) &&
            !game.PlayCard(opponent, opponentCard, BiomeType.Tundra) &&
            opponent.Hand.Contains(opponentCard),
            "Only the active player should be able to play a Phenomenon.");
    }

    private static void PhenomenonReplacementSmoke()
    {
        var board = new BoardState();
        var firstOwner = new PlayerState(new Deck());
        var secondOwner = new PlayerState(new Deck());
        var first = Phenomenon(41007);
        var second = Phenomenon(41008);

        Check(board.AddPhenomenonToBoard(firstOwner, first) &&
            board.AddPhenomenonToBoard(secondOwner, second),
            "A second Phenomenon should replace the current one.");
        Check(first.GetCurrentZoneName() == CardZones.Tarpits &&
            firstOwner.Tarpits.Contains(first) &&
            board.GetController(first) == null,
            "The replaced Phenomenon should enter its owner's Tarpits and lose its mapping.");
        Check(board.CurrentPhenomenon == second &&
            board.IsCurrentPhenomenon(second) &&
            board.GetController(second) == secondOwner,
            "The replacement should become the current Phenomenon with the new controller.");
    }

    private static void PhenomenonDestructionSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var phenomenon = Phenomenon(41009);

        Check(board.AddPhenomenonToBoard(owner, phenomenon) &&
            board.DestroyCurrentPhenomenon(),
            "Destroying the current Phenomenon should succeed.");
        Check(phenomenon.GetCurrentZoneName() == CardZones.Tarpits &&
            owner.Tarpits.Contains(phenomenon) &&
            board.GetController(phenomenon) == null &&
            !board.IsCurrentPhenomenon(phenomenon),
            "Destroyed Phenomenon state should be cleared completely.");
        Check(board.DestroyCurrentPhenomenon() == false,
            "A Phenomenon should not be destroyed twice.");
    }

    private static void DinosaurBoardInteractionAfterPhenomenonSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var phenomenon = Phenomenon(41010);
        var dinosaur = Instance(41011);

        Check(board.AddPhenomenonToBoard(player, phenomenon) &&
            board.AddCardToBoard(player, dinosaur, BiomeType.Plains),
            "A Dinosaur should still enter play while a Phenomenon is active.");
        Check(board.GetCardsInPlay().Contains(dinosaur) &&
            !board.GetCardsInPlay().Contains(phenomenon),
            "Only the Dinosaur should be included in CardsInPlay.");
    }

    private static void PhenomenonTimingAndZoneBoundariesSmoke()
    {
        var game = NewStartedGame(out var player, out var opponent);
        AdvanceToMain(game);
        var noneBiome = Phenomenon(41020, 1);
        PutPhenomenonInHand(player, noneBiome);
        Check(player.AddBiomass(1) &&
            game.PlayCard(player, noneBiome, BiomeType.None),
            "A Phenomenon should be playable during Main with BiomeType.None.");
        var board = GameBoard(game);
        Check(noneBiome.GetCurrentBiome() == BiomeType.None &&
            noneBiome.GetCurrentZoneName() == CardZones.InPlay &&
            !board.GetCardsInPlay().Contains(noneBiome) &&
            board.GetController(noneBiome) == player,
            "A Phenomenon played with None should have no biome, remain outside CardsInPlay, and retain its controller.");

        Check(!board.AddPhenomenonToBoard(player, noneBiome) &&
            board.IsCurrentPhenomenon(noneBiome),
            "A Phenomenon already in play cannot be played again.");

        var setup = new GameInstance(
            new PlayerState(new Deck()),
            new PlayerState(new Deck()),
            new CardInstanceIDGenerator());
        var setupPlayer = new PlayerState(new Deck());
        var setupPhenomenon = Phenomenon(41022);
        PutPhenomenonInHand(setupPlayer, setupPhenomenon);
        Check(!setup.PlayCard(setupPlayer, setupPhenomenon, BiomeType.None) &&
            setupPhenomenon.GetCurrentZoneName() == CardZones.Hand,
            "A Phenomenon cannot be played before the game starts.");

        var outsideMainGame = NewStartedGame(out var outsideMainPlayer, out _);
        var outsideMain = Phenomenon(41021);
        PutPhenomenonInHand(outsideMainPlayer, outsideMain);
        Check(!outsideMainGame.PlayCard(outsideMainPlayer, outsideMain, BiomeType.None) &&
            outsideMainPlayer.Hand.Contains(outsideMain),
            "A Phenomenon cannot be played outside Main.");

        var dinosaur = Instance(41023);
        PutPhenomenonInHand(player, dinosaur);
        Check(player.AddBiomass(1) && !game.PlayCard(player, dinosaur, BiomeType.None) &&
            dinosaur.GetCurrentZoneName() == CardZones.Hand,
            "A Dinosaur cannot be played with BiomeType.None.");

        var pendingCard = Phenomenon(41024);
        PutPhenomenonInHand(player, pendingCard);
        var pendingOrder = new List<int>();
        Check(game.AddPendingEffect(Pending(player, 41025, pendingOrder), player) &&
            !game.PlayCard(player, pendingCard, BiomeType.None) &&
            player.Hand.Contains(pendingCard),
            "A Phenomenon cannot be played while effects are pending.");

        var opponentCard = Phenomenon(41026);
        PutPhenomenonInHand(opponent, opponentCard);
        Check(opponent.AddBiomass(1) &&
            !game.PlayCard(opponent, opponentCard, BiomeType.None) &&
            opponent.Hand.Contains(opponentCard),
            "Only the active player may play a Phenomenon.");
    }

    private static void PhenomenonReplacementRollbackSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var first = Phenomenon(41027);
        var invalid = Instance(41028);
        PutPhenomenonInHand(owner, invalid);

        Check(board.AddPhenomenonToBoard(owner, first) &&
            !board.AddPhenomenonToBoard(owner, invalid) &&
            board.IsCurrentPhenomenon(first) &&
            first.IsInPlay() &&
            owner.Hand.Contains(invalid) &&
            invalid.GetCurrentZoneName() == CardZones.Hand,
            "An invalid replacement should leave the current Phenomenon and replacement card unchanged.");

        var second = Phenomenon(41029);
        PutPhenomenonInHand(owner, second);
        Check(board.AddPhenomenonToBoard(owner, second),
            "A valid replacement should be accepted from its original Hand zone.");
        Check(board.IsCurrentPhenomenon(second) &&
            first.IsInTarpits() &&
            owner.Tarpits.Contains(first) &&
            board.GetController(first) == null &&
            second.GetCurrentZoneName() == CardZones.InPlay &&
            second.GetCurrentBiome() == BiomeType.None &&
            board.GetController(second) == owner,
            "A successful replacement should send the old Phenomenon to its owner's Tarpits and make the new one current.");

        Check(!board.AddPhenomenonToBoard(owner, second) &&
            board.IsCurrentPhenomenon(second) &&
            second.IsInPlay(),
            "A Phenomenon already in play cannot be played again.");
    }

    private static void PhenomenonBiomassReplacementSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var first = Phenomenon(41030);
        PutPhenomenonInHand(player, first);
        Check(player.AddBiomass(1) && game.PlayCard(player, first, BiomeType.None),
            "The initial Phenomenon should enter play.");

        var replacement = Phenomenon(41031);
        Check(replacement.SendToHand() &&
            player.Hand.Push(replacement) &&
            player.AddCardToBiomass(replacement) &&
            replacement.IsInBiomass() &&
            player.ResetTurnState() &&
            player.AddBiomass(1),
            "The normal Phenomenon should be prepared in the Biomass Row.");
        var board = GameBoard(game);
        var biomassBefore = player.GetCurrentBiomass();
        Check(!game.PlayBiomassCard(player, replacement, BiomeType.None) &&
            board.IsCurrentPhenomenon(first) &&
            replacement.IsInBiomass() &&
            player.GetCurrentBiomass() == biomassBefore,
            "A normal Phenomenon in the Biomass Row should be rejected unchanged until a supported replay rule exists.");

        var failed = Phenomenon(41032, 2);
        PutPhenomenonInHand(player, failed);
        biomassBefore = player.GetCurrentBiomass();
        Check(!game.PlayCard(player, failed, BiomeType.None) &&
            failed.GetCurrentZoneName() == CardZones.Hand &&
            player.Hand.Contains(failed) &&
            player.GetCurrentBiomass() == biomassBefore &&
            board.IsCurrentPhenomenon(first),
            "A failed Phenomenon replacement should preserve the card, Biomass, and current Phenomenon.");

        var dinosaur = Instance(41033);
        Check(!board.MigrateCard(replacement, BiomeType.Tundra) &&
            !board.CanTargetCard(dinosaur, replacement) &&
            board.IsCurrentPhenomenon(first),
            "A Phenomenon cannot migrate as a Dinosaur or be targeted by dinosaur-only board operations.");
    }
}
