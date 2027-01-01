public class CardInstance
{
    private cardData _cardData;
    private long _instanceID;
    // If fields are -1, they are unused
    private int _currentHealth = -1;
    private int _currentDefense = -1;
    private int _currentSize = -1;
    private int _currentAttack = -1;
    private int _currentBiomassCost = -1;
    private List<string> _currentTraits = new List<string>();
    private List<KeywordType> _currentKeywords = new List<KeywordType>();
    private int _currentAbilityID = -1;
    private bool _isTapped = false;
    private int _enteredPlayOnTurn = -1;
    private long _playGeneration = 0;
    private long _lastInPlayGeneration = -1;
    private BiomeType _lastInPlayBiome = BiomeType.None;
    private int _lastInPlaySize;
    private bool _lastInPlayHadKeenEyes;
    private int _unearthedCounter = 0;
    private int _pseudopulexNextDamage = 1;
    private bool _hasMigratedThisTurn = false;
    private readonly List<int> _normalMigrationPenaltyExpiresAfterTurns = new();
    private List<CounterType> _currentCounters = new List<CounterType>();
    private CardZoneType _currentZone = new CardZoneType("deck", BiomeType.None);
    private bool _faceUp = true;
    private List<CardInstance> _attachedCards = new List<CardInstance>();
    private int _currentArmorDamage = 0;
    private bool _runnerUsedThisTurn = false;
    private bool _regenerationUsedThisTurn = false;
    private bool _aquaticAmbushPending = false;
    private bool _scavengeUsedThisTurn = false;
    private bool _isHatchling = false;
    private bool _isToken = false;
    private bool _nestingUsedThisTurn = false;
    private bool _tenontosaurusUsedThisTurn = false;
    private int _cannotBlockUntilTurn = -1;
    private bool _camoBroken = false;
    private bool _hasAttackedSinceLastUntap;
    private bool _attackedSinceLastTurn;
    private int _cannotActUntilTurn = -1;
    private int _cannotAttackUntilTurn = -1;
    private readonly List<long> _grappledByInstanceIDsThisTurn = new List<long>();
    private bool _cannotMigrateWhileGrappled;
    private bool _cannotBeHealedWhileGrappled;
    private List<string> _currentAbilityKeys = new List<string>();
    private readonly List<TemporaryStatModifier> _temporaryStatModifiers = new List<TemporaryStatModifier>();
    private readonly List<TemporaryKeywordModifier> _temporaryKeywordModifiers = new List<TemporaryKeywordModifier>();
    private readonly List<OngoingStatModifier> _ongoingStatModifiers = new List<OngoingStatModifier>();
    private readonly List<OngoingTraitGrant> _ongoingTraitGrants = new List<OngoingTraitGrant>();
    private readonly List<OngoingKeywordGrant> _ongoingKeywordGrants = new List<OngoingKeywordGrant>();
    //private long ownerID;
    //private long controllerID;

    public CardInstance(cardData cardData, long instanceID, bool isHatchling = false, bool isToken = false)
    {
        this._cardData = cardData;
        _currentAbilityKeys = new List<string>(cardData.AbilityKeys);
        this._instanceID = instanceID;
        _isHatchling = isHatchling;
        _isToken = isHatchling || isToken;
        switch (cardData)
        {
            case DinoCardData dinoCardData:
                _currentHealth = dinoCardData.MaxHealth;
                _currentDefense = dinoCardData.MaxDefense;
                _currentSize = dinoCardData.Size;
                _currentAttack = dinoCardData.Attack;
                _currentBiomassCost = dinoCardData.BiomassCost;
                _currentTraits = new List<string>(dinoCardData.Traits);
                _currentKeywords = new List<KeywordType>(dinoCardData.Keywords);
                _currentAbilityID = dinoCardData.AbilityID;
                break;
            case EffectCardData effectCardData:
                _currentBiomassCost = effectCardData.BiomassCost;
                _currentAbilityID = effectCardData.AbilityID;
                _currentTraits = new List<string>(effectCardData.Traits);
                break;
            default:
                throw new ArgumentException("Unsupported card data type");
        }
    }
    public int GetCurrentHealth() => _currentHealth;
    public int GetMaxHealth()
    {
        if (_cardData is not DinoCardData)
        {
            return 0;
        }
        return GetCurrentStatValueWithoutArmorDamage(TemporaryStat.MaxHealth);
    }
    public string GetHealthString()
    {
        if (_cardData.CardType != CardType.Dino)
        {
            return "N/A";
        }
        return $"{_currentHealth}/{GetMaxHealth()}";
    }
    public bool ExpireTemporaryStatModifiers(int currentTurn)
    {
        if (currentTurn < 0)
        {
            return false;
        }
        _temporaryStatModifiers.RemoveAll(modifier => modifier.Duration == TemporaryStatModifierDuration.EndOfTurn && modifier.ExpiresAfterTurn.HasValue && modifier.ExpiresAfterTurn.Value <= currentTurn);
        return true;
    }
    public bool ExpireStartOfTurnTemporaryStatModifiers(int currentTurn)
    {
        if (currentTurn < 0)
        {
            return false;
        }
        _temporaryStatModifiers.RemoveAll(modifier => modifier.Duration == TemporaryStatModifierDuration.StartOfTurn && modifier.ExpiresAfterTurn.HasValue && modifier.ExpiresAfterTurn.Value <= currentTurn);
        return true;
    }
    public bool AddTemporaryStatModifier(TemporaryStat stat, int amount, int appliedOnTurn, TemporaryStatModifierDuration duration, int? expiresAfterTurn)
    {
        return AddTemporaryStatModifier(stat, amount, appliedOnTurn, duration, expiresAfterTurn, TemporaryStatModifierOperation.Add);
    }
    public bool AddTemporaryStatModifier(TemporaryStat stat, int amount, int appliedOnTurn, TemporaryStatModifierDuration duration, int? expiresAfterTurn, TemporaryStatModifierOperation operation, long? sourceInstanceID = null)
    {
        if (_cardData is not DinoCardData)
        {
            return false;
        }
        if (!Enum.IsDefined(typeof(TemporaryStat), stat) || !Enum.IsDefined(typeof(TemporaryStatModifierOperation), operation))
        {
            return false;
        }
        if (operation == TemporaryStatModifierOperation.Add && amount == 0)
        {
            return false;
        }
        if (appliedOnTurn < 0)
        {
            return false;
        }
        if (duration != TemporaryStatModifierDuration.EndOfTurn && duration != TemporaryStatModifierDuration.EndOfCombatPhase && duration != TemporaryStatModifierDuration.StartOfTurn)
        {
            return false;
        }
        if (duration == TemporaryStatModifierDuration.EndOfTurn || duration == TemporaryStatModifierDuration.StartOfTurn)
        {
            if (expiresAfterTurn == null || expiresAfterTurn.Value < appliedOnTurn)
            {
                return false;
            }
        }
        else if (expiresAfterTurn != null)
        {
            return false;
        }
        if (sourceInstanceID.HasValue && sourceInstanceID.Value <= 0)
        {
            return false;
        }
        bool isNegativeChange = amount < 0;
        if (operation == TemporaryStatModifierOperation.Set)
        {
            isNegativeChange = amount < GetCurrentStatValueWithoutArmorDamage(stat);
        }
        _temporaryStatModifiers.Add(new TemporaryStatModifier(stat, amount, appliedOnTurn, duration, expiresAfterTurn, operation, isNegativeChange, sourceInstanceID));
        return true;
    }
    public bool RemoveTemporaryStatModifiersAppliedBy(long sourceInstanceID)
    {
        if (sourceInstanceID <= 0)
        {
            return false;
        }
        _temporaryStatModifiers.RemoveAll(modifier => modifier.SourceInstanceID == sourceInstanceID);
        return true;
    }
        public bool AddOngoingStatModifier(long sourceInstanceID, TemporaryStat stat, int amount)
        {
            if (_cardData is not DinoCardData)
            {
                return false;
            }
            if (sourceInstanceID <= 0)
            {
                return false;
            }
            if (!Enum.IsDefined(typeof(TemporaryStat), stat) || amount == 0)
            {
                return false;
            }
            OngoingStatModifier? existingModifier = _ongoingStatModifiers.FirstOrDefault(modifier => modifier.SourceInstanceID == sourceInstanceID &&  modifier.Stat == stat);

            if (existingModifier != null)
            {
                // Reapplying the same Phenomenon modifier is safe; conflicting duplicates are rejected.
                return existingModifier.Amount == amount;
            }
            _ongoingStatModifiers.Add(new OngoingStatModifier(sourceInstanceID, stat, amount));
            if (stat == TemporaryStat.MaxHealth)
            {
                ClampCurrentHealthToMax();
            }
            return true;
        }
        public bool RemoveOngoingStatModifiers(long sourceInstanceID)
        {
            if (sourceInstanceID <= 0)
            {
                return false;
            }
            // Removing by source makes repeated cleanup safe.
            _ongoingStatModifiers.RemoveAll(modifier => modifier.SourceInstanceID == sourceInstanceID);
            ClampCurrentHealthToMax();
            return true;
        }
        private int GetOngoingStatModifierTotal(TemporaryStat stat)
        {
            int total = 0;
            foreach (OngoingStatModifier modifier in _ongoingStatModifiers)
            {
                if (modifier.Stat == stat)
                {
                    total += modifier.Amount;
                }
            }
            return total;
        }
        public bool AddOngoingTraitGrant(long sourceInstanceID, string traitName)
        {
            if (_cardData is not DinoCardData || sourceInstanceID <= 0)
            {
                return false;
            }
            if (!Traits.IsValidTrait(traitName))
            {
                return false;
            }
            bool alreadyGranted = _ongoingTraitGrants.Any(grant => grant.SourceInstanceID == sourceInstanceID && grant.TraitName.Equals(traitName, StringComparison.OrdinalIgnoreCase));
            if (alreadyGranted)
            {
                return true;
            }
            _ongoingTraitGrants.Add(new OngoingTraitGrant(sourceInstanceID, traitName));
            return true;
        }
        public bool RemoveOngoingTraitGrant(long sourceInstanceID, string traitName)
        {
            if (sourceInstanceID <= 0 || string.IsNullOrWhiteSpace(traitName))
            {
                return false;
            }
            _ongoingTraitGrants.RemoveAll(grant => grant.SourceInstanceID == sourceInstanceID && grant.TraitName.Equals(traitName, StringComparison.OrdinalIgnoreCase));
            return true;
        }
        public bool AddOngoingKeywordGrant(long sourceInstanceID, KeywordType keyword)
        {
            if (_cardData is not DinoCardData || sourceInstanceID <= 0 || keyword == null)
            {
                return false;
            }
            if (!Keywords.IsValidKeyword(keyword.Name) || keyword.Level <= 0)
            {
                return false;
            }
            OngoingKeywordGrant? existingGrant = _ongoingKeywordGrants.FirstOrDefault(grant => grant.SourceInstanceID == sourceInstanceID && grant.Keyword.Name.Equals(keyword.Name, StringComparison.OrdinalIgnoreCase));
            if (existingGrant != null)
            {
                return existingGrant.Keyword.Level == keyword.Level;
            }
            _ongoingKeywordGrants.Add(new OngoingKeywordGrant(sourceInstanceID, keyword));
            return true;
        }
        public bool RemoveOngoingAbilityGrants(long sourceInstanceID)
        {
            if (sourceInstanceID <= 0)
            {
                return false;
            }

            _ongoingTraitGrants.RemoveAll(grant => grant.SourceInstanceID == sourceInstanceID);
            _ongoingKeywordGrants.RemoveAll(grant => grant.SourceInstanceID == sourceInstanceID);
            return true;
        }
        private int GetCurrentStatValueWithoutArmorDamage(TemporaryStat stat)
        {
            int currentValue;
            switch (stat)
            {
                case TemporaryStat.Attack:
                    currentValue = _currentAttack;
                    break;
                case TemporaryStat.Defense:
                    currentValue = _currentDefense;
                    break;
                case TemporaryStat.Size:
                    currentValue = _currentSize;
                    break;
                case TemporaryStat.MaxHealth:
                    if (_cardData is not DinoCardData maxHealthData)
                    {
                        return 0;
                    }
                    currentValue = maxHealthData.MaxHealth + AdaptationPassiveEffects.GetMaxHealthBonus(this);
                    break;
                default:
                    return 0;
            }
            foreach (TemporaryStatModifier modifier in _temporaryStatModifiers)
            {
                if (modifier.Stat != stat)
                {
                    continue;
                }
                if (modifier.Operation == TemporaryStatModifierOperation.Add)
                {
                    currentValue += modifier.Amount;
                }
                else if (modifier.Operation == TemporaryStatModifierOperation.Set)
                {
                    currentValue = modifier.Amount;
                }
            }
            currentValue += GetOngoingStatModifierTotal(stat);
            currentValue += AdaptationPassiveEffects.GetStatBonus(this, stat);
            if (stat == TemporaryStat.Size)
            {
                return Math.Max(1, currentValue);
            }
            return Math.Max(0, currentValue);
        }
    public bool ExpireCombatPhaseTemporaryStatModifiers()
    {
        _temporaryStatModifiers.RemoveAll(modifier => modifier.Duration == TemporaryStatModifierDuration.EndOfCombatPhase);
        return true;
    }
    public bool NullifyNegativeTemporaryStatModifiersAppliedOnTurn(int currentTurn)
    {
        if (_cardData is not DinoCardData || currentTurn < 0)
        {
            return false;
        }

        _temporaryStatModifiers.RemoveAll(modifier => modifier.AppliedOnTurn == currentTurn && modifier.IsNegativeChange);

        return true;
    }
    public bool AddTemporaryKeywordModifier(KeywordType keyword, int appliedOnTurn, TemporaryStatModifierDuration duration, int? expiresAfterTurn)
    {
        if (keyword == null)
        {
            return false;
        }
        return AddTemporaryKeywordModifier(keyword.Name, keyword.Level, appliedOnTurn, duration, expiresAfterTurn);
    }
    public bool AddTemporaryKeywordModifier(string keywordName, int level, int appliedOnTurn, TemporaryStatModifierDuration duration, int? expiresAfterTurn)
    {
        if (_cardData is not DinoCardData || string.IsNullOrWhiteSpace(keywordName))
        {
            return false;
        }
        if (!Keywords.IsValidKeyword(keywordName) || level < 0 || level > 10 || appliedOnTurn < 0)
        {
            return false;
        }
        if (duration != TemporaryStatModifierDuration.EndOfTurn && duration != TemporaryStatModifierDuration.EndOfCombatPhase && duration != TemporaryStatModifierDuration.StartOfTurn)
        {
            return false;
        }
        if (duration == TemporaryStatModifierDuration.EndOfTurn || duration == TemporaryStatModifierDuration.StartOfTurn)
        {
            if (expiresAfterTurn == null || expiresAfterTurn.Value < appliedOnTurn)
            {
                return false;
            }
        }
        else if (expiresAfterTurn != null)
        {
            return false;
        }
        _temporaryKeywordModifiers.Add(new TemporaryKeywordModifier(keywordName, level, appliedOnTurn, duration, expiresAfterTurn));
        return true;
    }
    private bool IsKeywordSuppressed(string keyword)
    {
        return _temporaryKeywordModifiers.Any(modifier => modifier.Level == 0 && modifier.KeywordName.Equals(keyword, StringComparison.OrdinalIgnoreCase));
    }
    public bool ExpireTemporaryKeywordModifiers(int currentTurn)
    {
        if (currentTurn < 0)
        {
            return false;
        }
        _temporaryKeywordModifiers.RemoveAll(modifier => modifier.Duration == TemporaryStatModifierDuration.EndOfTurn && modifier.ExpiresAfterTurn.HasValue && modifier.ExpiresAfterTurn.Value <= currentTurn);
        return true;
    }
    public bool ExpireStartOfTurnTemporaryKeywordModifiers(int currentTurn)
    {
        if (currentTurn < 0)
        {
            return false;
        }
        _temporaryKeywordModifiers.RemoveAll(modifier => modifier.Duration == TemporaryStatModifierDuration.StartOfTurn && modifier.ExpiresAfterTurn.HasValue && modifier.ExpiresAfterTurn.Value <= currentTurn);
        return true;
    }
    public bool ExpireCombatPhaseTemporaryKeywordModifiers()
    {
        _temporaryKeywordModifiers.RemoveAll(modifier =>  modifier.Duration == TemporaryStatModifierDuration.EndOfCombatPhase);
        return true;
    }
    public string GetCardName() => _cardData.Name;
    public string GetRulesText()
    {
        return _cardData.RulesText;
    }
    public int GetCurrentDefense()
    {
        int maximumDefense = GetCurrentStatValueWithoutArmorDamage(TemporaryStat.Defense);
        return Math.Max(0, maximumDefense - _currentArmorDamage);
    }
    public int GetCurrentSize()
    {
        return GetCurrentStatValueWithoutArmorDamage(TemporaryStat.Size);
    }
    public int GetCurrentAttack()
    {
        return GetCurrentStatValueWithoutArmorDamage(TemporaryStat.Attack);
    }
    public int GetCurrentBiomassCost() => _currentBiomassCost;
    public int GetPrintedBiomassCost()
    {
        if (_cardData is DinoCardData dinoCardData)
        {
            return dinoCardData.BiomassCost;
        }
        if (_cardData is EffectCardData effectCardData)
        {
            return effectCardData.BiomassCost;
        }
        return -1;
    }
    public IReadOnlyList<CounterType> GetCurrentCounters()
    {
        return new List<CounterType>(_currentCounters).AsReadOnly();
    }
    public int GetCurrentArmorDamage()
    {
        return _currentArmorDamage;
    }
    public IReadOnlyList<TemporaryStatModifier> GetTemporaryStatModifiers()
    {
        return _temporaryStatModifiers.ToList().AsReadOnly();
    }
    public IReadOnlyList<TemporaryKeywordModifier> GetTemporaryKeywordModifiers()
    {
        return _temporaryKeywordModifiers.ToList().AsReadOnly();
    }
    public IReadOnlyList<OngoingStatModifier> GetOngoingStatModifiers()
    {
        return _ongoingStatModifiers.ToList().AsReadOnly();
    }
    public IReadOnlyList<OngoingTraitGrant> GetOngoingTraitGrants()
    {
        return _ongoingTraitGrants.ToList().AsReadOnly();
    }
    public IReadOnlyList<OngoingKeywordGrant> GetOngoingKeywordGrants()
    {
        return _ongoingKeywordGrants.ToList().AsReadOnly();
    }
    public IReadOnlyList<string> GetCurrentTraits()
    {
        List<string> currentTraits = new List<string>();
        foreach (string trait in Traits.AllTraits.OrderBy(trait => trait, StringComparer.OrdinalIgnoreCase))
        {
            if (HasTrait(trait))
            {
                currentTraits.Add(trait);
            }
        }
        return currentTraits.AsReadOnly();
    }
    public IReadOnlyList<KeywordType> GetCurrentKeywords()
    {
        List<KeywordType> currentKeywords = new List<KeywordType>();
        foreach (KeywordType knownKeyword in Keywords.AllKeywords.OrderBy(keyword => keyword.Name, StringComparer.OrdinalIgnoreCase))
        {
            int currentLevel = GetKeywordLevel(knownKeyword.Name);
            if (currentLevel <= 0)
            {
                continue;
            }
            currentKeywords.Add(new KeywordType(knownKeyword.Name, currentLevel));
        }
        return currentKeywords.AsReadOnly();
    }
    public IReadOnlyList<KeywordType> GetPrintedKeywords()
    {
        if (_cardData is not DinoCardData dinoCardData)
        {
            return Array.Empty<KeywordType>();
        }
        return new List<KeywordType>(dinoCardData.Keywords).AsReadOnly();
    }
    public int GetCurrentAbilityID() => _currentAbilityID;
    public IReadOnlyList<string> GetCurrentAbilityKeys()
    {
        return _currentAbilityKeys;
    }
    public int GetTribeID()
    {
        if(_cardData is not DinoCardData dinoCardData)
        {
            return -1;
        }
        return dinoCardData.TribeID;
    }
    public int GetUnearthedCounter() => _unearthedCounter;
    public int GetUnearthedPlayCost()
    {
        if(_cardData is not DinoCardData dinoCardData)
        {
            return -1;
        }
        return dinoCardData.BiomassCost + ((_unearthedCounter + 1) * 2);
    }
    public bool IsTapped() => _isTapped;
    public long GetInstanceID() => _instanceID;
    public string GetCurrentZoneName()
    {
        return _currentZone.Zone;
    }
    public bool IsInBiomass()
    {
        return _currentZone.Zone == CardZones.Biomass;
    }
    public string? GetSpeciesKey()
    {
        if(_cardData is not DinoCardData dinoCardData)
        {
            return null;
        }
        return dinoCardData.SpeciesKey;
    }
    //public long GetControllerID => controllerID;
    //public long GetOwnerID => ownerID;
    public bool IsHatchling()
    {
        return _isHatchling;
    }
    public bool IsToken()
    {
        return _isToken;
    }
//Adder for health
    public bool ModifyCurrentHealth(int amount, bool allowExceedingMax)
    {
        return ModifyCurrentHealthInternal(amount, allowExceedingMax, true);
    }
    public bool ModifyCurrentDefense(int amount, bool allowExceedingMax)
    {
        if (_cardData is not DinoCardData dinoCardData)
        {
            return false; // Not a dino card, cannot modify defense
        }
        int newDefense = _currentDefense + amount;
        if (!allowExceedingMax && newDefense > dinoCardData.MaxDefense)
        {
            newDefense = dinoCardData.MaxDefense;
        }
        if (newDefense < 0)
        {
            newDefense = 0;
        }
        _currentDefense = newDefense;
        return true;
    }
    public bool ModifyCurrentSize(int amount)
    {
        if (_cardData is not DinoCardData dinoCardData)
        {
            return false; // Not a dino card, cannot modify Size
        }
        int newSize = _currentSize + amount;
        if (newSize < 1)
        {
            newSize = 1;
        }
        _currentSize = newSize;
        return true;
    }
    public bool ModifyCurrentAttack(int amount)
    {
        if (_cardData is not DinoCardData dinoCardData)
        {
            return false; // Not a dino card, cannot modify Attack
        }
        int newAttack = _currentAttack + amount;
        if (newAttack < 0)
        {
            newAttack = 0;
        }
        _currentAttack = newAttack;
        return true;
    }
    public int GetPrintedAttack()
    {
        if(_cardData is not DinoCardData dinoCardData)
        {
            return 0;
        }
        return dinoCardData.Attack;
    }
    public int GetPrintedDefense()
    {
        if(_cardData is not DinoCardData dinoCardData)
        {
            return 0;
        }
        return dinoCardData.MaxDefense;
    }
    public bool TapCard()
    {
        if (_isTapped)
        {
            return false; // Card is already tapped
        }
        _isTapped = true;
        return true;
    }
    public bool UntapCard()
    {
        if (!_isTapped)
        {
            return false; // Card is already untapped
        }
        _isTapped = false;
        return true;
    }
    public bool IsFaceUp()
    {
        return _faceUp;
    }
    public int GetBiomassProduction()
    {
        if (!IsFaceUp())
        {
            return 1;
        }
        if (HasKeyword(Keywords.DoubleBiomass.Name))
        {
            return 2;
        }
        return 0;
    }
    public bool ResetForTurn()
    {
        _attackedSinceLastTurn = _hasAttackedSinceLastUntap;
        _hasAttackedSinceLastUntap = false;
        _isTapped = false;
        _hasMigratedThisTurn = false;
        _runnerUsedThisTurn = false;
        _regenerationUsedThisTurn = false;
        _scavengeUsedThisTurn = false;
        _nestingUsedThisTurn = false;
        _tenontosaurusUsedThisTurn = false;
        return true;
    }
    public bool CanUseTenontosaurusAbilityThisTurn(int currentTurn)
    {
        return !_tenontosaurusUsedThisTurn && CanPayTapCostOnTurn(currentTurn);
    }
    public bool TapForTenontosaurusAbility(int currentTurn)
    {
        if (!CanUseTenontosaurusAbilityThisTurn(currentTurn))
        {
            return false;
        }
        _isTapped = true;
        _tenontosaurusUsedThisTurn = true;
        return true;
    }
    public bool RemoveTrait(string trait)
    {
        if (_cardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot Remove Traits
        }
        if(!Traits.IsValidTrait(trait))
        {
            return false; // Trait is not valid
        }
        if(_currentTraits.Contains(trait))
        {
            _currentTraits.Remove(trait);
            return true;
        }
        return false; // Trait not found
    }
    public bool AddTrait(string trait)
    {
        if (_cardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot add Traits
        }
        if(!Traits.IsValidTrait(trait))
        {
            return false; // Trait is not valid
        }
        if(!_currentTraits.Contains(trait))
        {
            _currentTraits.Add(trait);
            return true;
        }
        return false; // Trait already exists
    }
    public bool HasTrait(string trait)
    {
        if (string.IsNullOrWhiteSpace(trait))
        {
            return false;
        }
        if (_currentTraits.Contains(trait))
        {
            return true;
        }
        bool hasOngoingGrant = _ongoingTraitGrants.Any(grant => grant.TraitName.Equals(trait, StringComparison.OrdinalIgnoreCase));
        if (hasOngoingGrant)
        {
            return true;
        }
        return AdaptationPassiveEffects.HasGrantedTrait(this, trait);
    }
    public bool AddKeyword(string keyword, int level)
    {
        KeywordType newKeyword = new KeywordType(keyword, level);
        if (_cardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot add keywords
        }
        if(!Keywords.IsValidKeyword(keyword))
        {
            return false; // Keyword is not valid
        }
        if(!_currentKeywords.Contains(newKeyword))
        {
            _currentKeywords.Add(newKeyword);
            return true;
        }
        return false; // Keyword already exists
    }
    public bool RemoveKeyword(string keyword, int level)
    {
        KeywordType keywordToRemove = new KeywordType(keyword, level);
        if (_cardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot Remove keywords
        }
        if(!Keywords.IsValidKeyword(keyword))
        {
            return false; // Keyword is not valid
        }
        if(_currentKeywords.Contains(keywordToRemove))
        {
            _currentKeywords.Remove(keywordToRemove);
            return true;
        }
        return false; // Keyword not found
    }
    public bool HasKeyword(string keyword, int level)
    {
        if (_cardData is not DinoCardData)
        {
            return false;
        }
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return false;
        }
        if (IsKeywordSuppressed(keyword))
        {
            return false;
        }
        KeywordType keywordToCheck = new KeywordType(keyword, level);
        int adaptationKeywordLevel = AdaptationPassiveEffects.GetGrantedKeywordLevel(this, keyword);
        int ongoingKeywordLevel = GetOngoingKeywordGrantLevel(keyword);
        int grantedKeywordLevel = Math.Max(adaptationKeywordLevel, ongoingKeywordLevel);
        bool hasGrantedKeyword = grantedKeywordLevel == level;
        bool hasPermanentKeyword = _currentKeywords.Any(currentKeyword => currentKeyword.Name.Equals(keywordToCheck.Name, StringComparison.OrdinalIgnoreCase) && currentKeyword.Level == keywordToCheck.Level);
        bool hasTemporaryKeyword = _temporaryKeywordModifiers.Any(modifier => modifier.Level > 0 && modifier.KeywordName.Equals(keywordToCheck.Name, StringComparison.OrdinalIgnoreCase) && modifier.Level == keywordToCheck.Level);
        return hasPermanentKeyword || hasTemporaryKeyword || hasGrantedKeyword;
    }
    private int GetOngoingKeywordGrantLevel(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return 0;
        }
        int highestLevel = 0;
        foreach (OngoingKeywordGrant grant in _ongoingKeywordGrants)
        {
            if (grant.Keyword.Name.Equals(keyword, StringComparison.OrdinalIgnoreCase))
            {
                highestLevel = Math.Max(highestLevel, grant.Keyword.Level);
            }
        }

        return highestLevel;
    }
    public bool HasKeyword(string keyword) // Overloaded method to check for keyword without level
    {
        return GetKeywordLevel(keyword) > 0;
    }
    public bool IsInTarpits()
    {
        return _currentZone.Zone == CardZones.Tarpits;
    }
    public bool IsInPlay()
    {
        return _currentZone.Zone == CardZones.InPlay;
    }
    public bool IncrementUnearthedCounter()
    {
        if(_cardData is not DinoCardData dinoCardData)
        {
            return false;
        }
        _unearthedCounter++;
        return true;
    }
    public bool ResetUnearthedCounter()
    {
        _unearthedCounter = 0;
        _currentBiomassCost = ((DinoCardData)_cardData).BiomassCost; // Reset Biomass cost to original
        return true;
    }
    public bool AddNormalMigrationPenaltyUntilTurn(int expiresAfterTurn)
    {
        if (GetCardType() != CardType.Dino || !IsInPlay() || expiresAfterTurn < 1)
        {
            return false;
        }

        _normalMigrationPenaltyExpiresAfterTurns.Add(expiresAfterTurn);
        return true;
    }
    public int GetNormalMigrationPenalty(int currentTurn)
    {
        if (currentTurn < 1 || !IsInPlay())
        {
            return 0;
        }

        return _normalMigrationPenaltyExpiresAfterTurns.Count(expiresAfterTurn => expiresAfterTurn >= currentTurn);
    }
