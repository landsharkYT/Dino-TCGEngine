using System.Text.Json;
using Xunit;

public sealed class DeckListFileReaderTests
{
    private static readonly Guid FirstCard = TestCardIDs.FromInt(501001);
    private static readonly Guid SecondCard = TestCardIDs.FromInt(501002);

    [Fact]
    public void ValidJsonLoadsNameVersionAndGuidQuantities()
    {
        string json = JsonSerializer.Serialize(new
        {
            formatVersion = 1,
            name = "Wetlands",
            cards = new[]
            {
                new { cardGuid = FirstCard, quantity = 4 },
                new { cardGuid = SecondCard, quantity = 2 }
            }
        });

        DeckListFile file = new DeckListFileReader().LoadFromJson(json);
        DeckList list = file.ToDeckList();

        Assert.Equal(1, file.FormatVersion);
        Assert.Equal("Wetlands", file.Name);
        Assert.Equal(2, file.Cards.Count);
        Assert.Equal(4, list.GetQuantity(FirstCard));
        Assert.Equal(2, list.GetQuantity(SecondCard));
        Assert.Equal(6, list.GetTotalCards());
    }

    [Fact]
    public void ReaderLoadsValidFileAndRejectsMissingFile()
    {
        string path = Path.Combine(Path.GetTempPath(),
            $"dino-deck-reader-{Guid.NewGuid():N}.json");
        string missing = path + ".missing";
        File.WriteAllText(path, ValidJson());
        try
        {
            Assert.Equal("Wetlands", new DeckListFileReader().LoadFromFile(path).Name);
            Assert.Throws<FileNotFoundException>(() =>
                new DeckListFileReader().LoadFromFile(missing));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("{not-json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"formatVersion\":2,\"name\":\"Wetlands\",\"cards\":[]}")]
    [InlineData("{\"formatVersion\":1,\"name\":\"  \",\"cards\":[]}")]
    [InlineData("{\"formatVersion\":1,\"name\":\"Wetlands\",\"cards\":null}")]
    [InlineData("{\"formatVersion\":1,\"name\":\"Wetlands\",\"cards\":[null]}")]
    public void InvalidShapeOrMissingFieldsAreRejected(string json)
    {
        Assert.Throws<InvalidDataException>(() =>
            new DeckListFileReader().LoadFromJson(json));
    }

    [Fact]
    public void MissingCardsPropertyIsRejected()
    {
        const string json = "{\"formatVersion\":1,\"name\":\"Wetlands\"}";

        Assert.Throws<InvalidDataException>(() =>
            new DeckListFileReader().LoadFromJson(json));
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000", 1)]
    [InlineData("00000000-0000-0000-0000-000000501001", 0)]
    [InlineData("00000000-0000-0000-0000-000000501001", -1)]
    public void EmptyGuidAndNonpositiveQuantitiesAreRejected(string guid, int quantity)
    {
        string json = $"{{\"formatVersion\":1,\"name\":\"Wetlands\",\"cards\":[{{\"cardGuid\":\"{guid}\",\"quantity\":{quantity}}}]}}";

        Assert.Throws<InvalidDataException>(() =>
            new DeckListFileReader().LoadFromJson(json));
    }

    [Fact]
    public void DuplicateGuidEntriesAreRejectedBeforeDeckListCombinesThem()
    {
        string json = JsonSerializer.Serialize(new
        {
            formatVersion = 1,
            name = "Wetlands",
            cards = new[]
            {
                new { cardGuid = FirstCard, quantity = 2 },
                new { cardGuid = FirstCard, quantity = 2 }
            }
        });

        Assert.Throws<InvalidDataException>(() =>
            new DeckListFileReader().LoadFromJson(json));
    }

    [Fact]
    public void MalformedGuidIsRejectedDuringDeserialization()
    {
        string json = "{\"formatVersion\":1,\"name\":\"Wetlands\",\"cards\":[{\"cardGuid\":\"nope\",\"quantity\":1}]}";

        Assert.Throws<InvalidDataException>(() =>
            new DeckListFileReader().LoadFromJson(json));
    }

    private static string ValidJson() => JsonSerializer.Serialize(new
    {
        formatVersion = 1,
        name = "Wetlands",
        cards = new[] { new { cardGuid = FirstCard, quantity = 4 } }
    });
}
