public class SymbiosisResolver
{
    private readonly BoardState _board;
    private readonly Dictionary<CardInstance, CardInstance> _symbiosisHosts = new Dictionary<CardInstance, CardInstance>();

    public SymbiosisResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    private bool CanBeSymbiosisHost(CardInstance symbiote, CardInstance candidate)
    {
        if (symbiote == null || candidate == null)
        {
            return false;
        }
        if (!_board.IsCardInPlay(symbiote) || !_board.IsCardInPlay(candidate))
        {
            return false;
        }
        if (symbiote == candidate)
        {
            return false;
        }
        if (symbiote.GetCardType() != CardType.Dino || candidate.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (_board.GetController(symbiote) != _board.GetController(candidate))
        {
            return false;
        }
        if (symbiote.GetCurrentBiome() != candidate.GetCurrentBiome())
        {
            return false;
        }
        return candidate.GetCurrentSize() >= 3;
    }

    public bool ResolveSymbiosisEntry(PlayerState player, CardInstance symbiote, CardInstance host)
    {
        if (player == null || symbiote == null || host == null)
        {
            return false;
        }
        if (!symbiote.HasKeyword(Keywords.Symbiosis.Name))
        {
            return false;
        }
        if (_board.GetController(symbiote) != player)
        {
            return false;
        }
        if (!CanBeSymbiosisHost(symbiote, host))
        {
            return false;
        }
        if (_symbiosisHosts.ContainsKey(symbiote))
        {
            return false;
        }
        _symbiosisHosts[symbiote] = host;
        return host.ModifyCurrentHealth(3, false);
    }

    public bool CanChooseSymbiosisHost(PlayerState player, CardInstance symbiote, CardInstance host, BiomeType entryBiome)
    {
        if (player == null || symbiote == null || host == null)
        {
            return false;
        }
        if (!symbiote.HasKeyword(Keywords.Symbiosis.Name) ||
            symbiote.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!_board.IsCardInPlay(host) ||
            host.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (_board.GetController(host) != player)
        {
            return false;
        }
        if (host.GetCurrentBiome() != entryBiome)
        {
            return false;
        }
        return host.GetCurrentSize() >= 3;
    }

    public bool ResolveSymbiosisUpkeep(PlayerState player)
    {
        if (player == null)
        {
            return false;
        }
        bool healedAnyHost = false;
        foreach (KeyValuePair<CardInstance, CardInstance> relationship in _symbiosisHosts.ToList())
        {
            CardInstance symbiote = relationship.Key;
            CardInstance host = relationship.Value;
            if (_board.GetController(symbiote) != player)
            {
                continue;
            }
            if (symbiote.GetCurrentBiome() !=
                host.GetCurrentBiome())
            {
                continue;
            }
            host.ModifyCurrentHealth(3, false);
            healedAnyHost = true;
        }
        return healedAnyHost;
    }

    private CardInstance? FindReplacementSymbiosisHost(CardInstance symbiote, CardInstance leavingHost)
    {
        PlayerState? controller = _board.GetController(symbiote);
        if (controller == null)
        {
            return null;
        }
        foreach (CardInstance candidate in _board.CardsInPlay)
        {
            if (candidate == symbiote ||
                candidate == leavingHost)
            {
                continue;
            }
            if (!candidate.IsInPlay())
            {
                continue;
            }
            if (candidate.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (_board.GetController(candidate) != controller)
            {
                continue;
            }
            if (candidate.GetCurrentBiome() != symbiote.GetCurrentBiome())
            {
                continue;
            }
            if (candidate.GetCurrentSize() < 3)
            {
                continue;
            }
            return candidate;
        }
        return null;
    }

    public void ResolveSymbiosisHostLeaving(CardInstance leavingCard)
    {
        if (leavingCard == null)
        {
            return;
        }
        _symbiosisHosts.Remove(leavingCard);
        List<CardInstance> affectedSymbiotes = _symbiosisHosts.Where(relationship => relationship.Value == leavingCard).Select(relationship => relationship.Key).ToList();
        foreach (CardInstance symbiote in affectedSymbiotes)
        {
            CardInstance? replacement = FindReplacementSymbiosisHost(symbiote, leavingCard);
            if (replacement == null)
            {
                _symbiosisHosts.Remove(symbiote);
            }
            else
            {
                _symbiosisHosts[symbiote] = replacement;
            }
        }
    }

    public CardInstance? GetSymbiosisHost(CardInstance symbiote)
    {
        if (symbiote == null)
        {
            return null;
        }
        _symbiosisHosts.TryGetValue(symbiote, out CardInstance? host);
        return host;
    }
}