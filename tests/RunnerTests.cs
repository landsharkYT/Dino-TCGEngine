internal static partial class SmokeTests
{
    private static void RunnerGameInstanceSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        AdvanceToMain(game);
        var runner = Instance(400, keywords: new List<KeywordType> { Keywords.Runner });
        runner.SendToHand();
        active.Hand.Push(runner);
        Check(active.AddBiomass(10) && game.PlayCard(active, runner, BiomeType.Tundra) &&
            runner.UntapCard(),
            "The active player's Runner should enter play and be untapped for the action tests.");

        Check(game.UseRunner(active, runner, BiomeType.Wetlands),
            "The active player should be able to use Runner during Main.");
        Check(runner.GetCurrentBiome() == BiomeType.Wetlands && runner.IsTapped(),
            "GameInstance Runner use should migrate and tap the Runner.");
        Check(active.GetCurrentBiomass() == 8,
            "Using Runner should not spend additional biomass beyond the card's play cost.");
        Check(!game.UseRunner(active, runner, BiomeType.Plains),
            "The same Runner should not be usable twice in one turn.");
        Check(runner.GetCurrentBiome() == BiomeType.Wetlands,
            "A rejected second Runner use should not change the biome.");
        Check(!game.UseRunner(opponent, runner, BiomeType.Plains),
            "The non-active player should not use Runner.");

        var outsideMainGame = NewStartedGame(out var outsideMainPlayer, out _);
        AdvanceToMain(outsideMainGame);
        var outsideMainRunner = Instance(401, keywords: new List<KeywordType> { Keywords.Runner });
        outsideMainRunner.SendToHand();
        outsideMainPlayer.Hand.Push(outsideMainRunner);
        Check(outsideMainPlayer.AddBiomass(10) && outsideMainGame.PlayCard(outsideMainPlayer, outsideMainRunner, BiomeType.Tundra) &&
            outsideMainRunner.UntapCard() && outsideMainGame.AdvancePhase(),
            "The Runner should be prepared before leaving Main.");
        Check(!outsideMainGame.UseRunner(outsideMainPlayer, outsideMainRunner, BiomeType.Wetlands),
            "Runner should be rejected outside Main.");

        var normalMigrationGame = NewStartedGame(out var normalPlayer, out _);
        AdvanceToMain(normalMigrationGame);
        var normalRunner = Instance(402, keywords: new List<KeywordType> { Keywords.Runner });
        normalRunner.SendToHand();
        normalPlayer.Hand.Push(normalRunner);
        Check(normalPlayer.AddBiomass(10) && normalMigrationGame.PlayCard(normalPlayer, normalRunner, BiomeType.Tundra) &&
            normalRunner.UntapCard() && normalMigrationGame.MigrateCard(normalPlayer, normalRunner, BiomeType.Wetlands),
            "Normal migration should move the Runner first.");
        Check(normalMigrationGame.UseRunner(normalPlayer, normalRunner, BiomeType.Plains),
            "Runner should work after normal migration under the independent-use interpretation.");
        Check(normalRunner.GetCurrentBiome() == BiomeType.Plains,
            "Runner should reach Plains after normal migration to Wetlands.");
    }

    private static void RunnerBoardStateSmoke()
    {
        var board = new BoardState();
        var controller = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var runner = Instance(410, keywords: new List<KeywordType> { Keywords.Runner });

        Check(board.AddCardToBoard(controller, runner, BiomeType.Tundra) && runner.UntapCard(),
            "The boardState Runner should enter play under its controller.");
        Check(board.MigrateWithRunner(controller, runner, BiomeType.Wetlands),
            "The controller should be able to use Runner through boardState.");
        Check(runner.GetCurrentBiome() == BiomeType.Wetlands,
            "A successful boardState Runner migration should change biome.");

        Check(runner.ResetForTurn() &&
            !board.MigrateWithRunner(opponent, runner, BiomeType.Plains),
            "The opponent should not be able to use another player's Runner.");
        Check(runner.GetCurrentBiome() == BiomeType.Wetlands,
            "An opponent's rejected Runner use should not change biome.");

        var unregisteredRunner = Instance(411, keywords: new List<KeywordType> { Keywords.Runner });
        Check(unregisteredRunner.DinoEnterPlay(BiomeType.Tundra) && unregisteredRunner.UntapCard() &&
            !board.MigrateWithRunner(controller, unregisteredRunner, BiomeType.Wetlands),
            "A Runner that is not on the board should be rejected.");
        Check(unregisteredRunner.GetCurrentBiome() == BiomeType.Tundra,
            "An unregistered Runner rejection should preserve biome.");

        var failedRunner = Instance(412, keywords: new List<KeywordType> { Keywords.Runner });
        Check(board.AddCardToBoard(controller, failedRunner, BiomeType.Tundra) && failedRunner.UntapCard() &&
            !board.MigrateWithRunner(controller, failedRunner, BiomeType.Plains),
            "boardState should reject a non-adjacent Runner destination.");
        Check(failedRunner.GetCurrentBiome() == BiomeType.Tundra && !failedRunner.IsTapped(),
            "A failed boardState Runner migration should preserve biome and tap state.");
    }
}
