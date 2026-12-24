public class DeathResolver
{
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

    internal void ResolveDeathTriggers(CardInstance deadCard, CardInstance? combatSource)
    {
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
        ResolveDeathTriggers(card, combatSource);
        return _board.SendCardToTarpits(card);
    }
}