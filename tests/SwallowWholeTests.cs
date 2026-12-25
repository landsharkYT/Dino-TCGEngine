internal static partial class SmokeTests
{
    private static BoardState GameBoard(GameInstance game)
    {
        return (BoardState)typeof(GameInstance)
            .GetField("_board", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(game)!;
    }

    private static CardInstance SwallowCard(long id, bool doubleBiomass = false)
    {
        var keywords = new List<KeywordType> { Keywords.SwallowWhole };
        if (doubleBiomass)
        {
            keywords.Add(Keywords.DoubleBiomass);
        }
        return Instance(id, keywords: keywords);
    }

    private static CardInstance SizedDinosaur(long id, int size, List<KeywordType>? keywords = null)
    {
        var data = new DinoCardData(
            "Sized Dinosaur",
            TestCardIDs.FromInt(1),
            1,
            5,
            3,
            2,
            size,
            7,
            "species-12",
            (int)TribeType.Tyrannosaurs,
            new List<string> { Traits.Carnivore },
            keywords ?? new List<KeywordType>());
        return new CardInstance(data, id);
    }

    private static GameInstance SwallowGame(
        out PlayerState sourcePlayer,
        out PlayerState targetPlayer,
        out CardInstance source,
        out CardInstance target,
        BiomeType sourceBiome = BiomeType.Tundra,
        BiomeType targetBiome = BiomeType.Tundra,
        int targetSize = 2,
        List<KeywordType>? targetKeywords = null)
    {
        var game = NewStartedGame(out sourcePlayer, out targetPlayer);
        AdvanceToMain(game);
        source = SwallowCard(50200);
        target = SizedDinosaur(50201, targetSize, targetKeywords);
        Check(source.SendToHand() && sourcePlayer.Hand.Push(source) &&
            sourcePlayer.AddBiomass(10) &&
            GameBoard(game).AddCardToBoard(targetPlayer, target, targetBiome),
            "The Swallow Whole source and target should be prepared.");
        if (sourceBiome != targetBiome)
        {
            Check(sourceBiome == BiomeType.Tundra && targetBiome == BiomeType.Wetlands,
                "The focused Swallow Whole fixture only supports its adjacent biome setup.");
        }
        return game;
    }

    private static void SwallowWholeHandPlaySmoke()
    {
        var game = SwallowGame(out var sourcePlayer, out var targetPlayer, out var source, out var target);
        Check(game.PlayCard(sourcePlayer, source, BiomeType.Tundra, target),
            "A hand-played Swallow Whole dinosaur should enter play.");
        Check(source.IsInPlay() && target.IsInTarpits() && targetPlayer.Tarpits.Size() == 1,
            "Hand-played Swallow Whole should remove an opposing Size 2 target in the same biome.");
    }

    private static void SwallowWholeBiomassReplaySmoke()
    {
        var game = SwallowGame(out var sourcePlayer, out var targetPlayer, out var source, out var target);
        source.RemoveKeyword(Keywords.SwallowWhole.Name, 1);
        source.AddKeyword(Keywords.SwallowWhole.Name, 1);
        source.AddKeyword(Keywords.DoubleBiomass.Name, 1);
        Check(sourcePlayer.AddCardToBiomass(source),
            "The Swallow Whole source should enter the Biomass Row legally.");
        Check(source.IsFaceUp() && source.HasKeyword(Keywords.DoubleBiomass.Name) &&
            sourcePlayer.ResetTurnState() && sourcePlayer.AddBiomass(2),
            "The Double Biomass source should become replayable after its placement turn.");
        Check(sourcePlayer.CanPlayFromBiomass(source),
            $"The source should be replayable: zone={source.GetCurrentZoneName()}, faceUp={source.IsFaceUp()}, tapped={source.IsTapped()}, biomass={sourcePlayer.GetCurrentBiomass()}.");
        Check(game.PlayBiomassCard(sourcePlayer, source, BiomeType.Tundra, target),
            "A Double Biomass Swallow Whole dinosaur should replay from the Biomass Row.");
        Check(source.IsInPlay() && target.IsInTarpits() && targetPlayer.Tarpits.Size() == 1,
            "Biomass-row replay should trigger Swallow Whole on entry.");
    }

    private static void SwallowWholeTargetValidationSmoke()
    {
        var sizeThreeGame = SwallowGame(out var player, out var opponent, out var source, out var sizeThree,
            targetSize: 3);
        Check(!sizeThreeGame.PlayCard(player, source, BiomeType.Tundra, sizeThree) &&
            player.Hand.Contains(source) && player.GetCurrentBiomass() == 10 && sizeThree.IsInPlay(),
            "A Size 3 target should reject the Swallow Whole play before payment.");

        var biomeGame = SwallowGame(out player, out opponent, out source, out var otherBiome,
            targetBiome: BiomeType.Wetlands);
        Check(!biomeGame.PlayCard(player, source, BiomeType.Tundra, otherBiome) &&
            player.Hand.Contains(source) && player.GetCurrentBiomass() == 10 && otherBiome.IsInPlay(),
            "A target outside the chosen entry biome should reject the Swallow Whole play before payment.");

        var friendlyGame = NewStartedGame(out player, out opponent);
        AdvanceToMain(friendlyGame);
        source = SwallowCard(50202);
        var friendlyTarget = SizedDinosaur(50203, 2);
        Check(source.SendToHand() && player.Hand.Push(source) && player.AddBiomass(10) &&
            GameBoard(friendlyGame).AddCardToBoard(player, friendlyTarget, BiomeType.Tundra) &&
            !friendlyGame.PlayCard(player, source, BiomeType.Tundra, friendlyTarget) &&
            player.Hand.Contains(source) && player.GetCurrentBiomass() == 10 && friendlyTarget.IsInPlay(),
            "A friendly target should reject the Swallow Whole play before payment.");
    }

    private static void SwallowWholeMissingAndSelfTargetSmoke()
    {
        var game = SwallowGame(out var player, out var opponent, out var source, out var target);
        Check(!game.PlayCard(player, source, BiomeType.Tundra) && player.Hand.Contains(source) &&
            player.GetCurrentBiomass() == 10 && target.IsInPlay(),
            "A missing Swallow Whole target should leave the dinosaur in hand and Biomass unchanged.");

        var board = new BoardState();
        player = new PlayerState(new Deck());
        source = SwallowCard(50204);
        Check(board.AddCardToBoard(player, source, BiomeType.Tundra) &&
            !board.ResolveSwallowWhole(source, source) && source.IsInPlay(),
            "Swallow Whole should reject targeting itself.");
    }

    private static void SwallowWholeInvalidTargetSmoke()
    {
        var game = SwallowGame(out var player, out var opponent, out var source, out var target,
            targetKeywords: new List<KeywordType> { Keywords.Camo });
        var outsideTarget = SizedDinosaur(50205, 2);
        Check(outsideTarget.SendToTarpits() &&
            !game.PlayCard(player, source, BiomeType.Tundra, outsideTarget) &&
            player.Hand.Contains(source) && player.GetCurrentBiomass() == 10 &&
            outsideTarget.IsInTarpits(),
            "An off-board target should reject the Swallow Whole play before payment.");
        Check(!game.PlayCard(player, source, BiomeType.Tundra, target) &&
            player.Hand.Contains(source) && player.GetCurrentBiomass() == 10 && target.IsInPlay(),
            "An active Camo target should reject the Swallow Whole play before payment.");
        Check(source.AddKeyword(Keywords.KeenEyes.Name, 1) && game.PlayCard(player, source, BiomeType.Tundra, target) &&
            opponent.Tarpits.Contains(target) && player.GetCurrentBiomass() == 8,
            "Keen Eyes should permit a valid Swallow Whole play against an active Camo target.");
    }

    private static void SwallowWholeDecomposeSmoke()
    {
        var game = SwallowGame(out var sourcePlayer, out var targetPlayer, out var source, out var target,
            targetKeywords: new List<KeywordType> { Keywords.Decompose });
        Check(game.PlayCard(sourcePlayer, source, BiomeType.Tundra, target),
            "The Swallow Whole source should enter play for the Decompose case.");
        Check(target.IsInTarpits(), "The Decompose target should be in the Tarpits after Swallow Whole.");
        Check(targetPlayer.GetCurrentBiomass() == 1 && sourcePlayer.GetCurrentBiomass() == 8,
            "Swallowing a Decompose target should grant one Biomass to its controller exactly once.");
    }

    private static void SwallowWholeHatchlingSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var parent = Instance(50206, traits: new List<string> { Traits.Herbivore });
        var source = SwallowCard(50207);
        Check(board.AddCardToBoard(targetPlayer, parent, BiomeType.Tundra),
            "The Hatchling parent should enter play.");
        var hatchling = Hatchling.Create(parent, 50208);
        Check(board.AddCardToBoard(targetPlayer, hatchling, BiomeType.Tundra) &&
            board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.ResolveSwallowWhole(source, hatchling) &&
            hatchling.GetCurrentZoneName() == CardZones.Void &&
            !board.GetCardsInPlay().Contains(hatchling),
            "A valid opposing Hatchling target should leave play into Void.");
    }

    private static void SwallowWholeTriggerExclusionsSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = SwallowCard(50209);
        var deathThroes = SizedDinosaur(50210, 2,
            new List<KeywordType> { Keywords.DeathThroes });
        var regeneration = SizedDinosaur(50211, 2,
            new List<KeywordType> { Keywords.Regeneration });
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, deathThroes, BiomeType.Tundra) &&
            board.ResolveSwallowWhole(source, deathThroes) &&
            deathThroes.IsInTarpits() &&
            board.AddCardToBoard(targetPlayer, regeneration, BiomeType.Tundra) &&
            board.ResolveSwallowWhole(source, regeneration) &&
            regeneration.IsInTarpits(),
            "Swallow Whole should directly remove valid Death Throes and Regeneration targets.");
        Check(source.GetCurrentHealth() == 5 && targetPlayer.GetCurrentBiomass() == 0,
            "Swallow Whole should not trigger combat-only Death Throes or Regeneration.");
    }

    private static void SwallowWholeRepeatAndStateClearSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = SwallowCard(50212);
        var target = SizedDinosaur(50213, 2, new List<KeywordType> { Keywords.Decompose });
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            target.AddCounter(Counters.Poison.Name, 1) && target.ApplyArmorDamage(1) &&
            board.ResolveSwallowWhole(source, target) &&
            target.IsInTarpits() && targetPlayer.Tarpits.Size() == 1 &&
            targetPlayer.GetCurrentBiomass() == 1 &&
            target.GetCurrentDefense() == 2 &&
            !board.ResolveSwallowWhole(source, target) &&
            targetPlayer.GetCurrentBiomass() == 1,
            "Swallow Whole should clear transferred state and reject repeated resolution without duplicating Decompose.");
    }
}
