public sealed class BeachedUpkeepOrderEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly List<CardInstance> _remainingDinosaurs;
    private readonly List<CardInstance> _resolutionOrder = new List<CardInstance>();

    public PendingCardChoice? PendingChoice { get; private set; }
    public BeachedUpkeepOrderEffect(IEnumerable<CardInstance> dinosaurs, PlayerState controller) : base(null, controller)
    {
        ArgumentNullException.ThrowIfNull(dinosaurs);
        ArgumentNullException.ThrowIfNull(controller);
        _remainingDinosaurs = dinosaurs.Distinct().ToList();
        if (_remainingDinosaurs.Count == 0)
        {
            throw new ArgumentException(
                "At least one Beached dinosaur is required.",
                nameof(dinosaurs));
        }
        PendingChoice = CreatePendingChoice();
    }

    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null || selectedCard == null)
        {
            return false;
        }
        if (!PendingChoice.SelectableCards.Contains(selectedCard))
        {
            return false;
        }
        _remainingDinosaurs.Remove(selectedCard);
        _resolutionOrder.Add(selectedCard);
        PendingChoice = null;
        return true;
    }

    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (PendingChoice != null)
        {
            return false;
        }
        if (_remainingDinosaurs.Count > 0)
        {
            PendingChoice = CreatePendingChoice();
            return false;
        }
        // Effects resolve LIFO, so enqueue them in reverse of the chosen order.
        for (int index = _resolutionOrder.Count - 1; index >= 0; index--)
        {
            BeachedUpkeepEffect trigger = new BeachedUpkeepEffect(_resolutionOrder[index], Controller);
            if (!game.AddPendingEffect(trigger, Controller))
            {
                return false;
            }
        }
        return true;
    }

    private PendingCardChoice CreatePendingChoice()
    {
        return new PendingCardChoice("Choose which Beached dinosaur's Upkeep trigger resolves next.", Controller, _remainingDinosaurs, _remainingDinosaurs, allowsNoSelection: false);
    }
}