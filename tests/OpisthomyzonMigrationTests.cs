using Xunit;

public sealed class OpisthomyzonMigrationTests
{
    [Theory]
    [InlineData(true, BiomeType.Wetlands)]
    [InlineData(false, BiomeType.Plains)]
    public void FollowingTheHostIsOptionalAndFree(bool follow, BiomeType expectedBiome)
    {
        Scenario scenario = StartWithSymbiosisHost();
        MigrateHostToWetlands(scenario);

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(scenario.Opisthomyzon, Assert.Single(choice.SelectableCards));
        Assert.False(scenario.Game.SubmitPendingCardChoice(scenario.Active, scenario.Host));
        Assert.Equal(BiomeType.Plains, scenario.Opisthomyzon.GetCurrentBiome());

        CardInstance? selection = null;
        if (follow)
        {
            selection = scenario.Opisthomyzon;
        }
        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Active, selection));

        Assert.Equal(expectedBiome, scenario.Opisthomyzon.GetCurrentBiome());
        Assert.Equal(0, scenario.Active.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStaleChoiceDoesNotMoveOpisthomyzon(bool hostLeavesPlay)
    {
        Scenario scenario = StartWithSymbiosisHost();
        MigrateHostToWetlands(scenario);
        Assert.NotNull(scenario.Game.GetPendingCardChoice(scenario.Active));

        if (hostLeavesPlay)
        {
            Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Host));
        }
        else
        {
            Assert.True(scenario.Game.Board.MigrateCardByEffect(scenario.Host, BiomeType.Tundra));
        }
        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Active, scenario.Opisthomyzon));

        Assert.Equal(BiomeType.Plains, scenario.Opisthomyzon.GetCurrentBiome());
        Assert.Equal(0, scenario.Active.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
    }
    [Fact]
    public void TheHostMovingOutsideWetlandsOffersNoChoice()
    {
        Scenario scenario = StartWithSymbiosisHost();
        Assert.True(scenario.Active.AddBiomass(1));
        Assert.True(scenario.Game.MigrateCard(scenario.Active, scenario.Host, BiomeType.Scorched_Earth));

        Assert.Null(scenario.Game.GetPendingCardChoice(scenario.Active));
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
        Assert.Equal(BiomeType.Plains, scenario.Opisthomyzon.GetCurrentBiome());
    }
    [Fact]
    public void FollowingTheHostInvalidatesTheDimetrodonLinkAndQueuesAReplacement()
    {
        Scenario scenario = StartWithSymbiosisHost();
        CardInstance dimetrodon = MappedDinosaur("Dimetrodon", 2, new List<KeywordType>(), "dimetrodon-effect");
        CardInstance replacement = BeachedTestFixtures.PutDinosaurInPlay(scenario.Game.Board, scenario.Active, BiomeType.Plains);
        Assert.True(dimetrodon.SendToHand());
        Assert.True(scenario.Active.Hand.Push(dimetrodon));
        Assert.True(scenario.Game.PlayCard(scenario.Active, dimetrodon, BiomeType.Plains, scenario.Opisthomyzon));
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
        Assert.True(scenario.Opisthomyzon.HasTrait(Traits.Ectotherm));

        MigrateHostToWetlands(scenario);
        Assert.True(scenario.Opisthomyzon.HasTrait(Traits.Ectotherm));
        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Active, scenario.Opisthomyzon));

        Assert.Equal(BiomeType.Wetlands, scenario.Opisthomyzon.GetCurrentBiome());
        Assert.False(scenario.Opisthomyzon.HasTrait(Traits.Ectotherm));
        PendingCardChoice reassignment = Assert.IsType<PendingCardChoice>(scenario.Game.GetPendingCardChoice(scenario.Active));
        Assert.Same(replacement, Assert.Single(reassignment.SelectableCards));
        Assert.True(scenario.Game.SubmitPendingCardChoice(scenario.Active, replacement));
        Assert.True(replacement.HasTrait(Traits.Ectotherm));
        Assert.Equal(0, scenario.Active.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
    }
    private static Scenario StartWithSymbiosisHost()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        long waterspoutID = BeachedTestFixtures.NextInstanceId();
        EffectCardData waterspoutData = new EffectCardData("Waterspout", TestCardIDs.FromInt((int)waterspoutID), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { BuiltInPhenomenonEffectRegistry.WaterspoutAbilityKey }
        };
        Assert.True(game.Board.AddPhenomenonToBoard(active, new CardInstance(waterspoutData, waterspoutID)));

        CardInstance host = MappedDinosaur("Symbiosis host", 3, new List<KeywordType>());
        CardInstance opisthomyzon = MappedDinosaur("Opisthomyzon", 2, new List<KeywordType> { Keywords.Symbiosis }, "opisthomyzon-effect");
        Assert.True(opisthomyzon.AddTrait(Traits.Aquatic));
        Assert.True(game.Board.AddCardToBoard(active, host, BiomeType.Plains, game.GetTurnCount));
        Assert.True(opisthomyzon.SendToHand());
        Assert.True(active.Hand.Push(opisthomyzon));
        Assert.True(game.PlayCard(active, opisthomyzon, BiomeType.Plains, host));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Same(host, game.Board.GetSymbiosisHost(opisthomyzon));
        Assert.True(opisthomyzon.HasKeyword(Keywords.Amphibious.Name));
        Assert.False(game.Board.IsBeached(opisthomyzon));
        return new Scenario(game, active, host, opisthomyzon);
    }
    private static void MigrateHostToWetlands(Scenario scenario)
    {
        Assert.True(scenario.Active.AddBiomass(1));
        Assert.True(scenario.Game.MigrateCard(scenario.Active, scenario.Host, BiomeType.Wetlands));
        Assert.Equal(0, scenario.Active.GetCurrentBiomass());
    }
    private static CardInstance MappedDinosaur(string name, int size, List<KeywordType> keywords, params string[] abilityKeys)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData(name, TestCardIDs.FromInt((int)id), 0, 5, 3, 2, size, 0, "test-species", (int)TribeType.Tyrannosaurs, new List<string>(), keywords)
        {
            AbilityKeys = abilityKeys
        };
        return new CardInstance(data, id);
    }

    private sealed record Scenario(GameInstance Game, PlayerState Active, CardInstance Host, CardInstance Opisthomyzon);
}
