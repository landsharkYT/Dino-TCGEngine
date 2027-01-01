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
        if (card.GetCardType() == CardType.Phenomenon &&
            HasAbilityKey(card, BuiltInPhenomenonEffectRegistry.PlagueOfGigatitanAbilityKey))
        {
            PlagueOfGigatitanPhenomenonEffect effect = new PlagueOfGigatitanPhenomenonEffect();
            if (!effect.Resolve(_game, player))
            {
                return false;
            }
        }
        if(card.HasKeyword(Keywords.Symbiosis.Name) && target != null)
        {
            _game.Board.ResolveSymbiosisEntry(player, card, target);

        }
        bool deferPurussaurusTriggers = false;
        if (EntryTargetDeclarationEffect.AppliesTo(card))
        {
            EntryTargetDeclarationEffect declaration = new EntryTargetDeclarationEffect(_game, card, player, entryEvent.Biome);
            if (declaration.HasPendingChoice)
            {
                List<PendingEffect> choices = new() { declaration };
                if (!_game.AddTriggeredEffects(choices, queueBehindPendingChoice: true))
                {
                    return false;
                }

                deferPurussaurusTriggers = true;
            }
        }
        if (HasAbilityKey(card, DimetrodonAbilityKey) && target != null)
        {
            _game.Board.AssignDimetrodon(card, target);
        }
        ResolveConditionalEntryHaste(card, entryEvent.Biome);
        if (!deferPurussaurusTriggers)
        {
            QueuePurussaurusEntryTriggers(card, player, entryEvent.Biome);
        }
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
    internal void QueueHaidomyrmexMigrationTriggers(CardInstance migratingDinosaur, BiomeType destinationBiome)
    {
        if (migratingDinosaur == null || !_game.Board.IsCardInPlay(migratingDinosaur))
        {
            return;
        }

        List<PendingEffect> effects = new();
        foreach (CardInstance host in _game.Board.GetCardsInBiome(destinationBiome))
        {
            if (host == migratingDinosaur || !host.IsInPlay())
            {
                continue;
            }

            foreach (CardInstance adaptation in host.GetAttachedCards())
            {
                if (adaptation.GetCardType() != CardType.Adaptation || adaptation.GetCurrentZoneName() != CardZones.Attached ||
                    !HasAbilityKey(adaptation, "haidomyrmex-effect"))
                {
                    continue;
                }

                PlayerState? adaptationOwner = _game.Board.GetController(adaptation);
                if (adaptationOwner == null)
                {
                    continue;
                }

                effects.Add(new HaidomyrmexMigrationEffect(adaptation, migratingDinosaur, adaptationOwner));
            }
        }

        if (effects.Count > 0)
        {
            PlayerState? activePlayer = _game.GetActivePlayer();
            List<PendingEffect> orderedEffects = effects.OrderByDescending(effect => effect.Controller == activePlayer).ToList();
            _game.AddTriggeredEffects(orderedEffects, queueBehindPendingChoice: true);
        }
    }
    internal List<PendingEffect> CreateMazothairosActionEffects(CardInstance host)
    {
        List<PendingEffect> effects = new();
        if (host == null || !_game.Board.IsCardInPlay(host))
        {
            return effects;
        }

        foreach (CardInstance adaptation in host.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation || adaptation.GetCurrentZoneName() != CardZones.Attached ||
                !HasAbilityKey(adaptation, "mazothairos-effect"))
            {
                continue;
            }

            PlayerState? owner = _game.Board.GetController(adaptation);
            if (owner != null)
            {
                effects.Add(new MazothairosBiomassEffect(adaptation, owner));
            }
        }

        return effects;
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
