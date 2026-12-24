using System.Text.Json;
using Xunit;

public sealed class CardAbilityMappingReaderTests
{
    private static readonly Guid CardID = TestCardIDs.FromInt(62101);

    private static T WithMappingFile<T>(string json, Func<string, T> action)
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            $"dino-tcg-ability-mappings-{Guid.NewGuid():N}.json");

        try
        {
            File.WriteAllText(path, json);
            return action(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ValidMappingFileLoads()
    {
        var reader = new CardAbilityMappingReader();

        var mappings = WithMappingFile(
            $"{{\"{CardID}\":[\"repair\",\"runner\"]}}",
            reader.LoadFromFile);

        Assert.Single(mappings);
        Assert.Equal(CardID, mappings[0].CardID);
        Assert.Equal(new[] { "repair", "runner" }, mappings[0].AbilityKeys);
    }

    [Fact]
    public void MissingMappingFileIsRejected()
    {
        var reader = new CardAbilityMappingReader();
        string path = Path.Combine(
            Path.GetTempPath(),
            $"missing-dino-tcg-ability-mappings-{Guid.NewGuid():N}.json");

        Assert.Throws<FileNotFoundException>(() => reader.LoadFromFile(path));
    }

    [Fact]
    public void InvalidJsonIsRejected()
    {
        var reader = new CardAbilityMappingReader();

        Assert.ThrowsAny<JsonException>(() => WithMappingFile(
            "{ invalid json",
            reader.LoadFromFile));
    }

    [Fact]
    public void RootArrayIsRejected()
    {
        var reader = new CardAbilityMappingReader();

        Assert.Throws<InvalidDataException>(() => WithMappingFile(
            "[]",
            reader.LoadFromFile));
    }

    [Fact]
    public void InvalidGuidIsRejected()
    {
        var reader = new CardAbilityMappingReader();

        Assert.Throws<InvalidDataException>(() => WithMappingFile(
            "{\"not-a-guid\":[\"repair\"]}",
            reader.LoadFromFile));
    }

    [Fact]
    public void EmptyAbilityArrayIsRejected()
    {
        var reader = new CardAbilityMappingReader();

        Assert.Throws<InvalidDataException>(() => WithMappingFile(
            $"{{\"{CardID}\":[]}}",
            reader.LoadFromFile));
    }

    [Fact]
    public void BlankAbilityKeyIsRejected()
    {
        var reader = new CardAbilityMappingReader();

        Assert.Throws<InvalidDataException>(() => WithMappingFile(
            $"{{\"{CardID}\":[\"   \"]}}",
            reader.LoadFromFile));
    }

    [Fact]
    public void DuplicateAbilityKeyIsRejectedCaseInsensitively()
    {
        var reader = new CardAbilityMappingReader();

        Assert.Throws<InvalidDataException>(() => WithMappingFile(
            $"{{\"{CardID}\":[\"repair\",\"REPAIR\"]}}",
            reader.LoadFromFile));
    }

    [Fact]
    public void DuplicateGuidEntriesAreRejected()
    {
        var reader = new CardAbilityMappingReader();

        Assert.Throws<InvalidDataException>(() => WithMappingFile(
            $"{{\"{CardID}\":[\"repair\"],\"{CardID}\":[\"runner\"]}}",
            reader.LoadFromFile));
    }
}
