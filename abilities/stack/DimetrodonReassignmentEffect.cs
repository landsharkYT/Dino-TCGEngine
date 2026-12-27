public sealed class DimetrodonReassignmentEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _dimetrodon;
    private CardInstance? _selectedTarget;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }
    public DimetrodonReassignmentEffect(CardInstance dimetrodon, PlayerState controller, IEnumerable<CardInstance> candidates) : base(dimetrodon, controller)
    {
        ArgumentNullException.ThrowIfNull(dimetrodon);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(candidates);

        _dimetrodon = dimetrodon;
        List<CardInstance> selectableTargets = candidates.Distinct().ToList();
        if (selectableTargets.Count == 0)
        {
            throw new ArgumentException("At least one reassignment target is required.", nameof(candidates));
        }
        PendingChoice = new PendingCardChoice("Choose a dinosaur for Dimetrodon to link to, or choose none.", controller, selectableTargets, selectableTargets, allowsNoSelection: true);
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null)
        {
            return false;
        }
        if (selectedCard == null && !PendingChoice.AllowsNoSelection)
        {
            return false;
        }
        if (selectedCard != null && !PendingChoice.SelectableCards.Contains(selectedCard))
        {
            return false;
        }
        _selectedTarget = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (!_choiceSubmitted)
        {
            return false;
        }
        if (_selectedTarget == null)
        {
            return true;
        }
        if (!game.Board.IsCardInPlay(_dimetrodon) || !game.Board.IsCardInPlay(_selectedTarget))
        {
            return true;
        }
        if (!game.Board.CanChooseDimetrodonTarget(_dimetrodon, _selectedTarget, _dimetrodon.GetCurrentBiome()))
        {
            return true;
        }
        game.Board.AssignDimetrodon(_dimetrodon, _selectedTarget);
        return true;
    }
}
