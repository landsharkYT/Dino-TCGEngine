using System.Text.Json;
using Xunit;

[Collection("Console output tests")]
public sealed class DynamicPlayerViewTests
{
    [Fact]
    public void DatabaseRulesTextSurvivesReaderFactoryInstanceAndPlayerView()
    {
        Guid definitionID = TestCardIDs.FromInt(730001);
        string rules = "When this dinosaur attacks, draw a card.";
        string json = JsonSerializer.Serialize(new
        {
            schemaVersion = 3,
            exportedAt = "2026-01-01T00:00:00Z",
            features = Array.Empty<object>(),
            speciesFamilies = new[] { new { name = "Tyrannosaurs" } },
            species = new[] { new { name = "Rules Test Species", speciesFamily = "Tyrannosaurs" } },
            cards = new[]
            {
                new
                {
                    id = definitionID,
                    slug = "rules-test-dinosaur",
                    name = "Rules Test Dinosaur",
                    biomassCost = 1,
                    cardType = "dinosaur",
                    rulesText = rules,
                    status = "active",
                    boosterPackNumbers = Array.Empty<int>(),
                    dinosaur = new
                    {
                        hp = 5, atk = 3, def = 2, size = 2,
                        species = "Rules Test Species"
                    },
                    features = Array.Empty<object>()
                }
            }
        });
        DatabaseCardDefinition definition = Assert.Single(
            new DatabaseCardReader().LoadFromJson(json));
        long instanceID = BeachedTestFixtures.NextInstanceId();
        CardInstance card = CardFactory.Create(definition, instanceID, definition.CardID);
        CliGame fixture = GameEngineCliHarness.CreateGame();
        Assert.True(fixture.Game.Board.AddCardToBoard(
            fixture.Active, card, BiomeType.Plains));

        string view = Render(fixture);

        Assert.Equal(rules, definition.RulesText);
        Assert.Equal(rules, card.GetRulesText());
        Assert.Contains($"ID {instanceID} | Rules Test Dinosaur | Plains", view);
        Assert.Contains($"    Rules: {rules}", view);
    }

    [Fact]
    public void TemporaryKeywordGrantAppearsOnlyWhileEffective()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance card = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        int turn = fixture.Game.GetTurnCount;
        Assert.True(card.AddTemporaryKeywordModifier(
            Keywords.Haste.Name, 2, turn,
            TemporaryStatModifierDuration.EndOfTurn, turn));

        Assert.Equal(2, card.GetKeywordLevel(Keywords.Haste.Name));
        Assert.DoesNotContain(card.GetPrintedKeywords(),
            keyword => keyword.Name == Keywords.Haste.Name);
        Assert.Contains($"      {Keywords.Haste.Name}: 2", Render(fixture));

        Assert.True(card.ExpireTemporaryKeywordModifiers(turn));
        Assert.Equal(0, card.GetKeywordLevel(Keywords.Haste.Name));
        Assert.DoesNotContain($"      {Keywords.Haste.Name}: 2", Render(fixture));
    }

    [Fact]
    public void SuppressedPrintedKeywordIsHiddenUntilSuppressionExpires()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance card = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains,
            keywords: new[] { Keywords.Haste });
        int turn = fixture.Game.GetTurnCount;
        Assert.Contains($"      {Keywords.Haste.Name}: 1", Render(fixture));

        Assert.True(card.AddTemporaryKeywordModifier(
            Keywords.Haste.Name, 0, turn,
            TemporaryStatModifierDuration.EndOfTurn, turn));

        Assert.Contains(card.GetPrintedKeywords(),
            keyword => keyword.Name == Keywords.Haste.Name);
        Assert.False(card.HasKeyword(Keywords.Haste.Name));
        Assert.DoesNotContain($"      {Keywords.Haste.Name}: 1", Render(fixture));

        Assert.True(card.ExpireTemporaryKeywordModifiers(turn));
        Assert.True(card.HasKeyword(Keywords.Haste.Name));
        Assert.Contains($"      {Keywords.Haste.Name}: 1", Render(fixture));
    }

    [Fact]
    public void AdaptationGrantedTraitAndKeywordAppearAndDisappearWithAttachment()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance host = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Tundra);
        CardInstance coat = Attach(fixture, host, "feathered-coat-effect");
        CardInstance alpha = Attach(fixture, host, "alpha-effect");

        Assert.True(host.HasTrait(Traits.Endotherm));
        Assert.True(host.HasKeyword(Keywords.Apex.Name));
        string attachedView = Render(fixture);
        Assert.Contains($"      {Traits.Endotherm}", attachedView);
        Assert.Contains($"      {Keywords.Apex.Name}: 1", attachedView);
        Assert.Contains($"ID {coat.GetInstanceID()} | {coat.GetCardName()}", attachedView);
        Assert.Contains($"ID {alpha.GetInstanceID()} | {alpha.GetCardName()}", attachedView);

        Assert.True(fixture.Game.Board.DestroyAttachedAdaptations(host));
        Assert.False(host.HasTrait(Traits.Endotherm));
        Assert.False(host.HasKeyword(Keywords.Apex.Name));
        string clearedView = Render(fixture);
        Assert.DoesNotContain($"      {Traits.Endotherm}", clearedView);
        Assert.DoesNotContain($"      {Keywords.Apex.Name}: 1", clearedView);
    }

    private static CardInstance Attach(CliGame fixture, CardInstance host, string key)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        CardInstance adaptation = new CardInstance(new EffectCardData(
            key, TestCardIDs.FromInt((int)id), 1, -1, CardType.Adaptation)
        {
            AbilityKeys = new[] { key }
        }, id);
        GameEngineCliHarness.InHand(fixture.Active, adaptation);
        Assert.True(fixture.Game.Board.AttachAdaptation(
            fixture.Active, host, adaptation));
        return adaptation;
    }

    private static string Render(CliGame fixture) =>
        new GameStatePrinter().RenderPlayerView(
            fixture.Game, fixture.Active, fixture.First, fixture.Second);
}
