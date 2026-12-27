public class TriggeredAbilityResolver
{
    private const string BorealopeltaAbilityKey = "borealopelta-effect";
    private const string ConcavenatorAbilityKey = "concavenator-effect";
    private const string CryolophosaurusAbilityKey = "cryolophosaurus-effect";
    private const string DimetrodonAbilityKey = "dimetrodon-effect";
    private const string PurussaurusAbilityKey = "purussaurus-effect";
    private readonly GameInstance _game;
    public TriggeredAbilityResolver(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
    }
    public bool ResolveCardEnteredPlay(CardEnteredPlayEvent entryEvent)
    {
        if(entryEvent == null)
        {
            return false;
        }
        if(entryEvent.Source == null || entryEvent.Controller == null)
        {
            return false;
        }
        CardInstance card = entryEvent.Source;
        PlayerState player = entryEvent.Controller;
        CardInstance? target = entryEvent.Target;
        if(card.HasKeyword(Keywords.Symbiosis.Name) && target != null)
        {
            _game.Board.ResolveSymbiosisEntry(player, card, target);

        }
        if(card.HasKeyword(Keywords.SwallowWhole.Name) && target != null)
        {
            _game.Board.ResolveSwallowWhole(card, target);
        }
        if(card.HasKeyword(Keywords.Intimidate.Name) && target != null)
        {
            _game.Board.ResolveIntimidate(card, target, _game.GetTurnCount);
        }
        if (HasAbilityKey(card, DimetrodonAbilityKey) && target != null)
        {
            _game.Board.AssignDimetrodon(card, target);
        }
        ResolveConditionalEntryHaste(card, entryEvent.Biome);
        QueuePurussaurusEntryTriggers(card, player, entryEvent.Biome);
        _game.CheckWinCondition();
        return true;
    }
    internal void QueuePurussaurusEntryTriggers(CardInstance enteringDinosaur, PlayerState enteringController, BiomeType biome)
    {
        if (enteringDinosaur == null || enteringController == null)
        {
            return;
        }
        if (enteringDinosaur.GetCardType() != CardType.Dino)
        {
            return;
        }
        List<PendingEffect> effects = new List<PendingEffect>();
        foreach (CardInstance purussaurus in _game.Board.GetCardsInBiome(biome))
        {
            if (purussaurus == enteringDinosaur || purussaurus.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (!HasAbilityKey(purussaurus, PurussaurusAbilityKey))
            {
                continue;
            }
            PlayerState? purussaurusController = _game.Board.GetController(purussaurus);
            if (purussaurusController == null || purussaurusController == enteringController)
            {
                continue;
            }
            effects.Add(new PurussaurusEntryDamageEffect(purussaurus, enteringDinosaur, purussaurusController));
        }
        if (effects.Count == 0)
        {
            return;
        }
        PlayerState? activePlayer = _game.GetActivePlayer();
        if (activePlayer == null)
        {
            return;
        }
        List<PendingEffect> orderedEffects = effects.OrderByDescending(effect => effect.Controller == activePlayer).ToList();
        _game.AddTriggeredEffects(orderedEffects, queueBehindPendingChoice: true);
    }
    internal bool QueueBorealopeltaUpkeepEffects(PlayerState player)
    {
        if (player == null)
        {
            return false;
        }
        List<PendingEffect> effects = new List<PendingEffect>();
        foreach (CardInstance dinosaur in _game.Board.GetCardsControlledBy(player))
        {
            if (dinosaur.GetCardType() != CardType.Dino || !HasAbilityKey(dinosaur, BorealopeltaAbilityKey))
            {
                continue;
            }
            effects.Add(new BorealopeltaUpkeepEffect(dinosaur, player));
        }
        if (effects.Count == 0)
        {
            return true;
        }
        return _game.AddTriggeredEffects(effects, queueBehindPendingChoice: true);
    }
    private void ResolveConditionalEntryHaste(CardInstance dinosaur, BiomeType entryBiome)
    {
        if (dinosaur.GetCardType() != CardType.Dino || !_game.Board.IsCardInPlay(dinosaur))
        {
            return;
        }
        bool concavenatorQualifies = HasAbilityKey(dinosaur, ConcavenatorAbilityKey) && (entryBiome == BiomeType.Wetlands || _game.Board.HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.HeatwaveAbilityKey));
        bool cryolophosaurusQualifies = HasAbilityKey(dinosaur, CryolophosaurusAbilityKey) && (entryBiome == BiomeType.Tundra || _game.Board.HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey));
        if (!concavenatorQualifies && !cryolophosaurusQualifies)
        {
            return;
        }
        int currentTurn = _game.GetTurnCount;
        if (dinosaur.AddTemporaryKeywordModifier(Keywords.Haste, currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn))
        {
            dinosaur.UntapCard();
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
}
