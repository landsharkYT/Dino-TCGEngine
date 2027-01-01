public sealed class DustBathUpkeepEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _adaptation;
    private readonly CardInstance _host;
    private CardInstance? _selection;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }

    public DustBathUpkeepEffect(CardInstance adaptation, CardInstance host, PlayerState controller) : base(adaptation, controller)
    {
        _adaptation = adaptation;
        _host = host;
    }
    public override string GetDisplaySummary()
    {
        return "Dust Bath: remove one Poison Counter or end Bleeding on its host.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!IsAttachedToControlledHost(game))
        {
            return true;
        }

        if (!_choiceSubmitted)
        {
            bool hasPoison = _host.HasCounter(Counters.Poison.Name);
            bool isBleeding = _host.HasCounter(Counters.Bleed.Name);

            if (!hasPoison && !isBleeding)
            {
                return true;
            }
            if (hasPoison && !isBleeding)
            {
                return _host.RemoveCounter(Counters.Poison.Name, 1);
            }
            if (isBleeding && !hasPoison)
            {
                return _host.RemoveCounter(Counters.Bleed);
            }

            PendingChoice = new PendingCardChoice("Dust Bath: choose the host to remove one Poison Counter, or choose Dust Bath to end Bleeding.", Controller, new[] { _host, _adaptation }, new[] { _host, _adaptation }, allowsNoSelection: false);
            return false;
        }

        if (_selection == _host)
        {
            return !_host.HasCounter(Counters.Poison.Name) || _host.RemoveCounter(Counters.Poison.Name, 1);
        }
        if (_selection == _adaptation)
        {
            return !_host.HasCounter(Counters.Bleed.Name) || _host.RemoveCounter(Counters.Bleed);
        }

        return false;
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null || selectedCard == null || !PendingChoice.SelectableCards.Contains(selectedCard))
        {
            return false;
        }

        _selection = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
    private bool IsAttachedToControlledHost(GameInstance game)
    {
        return game.Board.IsCardInPlay(_host) &&
               game.Board.GetController(_host) == Controller &&
               _adaptation.GetCurrentZoneName() == CardZones.Attached &&
               _host.GetAttachedCards().Contains(_adaptation);
    }
}
