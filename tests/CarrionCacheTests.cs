using Xunit;

public sealed class CarrionCacheTests
{
    [Fact]
    public void CarrionCacheRequiresACarnivoreAtAnnouncementAndResolution()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        CardInstance adaptation = AdaptationAbilityTestFixtures.CreateAdaptation(AdaptationAbilityTestFixtures.NextInstanceId(), "carrion-cache-effect");
        GameEngineCliHarness.InHand(active, adaptation);

        Assert.False(game.PlayAdaptation(active, adaptation, host));
        Assert.Contains(adaptation, active.Hand.GetCards());
        Assert.False(game.IsResponseWindowOpen());

        Assert.True(host.AddTrait(Traits.Carnivore));
        Assert.True(game.PlayAdaptation(active, adaptation, host));
        Assert.True(host.RemoveTrait(Traits.Carnivore));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.DoesNotContain(adaptation, host.GetAttachedCards());
        Assert.Contains(adaptation, active.Tarpits.GetCards());
    }
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void CarrionCacheExilesOnlyTheSelectedDinosaurStillInTarpits(bool select, bool removeSelected)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, traits: new[] { Traits.Carnivore });
        CardInstance opponentHost = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, traits: new[] { Traits.Carnivore });
        AdaptationAbilityTestFixtures.Attach(game, active, host, "carrion-cache-effect");
        AdaptationAbilityTestFixtures.Attach(game, opponent, opponentHost, "carrion-cache-effect");
        Assert.True(active.TryMillTopCardsToTarpits(2, out IReadOnlyList<CardInstance> milled));
        Assert.True(opponent.TryMillTopCardsToTarpits(1, out _));
        CardInstance otherAdaptation = AdaptationAbilityTestFixtures.CreateAdaptation(AdaptationAbilityTestFixtures.NextInstanceId());
        Assert.True(otherAdaptation.SendToTarpits());
        Assert.True(active.Tarpits.Push(otherAdaptation));
        int startingAttack = host.GetCurrentAttack();

        Assert.True(game.AdvancePhase());
        Assert.False(game.HasPendingEffects());
        Assert.True(game.AdvancePhase());
        Assert.False(game.HasPendingEffects());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.Single(game.GetPendingEffectViews());
        Assert.Equal(startingAttack, host.GetCurrentAttack());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active));
        Assert.True(choice.AllowsNoSelection);
        Assert.Equal(milled, choice.SelectableCards);
        Assert.Null(game.GetPendingCardChoice(opponent));
        Assert.False(game.SubmitPendingCardChoice(active, otherAdaptation));
        CardInstance selected = milled[1];
        if (removeSelected)
        {
            Assert.True(active.Tarpits.Remove(selected));
            Assert.True(selected.SendToHand());
            Assert.True(active.Hand.Push(selected));
        }

        Assert.True(game.SubmitPendingCardChoice(active, select ? selected : null));
        Assert.False(game.HasPendingEffects());

        bool gainedAttack = select && !removeSelected;
        Assert.Equal(startingAttack + (gainedAttack ? 2 : 0), host.GetCurrentAttack());
        Assert.Equal(gainedAttack ? new[] { selected } : Array.Empty<CardInstance>(), active.Exile.GetCards());
        Assert.Equal(!gainedAttack && !removeSelected, active.Tarpits.Contains(selected));
        Assert.Contains(milled[0], active.Tarpits.GetCards());
        Assert.Contains(otherAdaptation, active.Tarpits.GetCards());

        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.CommitProposedBlocks(opponent));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(startingAttack + (gainedAttack ? 2 : 0), host.GetCurrentAttack());
        Assert.True(game.AdvancePhase());
        Assert.Equal(startingAttack, host.GetCurrentAttack());
    }
}
