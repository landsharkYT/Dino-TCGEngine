public sealed class FossilScourInstantEffect : InstantEffect, ICardChoicePendingEffect
{
    private PlayerState? _opponent;
    private IReadOnlyList<CardInstance>? _milledCards;
    private CardInstance? _chosenCard;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }

    public FossilScourInstantEffect(CardInstance instantCard, PlayerState controller) : base(instantCard, controller)
    {
    }
    protected override bool ResolveInstant(GameInstance game)
    {
        if (_milledCards == null)
        {
            _opponent = game.GetOpponent(Controller);
            if (_opponent == null || !_opponent.TryMillTopCardsToTarpits(4, out IReadOnlyList<CardInstance> milledCards))
            {
                return false;
            }

            _milledCards = milledCards;
            List<CardInstance> dinosaurs = milledCards.Where(card => card.GetCardType() == CardType.Dino).ToList();
            if (dinosaurs.Count == 0)
            {
                return true;
            }

            PendingChoice = new PendingCardChoice("Choose a dinosaur milled by Fossil Scour to exile, or choose none.", Controller, milledCards, dinosaurs, allowsNoSelection: true);
            return false;
        }

        if (!_choiceSubmitted)
        {
            return false;
        }
        if (_chosenCard == null)
        {
            return true;
        }
        if (_opponent == null || !_milledCards.Contains(_chosenCard) || !_opponent.Tarpits.Contains(_chosenCard) || !_chosenCard.IsInTarpits())
        {
            return true;
        }
        if (!_opponent.Tarpits.Remove(_chosenCard))
        {
            return false;
        }
        if (!_chosenCard.SendToExile())
        {
            _opponent.Tarpits.Push(_chosenCard);
            return false;
        }

        return _opponent.Exile.Push(_chosenCard);
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null)
        {
            return false;
        }
        if (selectedCard != null && !PendingChoice.SelectableCards.Contains(selectedCard))
        {
            return false;
        }

        _chosenCard = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
}
