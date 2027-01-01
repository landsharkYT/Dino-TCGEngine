public sealed class BreakawayScalesGrapplerEffect : PendingEffect, ICardChoicePendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _grappler;
    private readonly int _currentTurn;
    private CardInstance? _selectedScales;
    private bool _choiceSubmitted;

    public CardInstance Target { get; }
    public PendingCardChoice? PendingChoice { get; private set; }

    public BreakawayScalesGrapplerEffect(CardInstance grappler, CardInstance target, PlayerState targetController, int currentTurn) : base(grappler, targetController)
    {
        _grappler = grappler;
        Target = target;
        _currentTurn = currentTurn;
    }
    public override string GetDisplaySummary()
    {
        return "Choose whether to sacrifice Breakaway Scales to prevent this Grappler effect.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!game.Board.CanGrapple(_grappler, Target))
        {
            return true;
        }

        if (!_choiceSubmitted)
        {
            List<CardInstance> scales = GetEligibleScales(game);
            if (scales.Count == 0)
            {
                return game.Board.ResolveGrappler(_grappler, Target, _currentTurn);
            }

            PendingChoice = new PendingCardChoice("Choose Breakaway Scales to sacrifice, or choose none to allow Grappler.", Controller, scales, scales, allowsNoSelection: true);
            return false;
        }

        if (_selectedScales != null &&
            GetEligibleScales(game).Contains(_selectedScales) &&
            game.Board.SacrificeAttachedAdaptation(Target, _selectedScales))
        {
            return true;
        }

        return game.Board.ResolveGrappler(_grappler, Target, _currentTurn);
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null || (selectedCard != null && !PendingChoice.SelectableCards.Contains(selectedCard)))
        {
            return false;
        }

        _selectedScales = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
    private List<CardInstance> GetEligibleScales(GameInstance game)
    {
        List<CardInstance> scales = new();
        if (game.Board.GetController(Target) != Controller)
        {
            return scales;
        }

        foreach (CardInstance adaptation in Target.GetAttachedCards())
        {
            if (adaptation.GetCardType() == CardType.Adaptation &&
                adaptation.GetCurrentZoneName() == CardZones.Attached &&
                game.Board.GetController(adaptation) == Controller &&
                adaptation.GetCurrentAbilityKeys().Contains("breakaway-scales-effect", StringComparer.OrdinalIgnoreCase))
            {
                scales.Add(adaptation);
            }
        }

        return scales;
    }
}
