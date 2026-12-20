public class PhenomenonResolver
{
    private readonly BoardState _board;
    private readonly PhenomenonState _phenomenonState;
    public PhenomenonResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
        _phenomenonState = new PhenomenonState();
    }
    public CardInstance CurrentPhenomenon => _phenomenonState.CurrentPhenomenon;
    public bool IsCurrentPhenomenon(CardInstance? card)
    {
        return _phenomenonState.IsCurrentPhenomenon(card);
    }

    public bool AddPhenomenonToBoard(PlayerState player, CardInstance phenomenon)
    {
        if (player == null || !CanEnterPhenomenon(phenomenon))
        {
            return false;
        }
        if (phenomenon.GetCardType() != CardType.Phenomenon)
        {
            return false;
        }
        if (IsCurrentPhenomenon(CurrentPhenomenon))
        {
            if (!DestroyCurrentPhenomenon())
            {
                return false;
            }
        }
        if (!phenomenon.EffectEnterPlay())
        {
            return false;
        }
        if (!_phenomenonState.SetCurrentPhenomenon(phenomenon, player))
        {
            return false;
        }
        _board.SetController(phenomenon, player);
        return true;
    }

    public bool DestroyCurrentPhenomenon()
    {
        CardInstance phenomenon = CurrentPhenomenon;

        if (!IsCurrentPhenomenon(phenomenon))
        {
            return false;
        }
        PlayerState? controller = _phenomenonState.Controller;
        if (controller == null)
        {
            return false;
        }
        if (!phenomenon.SendToTarpits())
        {
            return false;
        }
        if (!controller.AddCardToTarpits(phenomenon))
        {
            return false;
        }
        _board.RemoveController(phenomenon);
        _phenomenonState.ClearCurrentPhenomenon();
        return true;
    }

    private bool CanEnterPhenomenon(CardInstance phenomenon)
    {
        if(phenomenon == null)
        {
            return false;
        }
        if(phenomenon.GetCardType() != CardType.Phenomenon)
        {
            return false;
        }
        if (phenomenon.IsGone())
        {
            return false;
        }
        if (phenomenon.IsInPlay())
        {
            return false;
        }
        return true;
    }
}