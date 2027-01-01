using Xunit;

public sealed class TailAutotomyTests
{
    [Fact]
    public void LethalCombatOffersOwnerAChoiceBeforeDamage()
    {
        var scenario = ReadyCombat(attackerAttack: 3, blockerHealth: 3);

        Assert.True(scenario.Game.ResolveCombat());

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(scenario.Game.GetPendingCardChoice(scenario.Defender));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(scenario.Tail, Assert.Single(choice.SelectableCards));
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.Equal(3, scenario.Blocker.GetCurrentHealth());

        Assert.False(scenario.Game.ResolveCombat());
        Assert.Equal(3, scenario.Blocker.GetCurrentHealth());

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Defender, scenario.Tail));

        Assert.Equal(1, scenario.Blocker.GetCurrentHealth());
        Assert.True(scenario.Game.Board.IsCardInPlay(scenario.Blocker));
        Assert.True(scenario.Defender.Tarpits.Contains(scenario.Tail));
        Assert.Empty(scenario.Blocker.GetAttachedCards());
        Assert.Null(scenario.Game.Board.GetController(scenario.Tail));
        Assert.Equal(GameInstance.CombatStep.None, scenario.Game.CombatState.Step);
    }
    [Fact]
    public void DecliningTailAutotomyAllowsTheLethalDamage()
    {
        var scenario = ReadyCombat(attackerAttack: 3, blockerHealth: 3);

        Assert.True(scenario.Game.ResolveCombat());
        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Defender, null));

        Assert.True(scenario.Defender.Tarpits.Contains(scenario.Blocker));
        Assert.Equal(GameInstance.CombatStep.None, scenario.Game.CombatState.Step);
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Defender));
    }
    [Fact]
    public void AgentCanSeeAndSubmitTheChoiceWithoutResponsePriority()
    {
        var scenario = ReadyCombat(attackerAttack: 3, blockerHealth: 3);

        Assert.True(scenario.Game.ResolveCombat());

        AgentObservation observation = scenario.Game.GetAgentObservationFor(scenario.Defender, AgentDecisionKind.PendingCardChoice);
        Assert.False(observation.ResponseWindowOpen);
        Assert.NotNull(observation.PendingCardChoice);
        Assert.Equal(scenario.Tail.GetInstanceID(), Assert.Single(observation.PendingCardChoice.Cards).InstanceId);

        AgentAction action = new AgentAction
        {
            Type = AgentActionKind.SubmitPendingCardChoice,
            SelectedCardInstanceId = scenario.Tail.GetInstanceID()
        };
        Assert.True(scenario.Game.SubmitAgentAction(scenario.Defender, action));

        Assert.Equal(1, scenario.Blocker.GetCurrentHealth());
    }
    [Fact]
    public void DoubleStrikeWithStampedeCanKillOnSecondHitAfterTailSavesFirstHit()
    {
        var scenario = ReadyCombat(attackerAttack: 4, blockerHealth: 2, doubleStrikeWithStampede: true);

        Assert.True(scenario.Game.ResolveCombat());
        Assert.Equal(2, scenario.Blocker.GetCurrentHealth());

        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Defender, scenario.Tail));

        Assert.True(scenario.Defender.Tarpits.Contains(scenario.Tail));
        Assert.True(scenario.Defender.Tarpits.Contains(scenario.Blocker));
        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Defender));
        Assert.Equal(GameInstance.CombatStep.None, scenario.Game.CombatState.Step);
    }
    private static (GameInstance Game, PlayerState Active, PlayerState Defender, CardInstance Blocker, CardInstance Tail) ReadyCombat(int attackerAttack, int blockerHealth, bool doubleStrikeWithStampede = false)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, maxHealth: 5, attack: attackerAttack, defense: 0, keywords: new[] { Keywords.Haste });

        if (doubleStrikeWithStampede)
        {
            Assert.True(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1));
            Assert.True(attacker.AddKeyword(Keywords.Stampede.Name, 1));
        }

        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, BiomeType.Plains, maxHealth: blockerHealth, attack: 0, defense: 0);
        CardInstance tail = AdaptationAbilityTestFixtures.Attach(game, defender, blocker, "tail-autotomy-effect");

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);

        return (game, active, defender, blocker, tail);
    }
}
