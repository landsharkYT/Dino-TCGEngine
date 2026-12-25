internal static partial class SmokeTests
{
    private static CardInstance IntimidateDinosaur(long id, int size = 2, bool doubleBiomass = false)
    {
        var keywords = new List<KeywordType> { Keywords.Intimidate };
        if (doubleBiomass)
        {
            keywords.Add(Keywords.DoubleBiomass);
        }
        var data = new DinoCardData(
            "Intimidator",
            TestCardIDs.FromInt(1),
            2,
            5,
            3,
            2,
            size,
            7,
            "species-12",
            (int)TribeType.Tyrannosaurs,
            new List<string> { Traits.Carnivore },
            keywords);
        return new CardInstance(data, id);
    }

    private static CardInstance IntimidateTarget(long id, int size = 1)
    {
        var data = new DinoCardData(
            "Intimidate Target",
            TestCardIDs.FromInt(1),
            2,
            5,
            3,
            2,
            size,
            7,
            "species-12",
            (int)TribeType.Tyrannosaurs,
            new List<string> { Traits.Herbivore },
            new List<KeywordType>());
        return new CardInstance(data, id);
    }

    private static void IntimidateValidTargetSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = IntimidateDinosaur(50300);
        var target = IntimidateTarget(50301);
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            board.ResolveIntimidate(source, target, 4) &&
            !target.CanBlockOnTurn(4) &&
            !target.CanBlockOnTurn(5) &&
            target.CanBlockOnTurn(6),
            "A valid opposing lower-Size target should be unable to block through the next turn.");
    }

    private static void IntimidateCombatBoundarySmoke()
    {
        var board = new BoardState();
        var resolver = new CombatResolver(board);
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = IntimidateDinosaur(50302);
        var target = IntimidateTarget(50303);
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            source.UntapCard() && target.UntapCard() &&
            board.ResolveIntimidate(source, target, 7),
            "The focused combat fixture should resolve Intimidate.");

        var firstCombat = new CombatState();
        Check(resolver.DeclareAttackers(sourcePlayer, new List<CardInstance> { source }, sourcePlayer, firstCombat) &&
            !resolver.DeclareBlocker(targetPlayer, targetPlayer, sourcePlayer, source, target, firstCombat, 7),
            "An intimidated target should be rejected as a blocker on the current turn.");
    }

    private static void IntimidateTargetValidationSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = IntimidateDinosaur(50304, 2);
        var equal = IntimidateTarget(50305, 2);
        var larger = IntimidateTarget(50306, 3);
        var friendly = IntimidateTarget(50307, 1);
        var otherBiome = IntimidateTarget(50308, 1);
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, equal, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, larger, BiomeType.Tundra) &&
            board.AddCardToBoard(sourcePlayer, friendly, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, otherBiome, BiomeType.Wetlands) &&
            !board.ResolveIntimidate(source, equal, 1) &&
            !board.ResolveIntimidate(source, larger, 1) &&
            !board.ResolveIntimidate(source, friendly, 1) &&
            !board.ResolveIntimidate(source, otherBiome, 1) &&
            equal.CanBlockOnTurn(1) && larger.CanBlockOnTurn(1) &&
            friendly.CanBlockOnTurn(1) && otherBiome.CanBlockOnTurn(1),
            "Intimidate should reject equal-or-larger, friendly, and different-biome targets.");
    }

    private static void IntimidateMissingTargetSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var source = IntimidateDinosaur(50309);
        Check(source.SendToHand() && player.Hand.Push(source) && player.AddBiomass(5) &&
            !game.PlayCard(player, source, BiomeType.Tundra) && player.Hand.Contains(source) && player.GetCurrentBiomass() == 5,
            "A missing Intimidate target should leave the dinosaur in hand and Biomass unchanged.");
    }

    private static void IntimidateBiomassReplaySmoke()
    {
        var game = NewStartedGame(out var player, out var opponent);
        AdvanceToMain(game);
        var source = IntimidateDinosaur(50310, 2, true);
        var target = IntimidateTarget(50311);
        Check(source.SendToHand() && player.Hand.Push(source) &&
            player.AddBiomass(5) &&
            GameBoard(game).AddCardToBoard(opponent, target, BiomeType.Tundra) &&
            player.AddCardToBiomass(source) &&
            player.ResetTurnState() && player.AddBiomass(2),
            "The Double Biomass Intimidate dinosaur should be ready to replay.");
        Check(!game.PlayBiomassCard(player, source, BiomeType.Wetlands, target) &&
            player.Biomass.Contains(source) && player.GetCurrentBiomass() == 2 && target.CanBlockOnTurn(game.GetTurnCount),
            "A target outside the chosen entry biome should leave the dinosaur and Biomass unchanged.");
        Check(game.PlayBiomassCard(player, source, BiomeType.Tundra, target) &&
            !target.CanBlockOnTurn(game.GetTurnCount),
            "Biomass-row replay should trigger Intimidate against a valid target.");
    }

    private static void IntimidateRestrictionScopeSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = IntimidateDinosaur(50312);
        var target = IntimidateTarget(50313);
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            target.UntapCard() &&
            target.TapCard() &&
            board.ResolveIntimidate(source, target, 2) &&
            target.IsTapped() &&
            target.CanBlockOnTurn(4),
            "Intimidate should not alter unrelated target state or persist after its expiry.");
    }

    private static void IntimidateExistingRestrictionSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = IntimidateDinosaur(50314);
        var target = IntimidateTarget(50315);
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            target.ExtendCannotBlockUntilTurn(8) &&
            board.ResolveIntimidate(source, target, 3) &&
            !target.CanBlockOnTurn(8) && target.CanBlockOnTurn(9),
            "Intimidate should not shorten an existing longer blocking restriction.");
    }

    private static void IntimidateLeavingPlaySmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = IntimidateDinosaur(50316);
        var target = IntimidateTarget(50317);
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            board.ResolveIntimidate(source, target, 1) &&
            board.SendCardToTarpits(target) &&
            board.AddCardToBoard(targetPlayer, target, BiomeType.Tundra) &&
            target.CanBlockOnTurn(1),
            "Leaving and re-entering play should clear the Intimidate restriction.");

        Check(source.SendToTarpits() && target.CanBlockOnTurn(1),
            "Removing the Intimidate source should not damage or reapply the target's state.");
    }

    private static void IntimidateInteractionSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var source = IntimidateDinosaur(50318);
        var flyingTarget = IntimidateTarget(50319);
        Check(board.AddCardToBoard(sourcePlayer, source, BiomeType.Tundra) &&
            board.AddCardToBoard(targetPlayer, flyingTarget, BiomeType.Tundra) &&
            board.ResolveIntimidate(source, flyingTarget, 1) &&
            !flyingTarget.HasTrait(Traits.Flying) &&
            flyingTarget.CanBlockOnTurn(3),
            "Intimidate should add only its temporary blocking restriction and expire normally.");
    }
}
