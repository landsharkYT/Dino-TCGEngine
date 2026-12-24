public sealed class PendingCardChoice
{
    public string Prompt { get; }
    public PlayerState Controller { get; }
    public IReadOnlyList<CardInstance> VisibleCards { get; }
    public IReadOnlyList<CardInstance> SelectableCards { get; }
    public bool AllowsNoSelection { get; }

    public PendingCardChoice(string prompt, PlayerState controller, IEnumerable<CardInstance> visibleCards, IEnumerable<CardInstance> selectableCards, bool allowsNoSelection)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(visibleCards);
        ArgumentNullException.ThrowIfNull(selectableCards);
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("A choice prompt is required.", nameof(prompt));
        }
        Prompt = prompt;
        Controller = controller;
        VisibleCards = visibleCards.ToList().AsReadOnly();
        SelectableCards = selectableCards.ToList().AsReadOnly();
        AllowsNoSelection = allowsNoSelection;
    }
}

public interface ICardChoicePendingEffect
{
    PendingCardChoice? PendingChoice { get; }
    bool SubmitCardChoice(CardInstance? selectedCard);
}