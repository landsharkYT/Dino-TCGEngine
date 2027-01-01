public sealed class PendingBiomeChoice
{
    public string Prompt { get; }
    public PlayerState Controller { get; }
    public IReadOnlyList<BiomeType> SelectableBiomes { get; }
    public bool AllowsNoSelection { get; }

    public PendingBiomeChoice(string prompt, PlayerState controller, IEnumerable<BiomeType> selectableBiomes, bool allowsNoSelection)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(selectableBiomes);

        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("A choice prompt is required.", nameof(prompt));
        }

        Prompt = prompt;
        Controller = controller;
        SelectableBiomes = selectableBiomes.ToList().AsReadOnly();
        AllowsNoSelection = allowsNoSelection;
    }
}

public interface IBiomeChoicePendingEffect
{
    PendingBiomeChoice? PendingBiomeChoice { get; }
    bool SubmitBiomeChoice(BiomeType? destination);
}
