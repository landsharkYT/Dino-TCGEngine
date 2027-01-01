public sealed class LingeringToxinUpkeepEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _adaptation;
    private readonly CardInstance _host;
    private CardInstance? _selectedTarget;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }

    public LingeringToxinUpkeepEffect(CardInstance adaptation, CardInstance host, PlayerState controller) : base(adaptation, controller)
    {
        _adaptation = adaptation;
        _host = host;
    }
    public override string GetDisplaySummary()
    {
        return "Lingering Toxin: optionally pay 1 Biomass to add Poison to an already poisoned enemy in the host's biome.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!IsHostValid(game))
        {
            return true;
        }

        if (!_choiceSubmitted)
        {
            // Biomass can be generated while the trigger is on the stack.
            if (Controller.GetCurrentBiomass() < 1)
            {
                return true;
            }

            List<CardInstance> targets = game.Board.GetCardsInBiome(_host.GetCurrentBiome())
                .Where(card => IsLegalTarget(game, card))
                .ToList();

            if (targets.Count == 0)
            {
                return true;
            }

            PendingChoice = new PendingCardChoice("Choose an already poisoned enemy dinosaur and pay 1 Biomass, or choose none.", Controller, targets, targets, allowsNoSelection: true);
            return false;
        }

        if (_selectedTarget == null || !IsLegalTarget(game, _selectedTarget))
        {
            return true;
        }
        if (!Controller.SpendBiomass(1))
        {
            return true;
        }
        if (!_selectedTarget.AddCounter(Counters.Poison.Name, 1))
        {
            Controller.AddBiomass(1);
            return false;
        }

        return game.Board.CollectCardsSentToTarpits();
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

        _selectedTarget = selectedCard;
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
    private bool IsLegalTarget(GameInstance game, CardInstance target)
    {
        return target.GetCardType() == CardType.Dino &&
               game.Board.IsCardInPlay(target) &&
               game.Board.GetController(target) is PlayerState targetController &&
               targetController != Controller &&
               target.GetCurrentBiome() == _host.GetCurrentBiome() &&
               target.HasCounter(Counters.Poison.Name) &&
               !target.HasKeyword(Keywords.Immune.Name) &&
               (!target.IsCamoActive() || _host.HasKeyword(Keywords.KeenEyes.Name));
    }
}
