using System.Text.Json;

public sealed class DeckListFileReader
{
    private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
    public DeckListFile LoadFromFile(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("The deck list file was not found.", filePath);
        }
        string json = File.ReadAllText(filePath);
        return LoadFromJson(json);
    }
    public DeckListFile LoadFromJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        DeckListFile? deckFile;
        try
        {
            deckFile = JsonSerializer.Deserialize<DeckListFile>(json, _jsonOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The deck list is not valid JSON.", exception);
        }
        if (deckFile == null)
        {
            throw new InvalidDataException("The deck list could not be deserialized.");
        }
        if (deckFile.FormatVersion != 1)
        {
            throw new InvalidDataException($"Unsupported deck list format version: {deckFile.FormatVersion}");
        }
        if (string.IsNullOrWhiteSpace(deckFile.Name))
        {
            throw new InvalidDataException("The deck list must have a name.");
        }
        if (deckFile.Cards == null)
        {
            throw new InvalidDataException("The deck list must have a cards array.");
        }
        HashSet<Guid> seenCardGuids = new HashSet<Guid>();
        foreach (DeckListFileEntry? entry in deckFile.Cards)
        {
            if (entry == null)
            {
                throw new InvalidDataException("The deck list contains a null card entry.");
            }
            if (entry.CardGuid == Guid.Empty)
            {
                throw new InvalidDataException("A deck list card entry has an empty card GUID.");
            }
            if (entry.Quantity <= 0)
            {
                throw new InvalidDataException($"Card {entry.CardGuid} must have a positive quantity.");
            }
            if (!seenCardGuids.Add(entry.CardGuid))
            {
                throw new InvalidDataException($"Card {entry.CardGuid} appears more than once in the deck list.");
            }
        }
        return deckFile;
    }
}
