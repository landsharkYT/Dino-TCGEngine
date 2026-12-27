public sealed class GorgonopsKillEffect : PendingEffect, ICardChoicePendingEffect
{
    private CardInstance? _selectedCard;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }
    public GorgonopsKillEffect(CardInstance gorgonops, PlayerState controller, IEnumerable<CardInstance> eligibleCards) : base(gorgonops, controller)
    {
        ArgumentNullException.ThrowIfNull(gorgonops);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(eligibleCards);

        List<CardInstance> selectableCards = eligibleCards.Where(card => IsEligibleCard(controller, card)).Distinct().ToList();
        if (selectableCards.Count == 0)
        {
            throw new ArgumentException("Gorgonops needs at least one eligible Tarpits card.", nameof(eligibleCards));
        }
        PendingChoice = new PendingCardChoice("Choose a dinosaur card with printed Biomass Cost 2 or less from your Tarpits to return to your Hand, or choose none.", controller, selectableCards, selectableCards, allowsNoSelection: true);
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
        _selectedCard = selectedCard;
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
        if (_selectedCard == null)
        {
            return true;
        }
        if (!IsEligibleCard(Controller, _selectedCard))
        {
            return true;
        }
        CardInstance? removedCard = Controller.Tarpits.SearchAndRemove(card => card == _selectedCard);
        if (removedCard == null)
        {
            return true;
        }
        if (!removedCard.SendToHand())
        {
            Controller.Tarpits.Push(removedCard);
            return false;
        }
        if (!Controller.Hand.Push(removedCard))
        {
            removedCard.SendToTarpits();
            Controller.Tarpits.Push(removedCard);
            return false;
        }
        return true;
    }
    internal static bool IsEligibleCard(PlayerState controller, CardInstance? card)
    {
        if (card == null)
        {
            return false;
        }
        if (card.GetCardType() != CardType.Dino)
        {
            return false;
        }
        int printedCost = card.GetPrintedBiomassCost();
        return printedCost >= 0 && printedCost <= 2 && card.IsInTarpits() && controller.Tarpits.Contains(card);
    }
}
