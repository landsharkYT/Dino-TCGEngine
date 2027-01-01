using Xunit;

public sealed class DustBathTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    [InlineData(true, true, false)]
    public void DustBathRemovesOnePoisonOrEndsBleedingAtUpkeep(bool poisoned, bool bleeding, bool choosePoison)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState active, out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance dustBath = AdaptationAbilityTestFixtures.Attach(game, active, host, "dust-bath-effect");

        if (poisoned)
        {
            Assert.True(host.AddCounter(Counters.Poison.Name, 2));
        }
        if (bleeding)
        {
            Assert.True(host.AddCounter(Counters.Bleed.Name, 1));
        }

        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        if (poisoned && bleeding)
        {
            PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active));
            Assert.False(choice.AllowsNoSelection);
            Assert.Equal(new[] { host, dustBath }, choice.SelectableCards);
            Assert.False(game.SubmitPendingCardChoice(active, null));
            Assert.True(game.SubmitAgentAction(active, new AgentAction
            {
                Type = AgentActionKind.SubmitPendingCardChoice,
                SelectedCardInstanceId = (choosePoison ? host : dustBath).GetInstanceID()
            }));
        }

        Assert.Null(game.GetPendingCardChoice(active));
        Assert.False(game.HasPendingEffects());
        int poisonAmount = host.GetCurrentCounters().Where(counter => counter.Name == Counters.Poison.Name).Sum(counter => counter.Amount);
        Assert.Equal(poisoned ? (bleeding && !choosePoison ? 2 : 1) : 0, poisonAmount);
        Assert.Equal(poisoned && bleeding && choosePoison, host.HasCounter(Counters.Bleed.Name));
    }
}