// Map is: Tundra <-> Wetlands <-> Plains <-> Scorched. You have to move in order, you cannot skip.
    public bool Migrate(BiomeType newBiome)
    {
        return MigrateInternal(newBiome, false);
    }
    internal bool MigrateWithWaterspout(BiomeType newBiome)
    {
        if (!HasTrait(Traits.Aquatic))
        {
            return false;
        }
        return MigrateInternal(newBiome, true);
    }
    private bool MigrateInternal(BiomeType newBiome, bool allowNonAdjacentBiome)
    {
        if (_cardData is not DinoCardData)
        {
            return false;
        }
        if (IsMigrationRestrictedByGrapple())
        {
            return false;
        }
        if (!global::Biome.IsPlayableBiome(newBiome))
        {
            return false;
        }
        if (_hasMigratedThisTurn)
        {
            return false;
        }
        if (GetCurrentBiome() == newBiome)
        {
            return false;
        }
        if (!allowNonAdjacentBiome && !Biome.AreAdjacent(_currentZone.Biome, newBiome))
        {
            return false;
        }
        BiomeType oldBiome = GetCurrentBiome();
        CheckAquaticAmbush(oldBiome, newBiome);
        _currentZone = new CardZoneType(CardZones.InPlay, newBiome);
        _hasMigratedThisTurn = true;
        return true;
    }
    internal bool CanStartRunner(BiomeType destination)
    {
        return _cardData is DinoCardData &&
               !IsMigrationRestrictedByGrapple() &&
               HasKeyword(Keywords.Runner.Name) &&
               !_runnerUsedThisTurn &&
               IsInPlay() &&
               !_isTapped &&
               Biome.IsPlayableBiome(destination) &&
               Biome.AreAdjacent(GetCurrentBiome(), destination);
    }
    internal bool BeginRunnerActivation(BiomeType destination)
    {
        if (!CanStartRunner(destination) || !TapCard())
        {
            return false;
        }
        _runnerUsedThisTurn = true;
        return true;
    }
    internal void CancelRunnerActivation()
    {
        _runnerUsedThisTurn = false;
        UntapCard();
    }
    internal bool MigrateWithRunner(BiomeType newBiome)
    {
        if (!BeginRunnerActivation(newBiome))
        {
            return false;
        }
        BiomeType previousBiome = GetCurrentBiome();
        CheckAquaticAmbush(previousBiome, newBiome);
        _currentZone = new CardZoneType(CardZones.InPlay, newBiome);
        return true;
    }
    public bool MigrateByEffect(BiomeType newBiome)
    {
        return MigrateByEffectInternal(newBiome, false);
    }
    internal bool MigrateDirectlyToWetlandsByEffect()
    {
        return MigrateByEffectInternal(BiomeType.Wetlands, true);
    }
    private bool MigrateByEffectInternal(BiomeType newBiome, bool allowNonAdjacentBiome)
    {
        if (_cardData is not DinoCardData || IsMigrationRestrictedByGrapple())
        {
            return false;
        }
        if (_currentZone.Zone != CardZones.InPlay || !Biome.IsPlayableBiome(newBiome) || GetCurrentBiome() == newBiome)
        {
            return false;
        }
        if (!allowNonAdjacentBiome && !Biome.AreAdjacent(_currentZone.Biome, newBiome))
        {
            return false;
        }

        BiomeType oldBiome = GetCurrentBiome();
        CheckAquaticAmbush(oldBiome, newBiome);
        _currentZone = new CardZoneType(CardZones.InPlay, newBiome);
        return true;
    }
    // Check if counter exists, subtract amount if it does, Remove if amount is 0, if amount bigger then existing amount, also Remove.
    public bool RemoveCounter(string counterName, int amount)
    {
        CounterType counterToRemove = new CounterType(counterName, amount);
        if (_cardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot Remove counters
        }
        if(!Counters.IsValidCounter(counterToRemove))
        {
            return false; // Counter is not valid
        }
        var existingCounter = _currentCounters.FirstOrDefault(c => c.Name.Equals(counterName, StringComparison.OrdinalIgnoreCase));
        if(existingCounter != null)
        {
            if(existingCounter.Amount <= amount)
            {
                _currentCounters.Remove(existingCounter);
            }
            else
            {
                _currentCounters.Remove(existingCounter);
            _currentCounters.Add(new CounterType(counterName, existingCounter.Amount - amount));
            }
            return true;
        }
        return false; // Counter not found
    }
    // Overloaded method to Remove counter by CounterType only
    public bool RemoveCounter(CounterType counter)
    {
        if (_cardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot Remove counters
        }
        if(!Counters.IsValidCounter(counter))
        {
            return false; // Counter is not valid
        }
        var existingCounter = _currentCounters.FirstOrDefault(c => c.Name.Equals(counter.Name, StringComparison.OrdinalIgnoreCase));
        if(existingCounter != null)
        {
            _currentCounters.Remove(existingCounter);
            return true;
        }
        return false; // Counter not found
    }
    // Add counter, if it exists, add amount to existing counter, if not, add new counter
    public bool AddCounter(string counterName, int amount)
    {
        if(amount <= 0)
        {
            return false;
        }
        if (_cardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot add counters
        }
        CounterType counterTypeToValidate = new CounterType(counterName, 1);
        if (!Counters.IsValidCounter(counterTypeToValidate)){
            return false;
        }
        CounterType counterToAdd = new CounterType(counterName, amount);
        if (string.Equals(counterToAdd.Name, "poison", StringComparison.OrdinalIgnoreCase) && HasKeyword(Keywords.Immune.Name))
        {
            return false; // Immune to poison
        }
        var existingCounter = _currentCounters.FirstOrDefault(c => c.Name.Equals(counterName, StringComparison.OrdinalIgnoreCase));
        if(existingCounter != null)
        {
            if (counterName.Equals("bleed", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            _currentCounters.Remove(existingCounter);
            _currentCounters.Add(new CounterType(counterName, existingCounter.Amount + amount));
        }
        else
        {
            _currentCounters.Add(counterToAdd);
        }
        CheckPoisonThreshold();
        return true;
    }
    public bool UpkeepCounterChecks()
    {
        if (_cardData is not DinoCardData)
        {
            return false;
        }
        CounterType? bleedingCounter = _currentCounters.FirstOrDefault(c => c.Name.Equals("Bleed", StringComparison.OrdinalIgnoreCase));
        if (bleedingCounter is null)
        {
            return false;
        }
        ModifyCurrentHealthWithoutDeathResolution(-1, false);
        return true;
    }
    private bool CheckPoisonThreshold()
    {
        CounterType? poisonCounter = _currentCounters.FirstOrDefault(c => c.Name.Equals("Poison", StringComparison.OrdinalIgnoreCase));
        if (poisonCounter is not null && poisonCounter.Amount >= 3)
        {
            SendToTarpits();
            return true;
        }
        return false;
    }
    public bool SetFaceUp()
    {
        if (_faceUp)
        {
            return false;
        }
        _faceUp = true;
        return true;
    }
    public bool SetFaceDown()
    {
        if (!_faceUp)
        {
            return false;
        }
        _faceUp = false;
        return true;
    }
    internal int GetPseudopulexNextDamage()
    {
        return _pseudopulexNextDamage;
    }
    internal void AdvancePseudopulexDamage()
    {
        if (_pseudopulexNextDamage <= int.MaxValue / 2)
        {
            _pseudopulexNextDamage *= 2;
        }
        else
        {
            _pseudopulexNextDamage = int.MaxValue;
        }
    }
    internal void ResetPseudopulexDamage()
    {
        _pseudopulexNextDamage = 1;
    }
    private void ClearStateWhenLeavingPlay()
    {
        if (_cardData is DinoCardData dinoCardData)
        {
            _currentHealth = dinoCardData.MaxHealth;
        }
        _currentCounters.Clear();
        _currentArmorDamage = 0;
        _aquaticAmbushPending = false;
        _isTapped = false;
        _enteredPlayOnTurn = -1;
        _cannotBlockUntilTurn = -1;
        _cannotActUntilTurn = -1;
        _cannotAttackUntilTurn = -1;
        _camoBroken = false;
        _hasAttackedSinceLastUntap = false;
        _attackedSinceLastTurn = false;
        _tenontosaurusUsedThisTurn = false;
        _temporaryStatModifiers.Clear();
        _temporaryKeywordModifiers.Clear();
        _normalMigrationPenaltyExpiresAfterTurns.Clear();
        ResetPseudopulexDamage();
        ClearGrappleState();
    }
    public bool SendToExile()
    {
        if(_currentZone.Zone == "exile")
        {
            return false;
        }
        if (_isToken)
        {
            return false;
        }
        RememberLastInPlayCharacteristics();
        _currentZone = new CardZoneType("exile", BiomeType.None);
        ClearStateWhenLeavingPlay();
        return true;
    }
    public bool SendToTarpits()
    {
        if(_currentZone.Zone == "tarpits")
        {
            return false;
        }
        if (_isToken)
        {
            return false;
        }
        RememberLastInPlayCharacteristics();
        _currentZone = new CardZoneType("tarpits", BiomeType.None);
        ClearStateWhenLeavingPlay();
        return true;
    }
    public bool SendToBiomass()
    {
        if(_currentZone.Zone != CardZones.Hand)
        {
            return false;
        }
        if (_isToken)
        {
            return false;
        }
        _currentZone = new CardZoneType(CardZones.Biomass, BiomeType.None);
        if(HasKeyword(Keywords.DoubleBiomass.Name)){
            SetFaceUp();
        }
        else
        {
            SetFaceDown();
        }
        UntapCard();
        return true;
    }
    public bool SendToHand()
    {
        if(_currentZone.Zone == CardZones.Hand)
        {
            return false;
        }
        if (_isToken)
        {
            return false;
        }
        RememberLastInPlayCharacteristics();
        _currentZone = new CardZoneType(CardZones.Hand, BiomeType.None);
        ClearStateWhenLeavingPlay();
        if(_cardData is DinoCardData dinoCardData)
        {
            _currentHealth = dinoCardData.MaxHealth;
        }
        return true;
    }
    public bool SendToAttached()
    {
        if(_currentZone.Zone != CardZones.Hand)
        {
            return false;
        }
        if (_isToken)
        {
            return false;
        }
        _currentZone = new CardZoneType(CardZones.Attached, BiomeType.None);
        return true;
    }
    public bool HoldAttachedCardForReturnChoice()
    {
        if (_cardData.CardType != CardType.Adaptation || _currentZone.Zone != CardZones.Attached)
        {
            return false;
        }

        _currentZone = new CardZoneType(CardZones.PendingReturn, BiomeType.None);
        return true;
    }
    public bool SendToAttachedFromStack()
    {
        if (_currentZone.Zone != CardZones.Stack)
        {
            return false;
        }
        if (_cardData.CardType != CardType.Adaptation)
        {
            return false;
        }
        if (_isToken)
        {
            return false;
        }
        _currentZone = new CardZoneType(CardZones.Attached, BiomeType.None);
        return true;
    }
    public bool SendToStack()
    {
        if(_currentZone.Zone != CardZones.Hand)
        {
            return false;
        }
        if(_cardData.CardType != CardType.Instant && _cardData.CardType != CardType.Adaptation)
        {
            return false;
        }
        if (_isToken)
        {
            return false;
        }
        _currentZone = new CardZoneType(CardZones.Stack, BiomeType.None);
        return true;
    }
    public bool SendToBiomassFromDeck()
    {
        if (_currentZone.Zone != CardZones.Deck)
        {
            return false;
        }
        if (_isToken)
        {
            return false;
        }
        _currentZone = new CardZoneType(CardZones.Biomass, BiomeType.None);
        _faceUp = false;
        UntapCard();
        return true;
    }
    public bool IsOnStack()
    {
        return _currentZone.Zone == CardZones.Stack;
    }
    public bool AttachCard(CardInstance card)
    {
        _attachedCards.Add(card);
        return true;
    }
    public bool DetachCard()
    {
        if(_attachedCards.Count == 0)
        {
            return false;
        }
        _attachedCards.RemoveAt(0);
        ClampCurrentHealthToMax();
        return true;
    }
    public IReadOnlyList<CardInstance> GetAttachedCards()
    {
        return _attachedCards.AsReadOnly();
    }
    public CardInstance? FindAttachedCard(long instanceID)
    {
        return _attachedCards.FirstOrDefault(card => card.GetInstanceID() == instanceID);
    }
    public CardInstance? DetachSpecificCard(long instanceID)
    {
        int index = _attachedCards.FindIndex(card => card.GetInstanceID() == instanceID);
        if (index == -1)
        {
            return null;
        }
        CardInstance card = _attachedCards[index];
        _attachedCards.RemoveAt(index);
        ClampCurrentHealthToMax();
        return card;
    }
    public bool DetachAllCards()
    {
        _attachedCards.Clear();
        ClampCurrentHealthToMax();
        return true;
    }
    public BiomeType GetCurrentBiome()
    {
        return _currentZone.Biome;
    }
    internal long GetPlayGeneration()
    {
        return _playGeneration;
    }
    internal void RememberLastInPlayCharacteristics()
    {
        if (!IsInPlay() || _lastInPlayGeneration == _playGeneration)
        {
            return;
        }

        _lastInPlayGeneration = _playGeneration;
        _lastInPlayBiome = GetCurrentBiome();
        _lastInPlaySize = GetCurrentSize();
        _lastInPlayHadKeenEyes = HasKeyword(Keywords.KeenEyes.Name);
    }
    internal bool TryGetLastInPlayCharacteristics(long playGeneration, out BiomeType biome, out int size, out bool hadKeenEyes)
    {
        biome = _lastInPlayBiome;
        size = _lastInPlaySize;
        hadKeenEyes = _lastInPlayHadKeenEyes;

        return _lastInPlayGeneration == playGeneration;
    }
    public bool DinoEnterPlay(BiomeType biome, int currentTurn)
    {
        if (currentTurn < 1)
        {
            return false;
        }
        if (_cardData is not DinoCardData)
        {
            return false;
        }
        if (biome == BiomeType.None || IsGone())
        {
            return false;
        }

        _currentZone = new CardZoneType(CardZones.InPlay, biome);
        _playGeneration++;
        _hasMigratedThisTurn = false;
        _isTapped = false;
        _enteredPlayOnTurn = currentTurn;
        return true;
    }
    public bool EffectEnterPlay()
    {
        if(_cardData is DinoCardData)
        {
            return false;
        }
        if (IsGone())
        {
            return false;
        }
        _currentZone = new CardZoneType(CardZones.InPlay, BiomeType.None);
        return true;
    }
    public bool ApplyArmorDamage(int amount)
    {
        if(amount < 0)
        {
            return false;
        }
        if(_cardData is not DinoCardData)
        {
            return false;
        }
        _currentArmorDamage += Math.Min(amount, GetCurrentDefense());
        return true;
    }
    public bool RepairArmor(int amount)
    {
        if(amount <= 0)
        {
            return false;
        }
        if(_cardData is not DinoCardData)
        {
            return false;
        }
        _currentArmorDamage = Math.Max(0, _currentArmorDamage - amount);
        return true;
    }
    public int GetKeywordLevel(string keyword)
    {
        if (_cardData is not DinoCardData)
        {
            return 0;
        }
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return 0;
        }
        if (IsKeywordSuppressed(keyword))
        {
            return 0;
        }
        int highestLevel = 0;
        foreach (KeywordType currentKeyword in _currentKeywords)
        {
            if (currentKeyword.Name.Equals(keyword, StringComparison.OrdinalIgnoreCase))
            {
                highestLevel = Math.Max(highestLevel, currentKeyword.Level);
            }
        }
        foreach (TemporaryKeywordModifier modifier in _temporaryKeywordModifiers)
        {
            if (modifier.Level > 0 &&
                modifier.KeywordName.Equals(keyword, StringComparison.OrdinalIgnoreCase))
            {
                highestLevel = Math.Max(highestLevel, modifier.Level);
            }
        }
        int adaptationKeywordLevel = AdaptationPassiveEffects.GetGrantedKeywordLevel(this, keyword);
        int ongoingKeywordLevel = GetOngoingKeywordGrantLevel(keyword);
        highestLevel = Math.Max(highestLevel, adaptationKeywordLevel);
        highestLevel = Math.Max(highestLevel, ongoingKeywordLevel);
        return highestLevel;
    }
    public bool HasCounter(string counterName)
    {
        if(_cardData is not DinoCardData)
        {
            return false;
        }
        return _currentCounters.Any(counter => counter.Name.Equals(counterName, StringComparison.OrdinalIgnoreCase));
    }
    public bool HasFeederFromNonBombusSource()
    {
        if (_cardData is not DinoCardData)
        {
            return false;
        }

        string feeder = Keywords.Feeder.Name;
        return _currentKeywords.Any(keyword => keyword.Name.Equals(feeder, StringComparison.OrdinalIgnoreCase) && keyword.Level > 0) ||
               _temporaryKeywordModifiers.Any(modifier => modifier.KeywordName.Equals(feeder, StringComparison.OrdinalIgnoreCase) && modifier.Level > 0) ||
               GetOngoingKeywordGrantLevel(feeder) > 0;
    }
    public bool CanTriggerFeeder()
    {
        if(_cardData is not DinoCardData)
        {
            return false;
        }
        if (!HasKeyword(Keywords.Feeder.Name))
        {
            return false;
        }
        return !IsTapped();
    }
    public bool HasUsedRunnerThisTurn()
    {
        return _runnerUsedThisTurn;
    }
    public bool HasUsedRegenerationThisTurn()
    {
        return _regenerationUsedThisTurn;
    }
    public bool Regenerate()
    {
        if (_cardData is not DinoCardData)
        {
            return false;
        }
        if (IsHealingRestrictedByGrapple())
        {
            return false;
        }
        if (!HasKeyword(Keywords.Regeneration.Name))
        {
            return false;
        }
        if (_currentZone.Zone != CardZones.InPlay)
        {
            return false;
        }
        if (_regenerationUsedThisTurn)
        {
            return false;
        }
        if (_currentHealth > 0)
        {
            return false;
        }
        int maximumHealth = GetMaxHealth();
        if (maximumHealth <= 0)
        {
            return false;
        }
        _currentHealth = maximumHealth;
        _regenerationUsedThisTurn = true;
        TapCard();
        return true;
    }
    private bool ModifyCurrentHealthInternal(int amount, bool allowExceedingMax, bool sendToTarpits)
    {
        if (_cardData is not DinoCardData)
        {
            return false;
        }
        if (amount > 0 && IsHealingRestrictedByGrapple())
        {
            return true;
        }
        int maximumHealth = GetMaxHealth();
        int newHealth = _currentHealth + amount;
        if (!allowExceedingMax && newHealth > maximumHealth)
        {
            newHealth = maximumHealth;
        }
        _currentHealth = newHealth;
        if (sendToTarpits && _currentHealth <= 0)
        {
            SendToTarpits();
        }
        return true;
    }
    public bool ModifyCurrentHealthWithoutDeathResolution(int amount, bool allowExceedingMax)
    {
        return ModifyCurrentHealthInternal(amount, allowExceedingMax, false);
    }
    public bool HasAquaticAmbush()
    {
        return _aquaticAmbushPending;
    }
    public bool ConsumeAquaticAmbush()
    {
        if (!_aquaticAmbushPending)
        {
            return false;
        }
        _aquaticAmbushPending = false;
        return true;
    }
    public bool HasUsedScavengeThisTurn()
    {
        return _scavengeUsedThisTurn;
    }
    internal bool BeginScavengeActivation()
    {
        if (_cardData is not DinoCardData || !HasKeyword(Keywords.Scavenge.Name) || !IsInPlay() || _scavengeUsedThisTurn)
        {
            return false;
        }
        _scavengeUsedThisTurn = true;
        return true;
    }
    internal void CancelScavengeActivation()
    {
        _scavengeUsedThisTurn = false;
    }
    private void CheckAquaticAmbush(BiomeType oldBiome, BiomeType newBiome)
    {
        if(HasKeyword(Keywords.AquaticAmbush.Name) && oldBiome == BiomeType.Wetlands && newBiome != BiomeType.Wetlands){
            _aquaticAmbushPending = true;
        }
    }
    public bool IsGone() // for hatchlings
    {
        return _currentZone.Zone == CardZones.Void;
    }
    public bool SendToVoid()
    {
        if(_currentZone.Zone == CardZones.Void)
        {
            return false;
        }
        RememberLastInPlayCharacteristics();
        _currentZone = new CardZoneType(CardZones.Void, BiomeType.None);
        ClearStateWhenLeavingPlay();
        return true;
    }
    public bool HasUsedNestingThisTurn()
    {
        return _nestingUsedThisTurn;
    }
    public bool MarkNestingUsedThisTurn()
    {
        if (_nestingUsedThisTurn)
        {
            return false;
        }
        _nestingUsedThisTurn = true;
        return true;
    }
    public bool ExtendCannotBlockUntilTurn(int turn)
    {
        if(turn < 0)
        {
            return false;
        }
        _cannotBlockUntilTurn = Math.Max(_cannotBlockUntilTurn, turn);
        return true;
    }
    public bool ExtendCannotActUntilTurn(int turn)
    {
        if(turn < 0)
        {
            return false;
        }
        _cannotActUntilTurn = Math.Max(_cannotActUntilTurn, turn);
        return true;
    }
    public bool RecordGrappledBy(long grapplerInstanceID, bool preventsMigration, bool preventsHealing)
    {
        if (_cardData is not DinoCardData)
        {
            return false;
        }
        if (grapplerInstanceID <= 0 || grapplerInstanceID == GetInstanceID())
        {
            return false;
        }
        if (!_grappledByInstanceIDsThisTurn.Contains(grapplerInstanceID))
        {
            _grappledByInstanceIDsThisTurn.Add(grapplerInstanceID);
        }
        if (preventsMigration)
        {
            _cannotMigrateWhileGrappled = true;
        }
        if (preventsHealing)
        {
            _cannotBeHealedWhileGrappled = true;
        }
        return true;
    }
    public bool WasGrappledBy(long grapplerInstanceID)
    {
        if (grapplerInstanceID <= 0)
        {
            return false;
        }
        return _grappledByInstanceIDsThisTurn.Contains(grapplerInstanceID);
    }
    public bool IsMigrationRestrictedByGrapple()
    {
        return _cannotMigrateWhileGrappled;
    }
    public bool IsHealingRestrictedByGrapple()
    {
        return _cannotBeHealedWhileGrappled;
    }
    public bool ClearGrappleState()
    {
        _grappledByInstanceIDsThisTurn.Clear();
        _cannotMigrateWhileGrappled = false;
        _cannotBeHealedWhileGrappled = false;
        return true;
    }
    public int GetCannotActUntilTurn()
    {
        return _cannotActUntilTurn;
    }
    public int GetCannotBlockUntilTurn()
    {
        return _cannotBlockUntilTurn;
    }
    public int GetCannotAttackUntilTurn()
    {
        return _cannotAttackUntilTurn;
    }
    public bool CanActOnTurn(int currentTurn)  // for grappler
    {
        if(currentTurn < 0)
        {
            return false;
        }
        return currentTurn > _cannotActUntilTurn;
    }
    public bool CanBlockOnTurn(int currentTurn)
    {
        if(currentTurn < 0)
        {
            return false;
        }
        return currentTurn > _cannotBlockUntilTurn && currentTurn > _cannotActUntilTurn;
    }
    public bool ExtendCannotAttackUntilTurn(int turn)
    {
        if (turn < 0)
        {
            return false;
        }
        _cannotAttackUntilTurn = Math.Max(_cannotAttackUntilTurn, turn);
        return true;
    }
    public bool CanAttackOnTurn(int currentTurn)
    {
        if (currentTurn < 0 || currentTurn <= _cannotAttackUntilTurn)
        {
            return false;
        }
        if (IsSummoningSickOnTurn(currentTurn))
        {
            return false;
        }
        return true;
    }
    public bool IsSummoningSickOnTurn(int currentTurn)
    {
        return IsInPlay() && _enteredPlayOnTurn == currentTurn && !HasKeyword(Keywords.Haste.Name);
    }
    public bool CanPayTapCostOnTurn(int currentTurn)
    {
        if (currentTurn < 0 || !IsInPlay() || IsTapped())
        {
            return false;
        }
        if (IsSummoningSickOnTurn(currentTurn))
        {
            return false;
        }
        return true;
    }
    public CardType GetCardType()
    {
        return _cardData.CardType;
    }
    public bool IsCamoActive()
    {
        return HasKeyword(Keywords.Camo.Name) && !_camoBroken;
    }
    public bool IsCamoBroken()
    {
        return _camoBroken;
    }
    public bool BreakCamo()
    {
        if (!IsCamoActive())
        {
            return false;
        }
        _camoBroken = true;
        return true;
    }
    public bool MarkAttackedThisTurn()
    {
        if (_cardData is not DinoCardData || !IsInPlay())
        {
            return false;
        }
        _hasAttackedSinceLastUntap = true;
        return true;
    }
    public bool DidAttackThisTurn()
    {
        return _hasAttackedSinceLastUntap;
    }
    public bool DidAttackSinceLastTurn()
    {
        return _attackedSinceLastTurn;
    }
    public bool RegainCamo()
    {
        if (!HasKeyword(Keywords.Camo.Name))
        {
            return false;
        }
        _camoBroken = false;
        return true;
    }
    private void ClampCurrentHealthToMax()
    {
        if (_cardData is not DinoCardData)
        {
            return;
        }
        int maximumHealth = GetMaxHealth();
        if (_currentHealth > maximumHealth)
        {
            _currentHealth = maximumHealth;
        }
    }
    public bool SendToDeckFromHand()
    {
        if (_currentZone.Zone != CardZones.Hand)
        {
            return false;
        }
        if (_isToken)
        {
            return false;
        }
        _currentZone = new CardZoneType(CardZones.Deck, BiomeType.None);
        _faceUp = false;
        return true;
    }
}
