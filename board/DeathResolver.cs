public class DeathResolver
{
    private const string MasiakasaurusAbilityKey = "masiakasaurus-effect";
    private readonly BoardState _board;

    public DeathResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public bool ResolveDecompose(CardInstance card, PlayerState? controller)
    {
        if (card == null || controller == null)
        {
            return false;
        }
        if (!card.HasKeyword(Keywords.Decompose.Name))
        {
            return false;
        }
        return controller.AddBiomass(1);
    }
    private void ResolveMasiakasaurusDeathTrigger(CardInstance deadCard, PlayerState? controller)
    {
        if (controller == null || !HasAbilityKey(deadCard, MasiakasaurusAbilityKey))
        {
            return;
        }
        int cardsToMove = Math.Min(2, controller.Deck.Size());
        for (int i = 0; i < cardsToMove; i++)
        {
            CardInstance card = controller.Deck.Pop();
            if (!card.SendToTarpits())
            {
                controller.Deck.Push(card);
                return;
            }
            controller.AddCardToTarpits(card);
        }
    }
    private bool HasAbilityKey(CardInstance card, string abilityKey)
    {
        foreach (string currentAbilityKey in card.GetCurrentAbilityKeys())
        {
            if (string.Equals(currentAbilityKey, abilityKey, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
    internal void ResolveDeathTriggers(CardInstance deadCard, CardInstance? combatSource)
    {
        if (deadCard.IsToken())
        {
            return;
        }
        if (combatSource == null)
        {
            return;
        }
        if (!deadCard.HasKeyword(Keywords.DeathThroes.Name))
        {
            return;
        }
        if (!_board.CardsInPlay.Contains(combatSource))
        {
            return;
        }
        PlayerState? deadCardController = _board.GetController(deadCard);
        PlayerState? sourceController = _board.GetController(combatSource);
        if (deadCardController == null || sourceController == null)
        {
            return;
        }
        if (deadCardController == sourceController)
        {
            return;
        }
        int damage = deadCard.GetPrintedAttack();
        combatSource.ModifyCurrentHealthWithoutDeathResolution(-damage, false);
        if (combatSource.GetCurrentHealth() <= 0)
        {
            _board.ResolveLethalCard(combatSource);
        }
    }
    public bool ResolveLethalCard(CardInstance card, CardInstance? combatSource = null)
    {
        if (card == null)
        {
            return false;
        }
        if (!_board.CardsInPlay.Contains(card))
        {
            return false;
        }
        if (card.GetCurrentHealth() > 0)
        {
            return false;
        }
        PlayerState? controller = _board.GetController(card);
        if (controller != null && card.GetKeywordLevel(Keywords.Regeneration.Name) > 0 && !card.HasUsedRegenerationThisTurn() && controller.GetCurrentBiomass() >= 2)
        {
            if (controller.SpendBiomass(2) && card.Regenerate())
            {
                return true;
            }
            controller.AddBiomass(2);
        }
        ResolveMasiakasaurusDeathTrigger(card, controller);
        ResolveDeathTriggers(card, combatSource);

        List<(CardInstance Adaptation, PlayerState Owner)> shedSkinReturns = new();
        foreach (CardInstance adaptation in card.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation || !HasAbilityKey(adaptation, "shed-skin-effect"))
            {
                continue;
            }

            PlayerState? owner = _board.GetController(adaptation);
            if (owner != null)
            {
                shedSkinReturns.Add((adaptation, owner));
            }
        }

        if (!_board.SendCardToTarpits(card))
        {
            return false;
        }

        foreach ((CardInstance adaptation, PlayerState owner) in shedSkinReturns)
        {
            _board.ScheduleShedSkinReturn(adaptation, owner);
        }
        return true;
    }
}
