public sealed class CatastrophicImpactInstantEffect : InstantEffect, ICardChoicePendingEffect, ITargetedPendingEffect
{
    private const int MaximumBiomassCards = 2;
    private PlayerState? _targetController;
    private CardInstance? _submittedCard;
    private int _biomassCardsAdded;
    private bool _targetSentToTarpits;
    private bool _choiceSubmitted;
    private bool _searchDeclined;
    private bool _deckShuffled;

    public CardInstance Target { get; }
    public PendingCardChoice? PendingChoice { get; private set; }

    public CatastrophicImpactInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target) : base(instantCard, controller)
    {
        ArgumentNullException.ThrowIfNull(target);
        Target = target;
    }
    public override bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return base.CanPlay(game) && IsTargetLegal(game);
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
        _submittedCard = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
    protected override bool ResolveInstant(GameInstance game)
    {
        if (!_targetSentToTarpits)
        {
            if (!IsTargetLegal(game))
            {
                return true;
            }
            PlayerState? targetController = game.Board.GetController(Target);
            if (targetController == null)
            {
                return true;
            }
            if (!game.Board.SendCardToTarpits(Target))
            {
                return false;
            }
            _targetController = targetController;
            _targetSentToTarpits = true;
        }

        if (_targetController == null)
        {
            return true;
        }

        if (_choiceSubmitted)
        {
            if (_submittedCard == null)
            {
                _searchDeclined = true;
            }
            else if (IsSelectableDeckCard(_submittedCard))
            {
                if (!_targetController.AddCardToBiomassFromDeck(_submittedCard))
                {
                    return false;
                }
                _biomassCardsAdded++;
            }
            _submittedCard = null;
            _choiceSubmitted = false;
        }
        if (_searchDeclined || _biomassCardsAdded >= MaximumBiomassCards)
        {
            return ShuffleDeckAndFinish(game);
        }
        List<CardInstance> selectableCards = GetSelectableDeckCards();
        if (selectableCards.Count == 0)
        {
            return ShuffleDeckAndFinish(game);
        }
        string prompt;
        if (_biomassCardsAdded == 0)
        {
            prompt = "Choose a card to place face-down into Biomass, or choose none.";
        }
        else
        {
            prompt = "Choose one more card to place face-down into Biomass, or choose none.";
        }        
        PendingChoice = new PendingCardChoice(prompt, _targetController, selectableCards, selectableCards, allowsNoSelection: true);
        return false;
    }
    private bool IsTargetLegal(GameInstance game)
    {
        if (Target.GetCardType() != CardType.Dino || !game.Board.IsCardInPlay(Target) || Target.GetCurrentHealth() <= 0)
        {
            return false;
        }
        PlayerState? targetController = game.Board.GetController(Target);
        if (targetController == null)
        {
            return false;
        }
        return targetController == Controller || !Target.IsCamoActive();
    }
    private List<CardInstance> GetSelectableDeckCards()
    {
        if (_targetController == null)
        {
            return new List<CardInstance>();
        }

        return _targetController.Deck.GetCards().Where(IsSelectableDeckCard).ToList();
    }
    private bool IsSelectableDeckCard(CardInstance card)
    {
        return _targetController != null && _targetController.Deck.Contains(card) && card.GetCurrentZoneName() == CardZones.Deck && !card.IsHatchling();
    }
    private bool ShuffleDeckAndFinish(GameInstance game)
    {
        if (_deckShuffled)
        {
            return true;
        }

        if (_targetController == null || !game.ShuffleDeck(_targetController))
        {
            return false;
        }
        _deckShuffled = true;
        return true;
    }
}
