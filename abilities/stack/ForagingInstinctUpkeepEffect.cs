public sealed class ForagingInstinctUpkeepEffect : PendingEffect, ICardChoicePendingEffect
{
    private CardInstance? _topCard;
    private bool _choiceSubmitted;
    private bool _putOnBottom;

    public PendingCardChoice? PendingChoice { get; private set; }

    public ForagingInstinctUpkeepEffect(CardInstance adaptation, CardInstance host, PlayerState controller) : base(adaptation, controller)
    {
        ArgumentNullException.ThrowIfNull(adaptation);
        ArgumentNullException.ThrowIfNull(host);
    }
    public override bool Resolve(GameInstance game)
    {
        if (_topCard == null && !_choiceSubmitted)
        {
            if (Controller.Deck.Size() == 0)
            {
                return true;
            }

            _topCard = Controller.Deck.Peek();
            PendingChoice = new PendingCardChoice("Put the top card of your deck on the bottom, or choose none.", Controller, new[] { _topCard }, new[] { _topCard }, allowsNoSelection: true);
            return false;
        }

        if (!_choiceSubmitted)
        {
            return false;
        }
        if (!_putOnBottom)
        {
            return true;
        }
        if (_topCard == null || Controller.Deck.Size() == 0 || Controller.Deck.Peek() != _topCard)
        {
            return true;
        }

        CardInstance movedCard = Controller.Deck.Pop();
        return Controller.Deck.PushToBottom(movedCard);
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null || _topCard == null)
        {
            return false;
        }
        if (Controller.Deck.Size() == 0 || Controller.Deck.Peek() != _topCard)
        {
            return false;
        }
        if (selectedCard != null && selectedCard != _topCard)
        {
            return false;
        }

        _putOnBottom = selectedCard == _topCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
}
