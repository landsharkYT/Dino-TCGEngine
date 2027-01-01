using Xunit;

public sealed class EscapeReflexTests
{
    [Fact]
    public void BlockerMayMoveAfterCombatWithoutRepeatingTheTrigger()
    {
        var scenario = ReadyCombat(block: true);
        GameInstance game = scenario.Game;

        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Combat, game.GetCurrentPhase);
        Assert.Single(game.GetPendingEffectViews());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        PendingBiomeChoice choice = Assert.IsType<PendingBiomeChoice>(game.GetPendingBiomeChoice(scenario.Defender));
        Assert.Contains(BiomeType.Wetlands, choice.SelectableBiomes);
        Assert.Null(game.GetPendingBiomeChoice(scenario.Active));
        Assert.False(game.AdvancePhase());
        Assert.False(game.PassPriority(scenario.Defender));

        Assert.True(game.SubmitPendingBiomeChoice(scenario.Defender, BiomeType.Wetlands));
        Assert.Equal(BiomeType.Wetlands, scenario.Blocker.GetCurrentBiome());
        Assert.False(game.HasPendingEffects());

        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.End, game.GetCurrentPhase);
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void OwnerMayDeclineAndBlockerStaysPut()
    {
        var scenario = ReadyCombat(block: true);
        GameInstance game = scenario.Game;

        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(game.SubmitPendingBiomeChoice(scenario.Defender, null));
        Assert.Equal(BiomeType.Plains, scenario.Blocker.GetCurrentBiome());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.End, game.GetCurrentPhase);
    }
    [Fact]
    public void WrongPlayerAndIllegalDestinationCannotConsumeChoice()
    {
        var scenario = ReadyCombat(block: true);
        GameInstance game = scenario.Game;

        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.False(game.SubmitPendingBiomeChoice(scenario.Active, BiomeType.Wetlands));
        Assert.False(game.SubmitPendingBiomeChoice(scenario.Defender, BiomeType.Tundra));

        AgentObservation ownerView = game.GetAgentObservationFor(scenario.Defender, AgentDecisionKind.PendingBiomeChoice);
        AgentObservation opponentView = game.GetAgentObservationFor(scenario.Active, AgentDecisionKind.ResponsePriority);

        Assert.NotNull(ownerView.PendingBiomeChoice);
        Assert.Null(opponentView.PendingBiomeChoice);
        Assert.Equal(BiomeType.Plains, scenario.Blocker.GetCurrentBiome());

        AgentAction action = new AgentAction
        {
            Type = AgentActionKind.SubmitPendingBiomeChoice,
            Biome = BiomeType.Wetlands
        };
        Assert.True(game.SubmitAgentAction(scenario.Defender, action));
        Assert.Equal(BiomeType.Wetlands, scenario.Blocker.GetCurrentBiome());
    }
    [Fact]
    public void AttachedAdaptationDoesNotTriggerIfHostNeverBlocked()
    {
        var scenario = ReadyCombat(block: false);
        GameInstance game = scenario.Game;

        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.End, game.GetCurrentPhase);
        Assert.False(game.HasPendingEffects());
        Assert.Equal(BiomeType.Plains, scenario.Blocker.GetCurrentBiome());
    }
    [Fact]
    public void HostLeavingPlayBeforeResolutionProducesNoChoice()
    {
        var scenario = ReadyCombat(block: true);
        GameInstance game = scenario.Game;

        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.Board.SendCardToTarpits(scenario.Blocker));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Null(game.GetPendingBiomeChoice(scenario.Defender));
        Assert.False(game.HasPendingEffects());
        Assert.True(scenario.Defender.Tarpits.Contains(scenario.Blocker));
    }
    private static (GameInstance Game, PlayerState Active, PlayerState Defender, CardInstance Blocker) ReadyCombat(bool block)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, attack: 1, defense: 0, keywords: new[] { Keywords.Haste });
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, BiomeType.Plains, maxHealth: 8, attack: 0, defense: 0);

        AdaptationAbilityTestFixtures.Attach(game, defender, blocker, "escape-reflex-effect");

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        if (block)
        {
            Assert.True(game.ProposeBlock(defender, attacker, blocker));
        }

        Assert.True(game.CommitProposedBlocks(defender));
        GameTestSetup.CloseEmptyResponseWindow(game);

        return (game, active, defender, blocker);
    }
}
