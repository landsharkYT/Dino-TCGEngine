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
        var data = new DinoCardData("Sized Dinosaur", TestCardIDs.FromInt(1), 1, 5, 3, 2, size, 7, "species-12", (int)TribeType.Tyrannosaurs, new List<string> { Traits.Carnivore }, keywords ?? new List<KeywordType>());
        return new CardInstance(data, id);
    }
    private static GameInstance SwallowGame(out PlayerState sourcePlayer, out PlayerState targetPlayer, out CardInstance source, out CardInstance target, BiomeType sourceBiome = BiomeType.Tundra, BiomeType targetBiome = BiomeType.Tundra, int targetSize = 2, List<KeywordType>? targetKeywords = null)
    {
        var game = NewStartedGame(out sourcePlayer, out targetPlayer);
        AdvanceToMain(game);
        source = SwallowCard(50200);
        target = SizedDinosaur(50201, targetSize, targetKeywords);
        Check(source.SendToHand() && sourcePlayer.Hand.Push(source) && sourcePlayer.AddBiomass(10) && GameBoard(game).AddCardToBoard(targetPlayer, target, targetBiome, game.GetTurnCount), "The Swallow Whole source and target should be prepared.");
        if (sourceBiome != targetBiome)
        {
            Check(sourceBiome == BiomeType.Tundra && targetBiome == BiomeType.Wetlands, "The focused Swallow Whole fixture only supports its adjacent biome setup.");
        }
        return game;
    }
    private static bool ChooseSwallowTarget(GameInstance game, PlayerState player, CardInstance target)
    {
        PendingCardChoice? choice = game.GetPendingCardChoice(player);
        return choice != null && choice.SelectableCards.Contains(target) && game.SubmitPendingCardChoice(player, target);
    }
    private static void SwallowWholeHandPlaySmoke()
    {
        var game = SwallowGame(out var sourcePlayer, out var targetPlayer, out var source, out var target);
        Check(game.PlayCard(sourcePlayer, source, BiomeType.Tundra), "A hand-played Swallow Whole dinosaur should enter play.");
        Check(ChooseSwallowTarget(game, sourcePlayer, target), "Swallow Whole should offer its target after entry.");
        Check(source.IsInPlay() && target.IsInPlay() && game.IsResponseWindowOpen() && game.HasPendingEffects(), "Swallow Whole should wait on the stack after the dinosaur enters play.");
        Check(game.PassPriority(sourcePlayer) && target.IsInPlay() && game.PassPriority(targetPlayer), "Swallow Whole should resolve after both players pass.");
        Check(source.IsInPlay() && target.IsInTarpits() && targetPlayer.Tarpits.Size() == 1, "Hand-played Swallow Whole should remove an opposing Size 2 target in the same biome.");
    }
    private static void SwallowWholeBiomassReplaySmoke()
    {
        var game = SwallowGame(out var sourcePlayer, out var targetPlayer, out var source, out var target);
        source.RemoveKeyword(Keywords.SwallowWhole.Name, 1);
        source.AddKeyword(Keywords.SwallowWhole.Name, 1);
        source.AddKeyword(Keywords.DoubleBiomass.Name, 1);
        Check(sourcePlayer.AddCardToBiomass(source), "The Swallow Whole source should enter the Biomass Row legally.");
        Check(source.IsFaceUp() && source.HasKeyword(Keywords.DoubleBiomass.Name) && sourcePlayer.ResetTurnState() && sourcePlayer.AddBiomass(2), "The Double Biomass source should become replayable after its placement turn.");
        Check(sourcePlayer.CanPlayFromBiomass(source), $"The source should be replayable: zone={source.GetCurrentZoneName()}, faceUp={source.IsFaceUp()}, tapped={source.IsTapped()}, biomass={sourcePlayer.GetCurrentBiomass()}.");
        Check(game.PlayBiomassCard(sourcePlayer, source, BiomeType.Tundra), "A Double Biomass Swallow Whole dinosaur should replay from the Biomass Row.");
        Check(ChooseSwallowTarget(game, sourcePlayer, target), "Swallow Whole should offer its target after entry.");
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Check(source.IsInPlay() && target.IsInTarpits() && targetPlayer.Tarpits.Size() == 1, "Biomass-row replay should trigger Swallow Whole on entry.");
    }
    private static void SwallowWholeTargetValidationSmoke()
    {
        var sizeThreeGame = SwallowGame(out var player, out _, out var source, out var sizeThree, targetSize: 3);
        Check(sizeThreeGame.PlayCard(player, source, BiomeType.Tundra) && source.IsInPlay() && sizeThree.IsInPlay() && sizeThreeGame.GetPendingCardChoice(player) == null, "A Size 3 enemy should not prevent entry or become a Swallow Whole choice.");

        var biomeGame = SwallowGame(out player, out _, out source, out var otherBiome, targetBiome: BiomeType.Wetlands);
        Check(biomeGame.PlayCard(player, source, BiomeType.Tundra) && source.IsInPlay() && otherBiome.IsInPlay() && biomeGame.GetPendingCardChoice(player) == null, "An enemy in another biome should not become a Swallow Whole choice.");

        var friendlyGame = NewStartedGame(out player, out _);
        AdvanceToMain(friendlyGame);
        source = SwallowCard(50202);
        var friendlyTarget = SizedDinosaur(50203, 2);
        Check(source.SendToHand() && player.Hand.Push(source) && player.AddBiomass(10) && GameBoard(friendlyGame).AddCardToBoard(player, friendlyTarget, BiomeType.Tundra, friendlyGame.GetTurnCount), "The friendly-target case should be prepared.");
        Check(friendlyGame.PlayCard(player, source, BiomeType.Tundra) && source.IsInPlay() && friendlyTarget.IsInPlay() && friendlyGame.GetPendingCardChoice(player) == null, "A friendly dinosaur should not become a Swallow Whole choice.");
    }
    private static void SwallowWholeMissingAndSelfTargetSmoke()
    {
        var game = SwallowGame(out var player, out var opponent, out var source, out var target);
        Check(game.PlayCard(player, source, BiomeType.Tundra) && source.IsInPlay() && player.GetCurrentBiomass() == 8 && target.IsInPlay(), "A Swallow Whole dinosaur should enter play before its target is chosen.");
        Check(game.SubmitPendingCardChoice(player, null), "The player should be able to decline Swallow Whole after entry.");

        var board = new BoardState();
        player = new PlayerState(new Deck());
        source = SwallowCard(50204);
        Check(board.AddCardToBoard(player, source, BiomeType.Tundra, 1) && !board.ResolveSwallowWhole(source, source) && source.IsInPlay(), "Swallow Whole should reject targeting itself.");
    }
    private static void SwallowWholeInvalidTargetSmoke()
    {
        var game = SwallowGame(out var player, out _, out var source, out var target, targetKeywords: new List<KeywordType> { Keywords.Camo });
        Check(game.PlayCard(player, source, BiomeType.Tundra) && source.IsInPlay() && target.IsInPlay() && game.GetPendingCardChoice(player) == null, "Active Camo should hide the target without preventing the dinosaur from entering.");

        var keenGame = SwallowGame(out player, out var opponent, out source, out target, targetKeywords: new List<KeywordType> { Keywords.Camo });
        Check(source.AddKeyword(Keywords.KeenEyes.Name, 1) && keenGame.PlayCard(player, source, BiomeType.Tundra), "Keen Eyes should let the dinosaur enter and offer a Camo target.");

        var outsideTarget = SizedDinosaur(50205, 2);
        Check(outsideTarget.SendToTarpits() && !keenGame.SubmitPendingCardChoice(player, outsideTarget), "An off-board card should be rejected as a pending choice.");
        Check(ChooseSwallowTarget(keenGame, player, target), "Keen Eyes should expose the Camo dinosaur as a valid choice.");

        AdaptationAbilityTestFixtures.ResolveTopEffect(keenGame);

        Check(opponent.Tarpits.Contains(target) && player.GetCurrentBiomass() == 8, "Swallow Whole should remove the chosen Camo target after resolution.");
    }
    private static void SwallowWholeDecomposeSmoke()
    {
        var game = SwallowGame(out var sourcePlayer, out var targetPlayer, out var source, out var target, targetKeywords: new List<KeywordType> { Keywords.Decompose });
        Check(game.PlayCard(sourcePlayer, source, BiomeType.Tundra), "The Swallow Whole source should enter play for the Decompose case.");
        Check(ChooseSwallowTarget(game, sourcePlayer, target), "Swallow Whole should offer its target after entry.");
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Check(target.IsInTarpits(), "The Decompose target should be in the Tarpits after Swallow Whole.");
        Check(targetPlayer.GetCurrentBiomass() == 1 && sourcePlayer.GetCurrentBiomass() == 8, "Swallowing a Decompose target should grant one Biomass to its controller exactly once.");
    }
    private static void SwallowWholeHatchlingSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var parent = Instance(50206, traits: new List<string> { Traits.Herbivore });
        var source = SwallowCard(50207);
        Check(board.AddCardToBoard(targetPlayer, parent, BiomeType.Tundra, 1), "The Hatchling parent should enter play.");
        var hatchling = Hatchling.Create(parent, 50208);
        Check(board.AddCardToBoard(targetPlayer, hatchling, BiomeType.Tundra, 1) && board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra, 1) && board.ResolveSwallowWhole(source, hatchling) && hatchling.GetCurrentZoneName() == CardZones.Void && !board.GetCardsInPlay().Contains(hatchling), "A valid opposing Hatchling target should leave play into Void.");
    }
    private static void SwallowWholeTriggerExclusionsSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = SwallowCard(50209);
        var deathThroes = SizedDinosaur(50210, 2, new List<KeywordType> { Keywords.DeathThroes });
        var regeneration = SizedDinosaur(50211, 2, new List<KeywordType> { Keywords.Regeneration });
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra, 1) && board.AddCardToBoard(targetPlayer, deathThroes, BiomeType.Tundra, 1) && board.ResolveSwallowWhole(source, deathThroes) && deathThroes.IsInTarpits() && board.AddCardToBoard(targetPlayer, regeneration, BiomeType.Tundra, 1) && board.ResolveSwallowWhole(source, regeneration) && regeneration.IsInTarpits(), "Swallow Whole should directly remove valid Death Throes and Regeneration targets.");
        Check(source.GetCurrentHealth() == 5 && targetPlayer.GetCurrentBiomass() == 0, "Swallow Whole should not trigger combat-only Death Throes or Regeneration.");
    }
    private static void SwallowWholeRepeatAndStateClearSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = SwallowCard(50212);
        var target = SizedDinosaur(50213, 2, new List<KeywordType> { Keywords.Decompose });
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra, 1) && board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra, 1) && target.AddCounter(Counters.Poison.Name, 1) && target.ApplyArmorDamage(1) && board.ResolveSwallowWhole(source, target) && target.IsInTarpits() && targetPlayer.Tarpits.Size() == 1 && targetPlayer.GetCurrentBiomass() == 1 && target.GetCurrentDefense() == 2 && !board.ResolveSwallowWhole(source, target) && targetPlayer.GetCurrentBiomass() == 1, "Swallow Whole should clear transferred state and reject repeated resolution without duplicating Decompose.");
    }
}
