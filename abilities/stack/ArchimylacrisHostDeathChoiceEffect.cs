public sealed class ArchimylacrisHostDeathChoiceEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _adaptation;
    private readonly PlayerState _owner;
    private bool _choiceSubmitted;
    private bool _returnToHand;

    public PendingCardChoice? PendingChoice { get; private set; }
    public ArchimylacrisHostDeathChoiceEffect(CardInstance adaptation, PlayerState hostController, PlayerState owner) : base(adaptation, hostController)
    {
        _adaptation = adaptation;
        _owner = owner;
    }
    public override string GetDisplaySummary()
    {
        return "Choose whether Archimylacris returns to its owner's Hand.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (_adaptation.GetCurrentZoneName() != CardZones.PendingReturn)
        {
            return true;
        }

        if (!_choiceSubmitted)
        {
            PendingChoice = new PendingCardChoice("Choose Archimylacris to return it to its owner's Hand, or choose none to send it to the Tarpits.", Controller, new[] { _adaptation }, new[] { _adaptation }, allowsNoSelection: true);
            return false;
        }

        return game.Board.CompleteArchimylacrisReturn(_adaptation, _owner, _returnToHand);
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null || (selectedCard != null && selectedCard != _adaptation))
        {
            return false;
        }

        _returnToHand = selectedCard == _adaptation;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
}
