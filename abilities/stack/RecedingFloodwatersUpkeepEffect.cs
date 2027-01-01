public sealed class RecedingFloodwatersUpkeepEffect : PendingEffect, ICardChoicePendingEffect, IBiomeChoicePendingEffect
{
    private readonly IReadOnlyList<CardInstance> _aquaticsAtUpkeepStart;
    private CardInstance? _selectedDinosaur;
    private BiomeType? _selectedBiome;
    private bool _cardChoiceSubmitted;
    private bool _biomeChoiceSubmitted;
    private bool _payBiomass;

    public PendingCardChoice? PendingChoice { get; private set; }
    public PendingBiomeChoice? PendingBiomeChoice { get; private set; }

    public RecedingFloodwatersUpkeepEffect(CardInstance phenomenon, PlayerState upkeepPlayer, IReadOnlyList<CardInstance> aquaticsAtUpkeepStart) : base(phenomenon, upkeepPlayer)
    {
        ArgumentNullException.ThrowIfNull(aquaticsAtUpkeepStart);
        _aquaticsAtUpkeepStart = aquaticsAtUpkeepStart.ToList().AsReadOnly();
    }
    public override string GetDisplaySummary()
    {
        return "Receding Floodwaters: pay 1 Biomass or move one of your Wetlands Aquatics onto land.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (!_cardChoiceSubmitted)
        {
            List<CardInstance> eligible = GetStillEligibleAquatics(game);
            if (eligible.Count == 0)
            {
                return true;
            }

            bool canPay = Controller.GetCurrentBiomass() >= 1;
            PendingChoice = new PendingCardChoice("Choose an Aquatic dinosaur to move, or choose none to pay 1 Biomass.", Controller, eligible, eligible, allowsNoSelection: canPay);
            return false;
        }

        if (_payBiomass)
        {
            return Controller.SpendBiomass(1);
        }

        if (_selectedDinosaur == null || !IsStillEligible(game, _selectedDinosaur))
        {
            return true;
        }

        if (!_biomeChoiceSubmitted)
        {
            PendingBiomeChoice = new PendingBiomeChoice("Move the chosen dinosaur to Tundra or Plains.", Controller, new[] { BiomeType.Tundra, BiomeType.Plains }, allowsNoSelection: false);
            return false;
        }

        if (_selectedBiome == null)
        {
            return false;
        }

        if (game.Board.CanMoveWetlandsDinosaurToLandByEffect(_selectedDinosaur, _selectedBiome.Value))
        {
            game.CardEffects.MoveWetlandsDinosaurToLand(_selectedDinosaur, _selectedBiome.Value);
        }

        return true;
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null || _cardChoiceSubmitted)
        {
            return false;
        }

        if (selectedCard == null)
        {
            if (!PendingChoice.AllowsNoSelection)
            {
                return false;
            }

            _payBiomass = true;
        }
        else
        {
            if (!PendingChoice.SelectableCards.Contains(selectedCard))
            {
                return false;
            }

            _selectedDinosaur = selectedCard;
        }

        _cardChoiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
    public bool SubmitBiomeChoice(BiomeType? destination)
    {
        if (PendingBiomeChoice == null || _biomeChoiceSubmitted || destination == null)
        {
            return false;
        }

        if (!PendingBiomeChoice.SelectableBiomes.Contains(destination.Value))
        {
            return false;
        }

        _selectedBiome = destination;
        _biomeChoiceSubmitted = true;
        PendingBiomeChoice = null;
        return true;
    }
    private List<CardInstance> GetStillEligibleAquatics(GameInstance game)
    {
        return _aquaticsAtUpkeepStart.Where(card => IsStillEligible(game, card)).ToList();
    }
    private bool IsStillEligible(GameInstance game, CardInstance card)
    {
        return game.Board.IsCardInPlay(card) &&
               game.Board.GetController(card) == Controller &&
               card.HasTrait(Traits.Aquatic) &&
               card.GetCurrentBiome() == BiomeType.Wetlands;
    }
}
