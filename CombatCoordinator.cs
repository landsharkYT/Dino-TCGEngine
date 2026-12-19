public class CombatCoordinator
{
    private readonly GameInstance _game;

    public CombatCoordinator(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
    }

    private bool IsCombatReady()
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }

        if (_game.GetCurrentPhase != GameInstance.GamePhases.Combat)
        {
            return false;
        }

        return _game.CombatState.Step ==
            GameInstance.CombatStep.Damage;
    }

    public bool ResolveCombat()
    {
        if (!IsCombatReady())
        {
            return false;
        }

        PlayerState? defender =
            _game.GetNonActivePlayer();

        if (defender == null)
        {
            return false;
        }

        List<(CardInstance source, CardInstance target, int damage)>
            firstHit =
                _game.CombatResolver.ResolveFirstCombatHit(
                    defender,
                    _game.CombatState);

        _game.CombatResolver.ApplyPendingCombatDamage(
            firstHit,
            _game.CombatState);

        _game.Board.CollectCardsSentToTarpits();

        List<(CardInstance source, CardInstance target, int damage)>
            secondHit =
                _game.CombatResolver.ResolveSecondCombatHit(
                    defender,
                    _game.CombatState);

        _game.CombatResolver.ApplyPendingCombatDamage(
            secondHit,
            _game.CombatState);

        _game.Board.CollectCardsSentToTarpits();

        _game.CombatState.Step =
            GameInstance.CombatStep.None;

        _game.CheckWinCondition();
        return true;
    }

    public bool DeclareAttackers(PlayerState player, List<CardInstance> selectedAttackers, Dictionary<CardInstance, CardInstance>? devastateTarget = null, Dictionary<CardInstance, CardInstance>? grapplerTargets = null, Dictionary<CardInstance, CardInstance>? hunterTargets = null)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Combat || _game.CombatState.Step != GameInstance.CombatStep.DeclareAttackers)
        {
            return false;
        }
        return _game.CombatResolver.DeclareAttackers(player, selectedAttackers, _game.GetActivePlayer(), _game.CombatState, _game.GetTurnCount, devastateTarget, grapplerTargets, hunterTargets);
    }

    public bool DeclareBlocker(PlayerState defender, CardInstance attacker, CardInstance blocker, CardInstance? grapplerTarget = null)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }

        if (_game.GetCurrentPhase != GameInstance.GamePhases.Combat || _game.CombatState.Step != GameInstance.CombatStep.DeclareBlockers)
        {
            return false;
        }
        return _game.CombatResolver.DeclareBlocker(defender, _game.GetNonActivePlayer(), _game.GetActivePlayer(), attacker, blocker, _game.CombatState, _game.GetTurnCount, grapplerTarget);
    }

    public bool FinishBlockerDeclaration()
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Combat || _game.CombatState.Step != GameInstance.CombatStep.DeclareBlockers)
        {
            return false;
        }
        return _game.CombatResolver.FinishBlockerDeclaration(_game.CombatState, _game.GetActivePlayer(), _game.GetTurnCount);
    }
}