public sealed class CarrionCacheMainEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _host;
    private readonly CardInstance _adaptation;
    private CardInstance? _selectedCard;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }

    public CarrionCacheMainEffect(CardInstance adaptation, CardInstance host, PlayerState controller) : base(adaptation, controller)
    {
        _adaptation = adaptation;
        _host = host;
    }
    public override string GetDisplaySummary()
    {
        return "Carrion Cache: optionally exile a dinosaur from your Tarpits to give its host +2 ATK this turn.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!IsHostValid(game))
        {
            return true;
        }

        if (!_choiceSubmitted)
        {
            List<CardInstance> dinosaurs = Controller.Tarpits.GetCards()
                .Where(card => card.GetCardType() == CardType.Dino && card.IsInTarpits())
                .ToList();

            if (dinosaurs.Count == 0)
            {
                return true;
            }

            PendingChoice = new PendingCardChoice("Choose a dinosaur in your Tarpits to exile for +2 ATK, or choose none.", Controller, dinosaurs, dinosaurs, allowsNoSelection: true);
            return false;
        }

        if (_selectedCard == null || !Controller.Tarpits.Contains(_selectedCard) || !_selectedCard.IsInTarpits())
        {
            return true;
        }
        if (!Controller.Tarpits.Remove(_selectedCard))
        {
            return false;
        }
        if (!_selectedCard.SendToExile())
        {
            Controller.Tarpits.Push(_selectedCard);
            return false;
        }
        if (!Controller.Exile.Push(_selectedCard))
        {
            return false;
        }

        int turn = game.GetTurnCount;
        return _host.AddTemporaryStatModifier(TemporaryStat.Attack, 2, turn, TemporaryStatModifierDuration.EndOfTurn, turn);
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

        _selectedCard = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
    private bool IsHostValid(GameInstance game)
    {
        return game.Board.IsCardInPlay(_host) &&
               game.Board.GetController(_host) == Controller &&
               _host.GetAttachedCards().Contains(_adaptation) &&
               _adaptation.GetCurrentZoneName() == CardZones.Attached;
    }
}
