internal static partial class SmokeTests
{
    private static CardInstance ProwlerCard(long id, bool haste = false)
    {
        var keywords = new List<KeywordType> { Keywords.Prowler };
        if (haste) keywords.Add(Keywords.Haste);
        return Instance(id, keywords: keywords);
    }

    private static GameInstance ProwlerGame(out PlayerState player, CardInstance card)
    {
        var game = NewStartedGame(out player, out _);
        card.SendToHand();
        player.Hand.Push(card);
        return game;
    }

    private static void ProwlerMainAndEntrySmoke()
    {
        var game = ProwlerGame(out var player, ProwlerCard(50700));
        AdvanceToMain(game);
        var prowler = player.Hand.Peek();
        Check(player.AddBiomass(2) && game.PlayCard(player, prowler, BiomeType.Tundra) &&
            prowler.IsInPlay() && prowler.IsTapped(),
            "A Prowler should play during Main and enter tapped without Haste.");

        var hasteGame = ProwlerGame(out var hastePlayer, ProwlerCard(50701, true));
        AdvanceToMain(hasteGame);
        var hasteProwler = hastePlayer.Hand.Peek();
        Check(hastePlayer.AddBiomass(2) && hasteGame.PlayCard(hastePlayer, hasteProwler, BiomeType.Tundra) &&
            hasteProwler.IsInPlay() && !hasteProwler.IsTapped(),
            "A Haste Prowler should enter untapped when played during Main.");
    }

    private static void ProwlerNonMainPhaseSmoke()
    {
        var upkeepGame = ProwlerGame(out var upkeepPlayer, ProwlerCard(50710));
        var upkeepCard = upkeepPlayer.Hand.Peek();
        Check(upkeepPlayer.AddBiomass(2) && !upkeepGame.PlayCard(upkeepPlayer, upkeepCard, BiomeType.Tundra) &&
            upkeepGame.GetCurrentPhase == GameInstance.GamePhases.Untap,
            "A Prowler should not play during Untap.");

        var drawGame = ProwlerGame(out var drawPlayer, ProwlerCard(50711));
        Check(drawGame.AdvancePhase() && drawGame.GetCurrentPhase == GameInstance.GamePhases.Upkeep &&
            drawGame.AdvancePhase() && drawGame.GetCurrentPhase == GameInstance.GamePhases.Draw,
            "The Prowler fixture should reach Draw.");
        var drawCard = drawPlayer.Hand.Peek();
        Check(drawPlayer.AddBiomass(2) && !drawGame.PlayCard(drawPlayer, drawCard, BiomeType.Tundra),
            "A Prowler should not play during Draw.");

        var combatGame = ProwlerGame(out var combatPlayer, ProwlerCard(50712));
        AdvanceToMain(combatGame);
        Check(combatGame.AdvancePhase() && combatGame.GetCurrentPhase == GameInstance.GamePhases.Combat,
            "The Prowler fixture should reach Combat.");
        var combatCard = combatPlayer.Hand.Peek();
        Check(combatPlayer.AddBiomass(2) && !combatGame.PlayCard(combatPlayer, combatCard, BiomeType.Tundra),
            "A Prowler should not play during Combat yet.");

        var endGame = ProwlerGame(out var endPlayer, ProwlerCard(50713));
        AdvanceToMain(endGame);
        Check(endGame.AdvancePhase() &&
            endGame.DeclareAttackers(endPlayer, new List<CardInstance>()) &&
            endGame.FinishBlockerDeclaration() && endGame.ResolveCombat() &&
            endGame.AdvancePhase() && endGame.GetCurrentPhase == GameInstance.GamePhases.End,
            "The Prowler fixture should reach End after resolving Combat.");
        Check(endPlayer.AddBiomass(2) && !endGame.PlayCard(endPlayer, endPlayer.Hand.Peek(), BiomeType.Tundra),
            "A Prowler should not be playable during End yet.");
    }

    private static void ProwlerFailedPlayRollbackSmoke()
    {
        var game = ProwlerGame(out var player, ProwlerCard(50720));
        AdvanceToMain(game);
        var prowler = player.Hand.Peek();
        Check(player.AddBiomass(1) && !game.PlayCard(player, prowler, BiomeType.Tundra) &&
            player.Hand.Contains(prowler) && prowler.GetCurrentZoneName() == CardZones.Hand &&
            player.GetCurrentBiomass() == 1 && !prowler.IsInPlay(),
            "A failed Prowler play should preserve the card in hand and preserve Biomass.");
    }
}
