using System.Text.Json;
using System.Threading;

public sealed record SavedDeck(string FilePath, string Name, int CardCount);

public sealed record DeckSaveResult(bool Saved, string? FilePath, string? DuplicatePath, IReadOnlyList<string> Errors);

public sealed class DeckLibrary
{
    private readonly string _directory;
    private readonly DeckListFileReader _reader = new DeckListFileReader();

    public DeckLibrary(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = Path.GetFullPath(directory);
    }
    public IReadOnlyList<SavedDeck> ListDecks()
    {
        List<SavedDeck> decks = new List<SavedDeck>();
        foreach (string path in GetDeckPaths())
        {
            DeckListFile file = _reader.LoadFromFile(path);
            decks.Add(new SavedDeck(path, file.Name, file.ToDeckList().GetTotalCards()));
        }
        return decks;
    }
    public string? FindDuplicate(DeckList candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        foreach (string path in GetDeckPaths())
        {
            DeckListFile file = _reader.LoadFromFile(path);
            if (DeckIdentity.HaveSameCards(candidate, file.ToDeckList()))
            {
                return path;
            }
        }
        return null;
    }
    public DeckSaveResult SaveDeck(DeckListFile draft, CardCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(catalog);
        DeckList deck = draft.ToDeckList();
        DeckValidationResult validation = DeckValidation.Validate(deck, catalog);
        if (!validation.IsValid)
        {
            return new DeckSaveResult(false, null, null, validation.Errors);
        }
        DeckListFile canonical = draft with { Cards = draft.Cards.OrderBy(card => card.CardGuid).ToList() };
        JsonSerializerOptions options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        string json = JsonSerializer.Serialize(canonical, options);
        _reader.LoadFromJson(json);
        // The lock covers both the duplicate check and the final write.
        using FileStream saveLock = AcquireSaveLock();
        string? duplicatePath = FindDuplicate(deck);
        if (duplicatePath != null)
        {
            return new DeckSaveResult(false, null, duplicatePath, Array.Empty<string>());
        }
        string temporaryPath = Path.Combine(_directory, $".{Guid.NewGuid():N}.tmp");
        string savedPath = Path.Combine(_directory, $"{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, savedPath);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
        return new DeckSaveResult(true, savedPath, null, Array.Empty<string>());
    }
    private FileStream AcquireSaveLock()
    {
        if (!Directory.Exists(_directory))
        {
            throw new DirectoryNotFoundException($"Deck library does not exist: {_directory}");
        }
        string lockPath = Path.Combine(_directory, ".library.lock");
        for (int attempt = 0; attempt < 50; attempt++)
        {
            try
            {
                return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException)
            {
                if (attempt == 49)
                {
                    throw;
                }
                Thread.Sleep(100);
            }
        }
        throw new InvalidOperationException("Could not acquire the deck library lock.");
    }
    private IReadOnlyList<string> GetDeckPaths()
    {
        if (!Directory.Exists(_directory))
        {
            throw new DirectoryNotFoundException($"Deck library does not exist: {_directory}");
        }
        return Directory.GetFiles(_directory, "*.json", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();
    }
}
