public class BoardAbilityResolver
{
    private readonly BoardState _board;
    private readonly DinosaurCombatRules _dinosaurCombatRules;

    public BoardAbilityResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
        _dinosaurCombatRules = new DinosaurCombatRules(_board);
    }
    public bool CannotBeSwallowedWhole(CardInstance target)
    {
        return _dinosaurCombatRules.CannotBeSwallowedWhole(target);
    }
    public bool ResolveSwallowWhole(CardInstance source, CardInstance target)
    {
        if (source == null || target == null)
        {
            return false;
        }
        if (!_board.AreOpposingCardsInSameBiome(source, target))
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.SwallowWhole.Name))
        {
            return false;
        }
        if (target.GetCurrentSize() > 2)
        {
            return false;
        }
        if (_dinosaurCombatRules.CannotBeSwallowedWhole(target))
        {
            return false;
        }
        return _board.SendCardToTarpits(target);
    }
    public bool ResolveIntimidate(CardInstance source, CardInstance target, int currentTurn)
    {
        if (source == null || target == null)
        {
            return false;
        }
        if (currentTurn < 0)
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.Intimidate.Name))
        {
            return false;
        }
        if (!_board.AreOpposingCardsInSameBiome(source, target))
        {
            return false;
        }
        if (_dinosaurCombatRules.IgnoresIntimidate(target))
        {
            return true;
        }
        if (target.GetCurrentSize() >= source.GetCurrentSize())
        {
            return false;
        }
        return target.ExtendCannotBlockUntilTurn(currentTurn + 1);
    }
    public bool CannotBeGrappled(CardInstance target)
    {
        return _dinosaurCombatRules.CannotBeGrappled(target);
    }
    public bool CanGrapple(CardInstance source, CardInstance target)
    {
        return _dinosaurCombatRules.CanGrapple(source, target);
    }
    public bool ResolveGrappler(CardInstance source, CardInstance target, int currentTurn)
    {
        if (source == null || target == null)
        {
            return false;
        }
        if (currentTurn < 0)
        {
            return false;
        }
        if (!_dinosaurCombatRules.CanGrapple(source, target))
        {
            return false;
        }
        long grapplerInstanceID = source.GetInstanceID();
        if (grapplerInstanceID <= 0)
        {
            return false;
        }
        if (!target.IsTapped() && !target.TapCard())
        {
            return false;
        }
        if (!target.ExtendCannotActUntilTurn(currentTurn))
        {
            return false;
        }
        bool isKronosaurus = _dinosaurCombatRules.IsKronosaurus(source);
        return target.RecordGrappledBy(grapplerInstanceID, preventsMigration: isKronosaurus, preventsHealing: isKronosaurus);
    }
    public bool ResolveDevastate(CardInstance source, CardInstance target)
    {
        if (source == null || target == null)
        {
            return false;
        }
        if (!_board.IsCardInPlay(source))
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.Devastate.Name))
        {
            return false;
        }
        if (!_board.IsCurrentPhenomenon(target))
        {
            return false;
        }
        return _board.DestroyCurrentPhenomenon();
    }
    public bool ResolveNesting(PlayerState player, CardInstanceIDGenerator idGenerator, int currentTurn)
    {
        if (currentTurn < 1)
        {
            return false;
        }
        if (player == null || idGenerator == null)
        {
            return false;
        }
        bool createdAnyHatchling = false;
        foreach (CardInstance parent in _board.CardsInPlay.ToList())
        {
            if (_board.GetController(parent) != player)
            {
                continue;
            }

            if (!parent.IsInPlay())
            {
                continue;
            }

            if (parent.HasUsedNestingThisTurn())
            {
                continue;
            }

            if (!parent.HasKeyword(Keywords.Nesting.Name))
            {
                continue;
            }
            CardInstance hatchling = Hatchling.Create(parent, idGenerator.GetNextID());

            if (!_board.AddCardToBoard(player, hatchling, parent.GetCurrentBiome(), currentTurn))
            {
                continue;
            }
            parent.MarkNestingUsedThisTurn();
            createdAnyHatchling = true;
        }
        return createdAnyHatchling;
    }
    public bool CanTargetCard(CardInstance source, CardInstance target)
    {
        if (source == null || target == null)
        {
            return false;
        }
        if (source.GetCardType() != CardType.Dino || target.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!_board.AreOpposingCardsInSameBiome(source, target))
        {
            return false;
        }
        if (_dinosaurCombatRules.IsProtectedFromHasteOrProwler(source, target))
        {
            return false;
        }
        if (!target.IsCamoActive())
        {
            return true;
        }
        return source.HasKeyword(Keywords.KeenEyes.Name);
    }
}
