public class CardInstance
{
    private cardData CardData;
    private long instanceID;
    // If fields are -1, they are unused
    private int currentHealth = -1;
    private int currentDefense = -1;
    private int currentSize = -1;
    private int currentAttack = -1;
    private int currentBiomassCost = -1;
    private List<string> currentTraits = new List<string>();
    private List<KeywordType> currentKeywords = new List<KeywordType>();
    private int currentAbilityID = -1;
    private bool isTapped = false;
    private int unearthedCounter = 0;
    private bool hasMigratedThisTurn = false;
    private List<CounterType> currentCounters = new List<CounterType>();
    private CardZoneType currentZone = new CardZoneType("deck", BiomeType.None);
    private bool faceUp = true;
    private List<CardInstance> attachedCards = new List<CardInstance>();
    private int currentArmorDamage = 0;
    private bool runnerUsedThisTurn = false;
    //private long ownerID;
    //private long controllerID;

    public CardInstance(cardData cardData, long instanceID)
    {
        this.CardData = cardData;
        this.instanceID = instanceID;
        switch (cardData)
        {
            case DinoCardData dinoCardData:
                currentHealth = dinoCardData.maxHealth;
                currentDefense = dinoCardData.maxDefense;
                currentSize = dinoCardData.size;
                currentAttack = dinoCardData.attack;
                currentBiomassCost = dinoCardData.biomassCost;
                currentTraits = new List<string>(dinoCardData.traits);
                currentKeywords = new List<KeywordType>(dinoCardData.Keywords);
                currentAbilityID = dinoCardData.abilityID;
                break;
            case EffectCardData effectCardData:
                currentBiomassCost = effectCardData.biomassCost;
                currentAbilityID = effectCardData.abilityID;
                break;
            default:
                throw new ArgumentException("Unsupported card data type");
        }
    }

    public int GetCurrentHealth() => currentHealth;
    public string GetHealthString()
    {
        if (CardData.cardType != CardType.Dino)
        {
            return "N/A";
        }
        return $"{currentHealth}/{((DinoCardData)CardData).maxHealth}";
    }
    public string GetCardName() => CardData.name;
    public int GetCurrentDefense(){
        return Math.Max(0, currentDefense - currentArmorDamage);
    }
    public int GetCurrentSize() => currentSize;
    public int GetCurrentAttack() => currentAttack;
    public int GetCurrentBiomassCost() => currentBiomassCost;
    public IReadOnlyList<string> GetCurrentTraits() => currentTraits;
    public IReadOnlyList<KeywordType> GetCurrentKeywords() => currentKeywords;
    public int GetCurrentAbilityID() => currentAbilityID;
    public int GetUnearthedCounter() => unearthedCounter;
    public bool IsTapped() => isTapped;
    public long GetInstanceID() => instanceID;
    public string GetCurrentZoneName()
    {
        return currentZone.zone;
    }
    //public long GetControllerID => controllerID;
    //public long GetOwnerID => ownerID;
//Adder for health
    public bool ModifyCurrentHealth(int amount, bool allowExceedingMax)
    {
        if(CardData is not DinoCardData dinoCardData)
        {
            return false; // Not a dino card, cannot modify health
        }
        int newHealth = currentHealth + amount;
        if (!allowExceedingMax && newHealth > dinoCardData.maxHealth)
        {
            newHealth = dinoCardData.maxHealth;
        }
        currentHealth = newHealth;
        if(currentHealth <= 0)
        {
            SendToTarpits();
        }
        return true;
    }

    public bool ModifyCurrentDefense(int amount, bool allowExceedingMax)
    {
        if (CardData is not DinoCardData dinoCardData)
        {
            return false; // Not a dino card, cannot modify defense
        }
        int newDefense = currentDefense + amount;
        if (!allowExceedingMax && newDefense > dinoCardData.maxDefense)
        {
            newDefense = dinoCardData.maxDefense;
        }
        if (newDefense < 0)
        {
            newDefense = 0;
        }
        currentDefense = newDefense;
        return true;
    }

    public bool ModifyCurrentSize(int amount)
    {
        if (CardData is not DinoCardData dinoCardData)
        {
            return false; // Not a dino card, cannot modify size
        }
        int newSize = currentSize + amount;
        if (newSize < 1)
        {
            newSize = 1;
        }
        currentSize = newSize;
        return true;
    }

    public bool ModifyCurrentAttack(int amount)
    {
        if (CardData is not DinoCardData dinoCardData)
        {
            return false; // Not a dino card, cannot modify attack
        }
        int newAttack = currentAttack + amount;
        if (newAttack < 0)
        {
            newAttack = 0;
        }
        currentAttack = newAttack;
        return true;
    }

    public bool tapCard()
    {
        if (isTapped)
        {
            return false; // Card is already tapped
        }
        isTapped = true;
        return true;
    }

    public bool untapCard()
    {
        if (!isTapped)
        {
            return false; // Card is already untapped
        }
        isTapped = false;
        return true;
    }

    public bool ResetForTurn()
    {
        isTapped = false;
        hasMigratedThisTurn = false;
        runnerUsedThisTurn = false;
        return true;
    }

    public bool removeTrait(string trait)
    {
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot remove traits
        }
        if(!Traits.isValidTrait(trait))
        {
            return false; // Trait is not valid
        }
        if(currentTraits.Contains(trait))
        {
            currentTraits.Remove(trait);
            return true;
        }
        return false; // Trait not found
    }

    public bool addTrait(string trait)
    {
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot add traits
        }
        if(!Traits.isValidTrait(trait))
        {
            return false; // Trait is not valid
        }
        if(!currentTraits.Contains(trait))
        {
            currentTraits.Add(trait);
            return true;
        }
        return false; // Trait already exists
    }

    public bool hasTrait(string trait)
    {
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot check traits
        }
        return currentTraits.Contains(trait);
    }

    public bool addKeyword(string keyword, int level)
    {
        KeywordType newKeyword = new KeywordType(keyword, level);
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot add keywords
        }
        if(!Keywords.isValidKeyword(keyword))
        {
            return false; // Keyword is not valid
        }
        if(!currentKeywords.Contains(newKeyword))
        {
            currentKeywords.Add(newKeyword);
            return true;
        }
        return false; // Keyword already exists
    }

    public bool removeKeyword(string keyword, int level)
    {
        KeywordType keywordToRemove = new KeywordType(keyword, level);
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot remove keywords
        }
        if(!Keywords.isValidKeyword(keyword))
        {
            return false; // Keyword is not valid
        }
        if(currentKeywords.Contains(keywordToRemove))
        {
            currentKeywords.Remove(keywordToRemove);
            return true;
        }
        return false; // Keyword not found
    }

    public bool hasKeyword(string keyword, int level)
    {
        KeywordType keywordToCheck = new KeywordType(keyword, level);
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot check keywords
        }
        return currentKeywords.Contains(keywordToCheck);
    }

    public bool hasKeyword(string keyword) // Overloaded method to check for keyword without level
    {
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot check keywords
        }
        return currentKeywords.Any(k => k.name.Equals(keyword, StringComparison.OrdinalIgnoreCase));
    }

    public bool incrementUnearthedCounter()
    {
        unearthedCounter++;
        currentBiomassCost = currentBiomassCost + (unearthedCounter * 2); // Increase biomass cost by 2 for each unearthed counter
        return true;
    }

    public bool resetUnearthedCounter()
    {
        unearthedCounter = 0;
        currentBiomassCost = ((DinoCardData)CardData).biomassCost; // Reset biomass cost to original
        return true;
    }

// Map is: Tundra <-> Wetlands <-> Plains <-> Scorched. You have to move in order, you cannot skip.
    public bool migrate(BiomeType newBiome)
    {
        if(CardData is not DinoCardData)
        {
            return false;
        }
        if (!Biome.isPlayableBiome(newBiome))
        {
            return false; // Cannot migrate to a non-playable biome
        }
        if (hasMigratedThisTurn)
        {
            return false; // Already migrated this turn
        }
        if(!Biome.AreAdjacent(currentZone.biome, newBiome)){
            return false;
        }
        currentZone = new CardZoneType("inplay", newBiome);
        hasMigratedThisTurn = true;
        return true;
    }

    public bool migrateWithRunner(BiomeType newBiome)
    {
        if(CardData is not DinoCardData)
        {
            return false;
        }
        if (!hasKeyword(Keywords.Runner.name))
        {
            return false;
        }
        if (runnerUsedThisTurn)
        {
            return false;
        }
        if(currentZone.zone != CardZones.InPlay)
        {
            return false;
        }
        if (isTapped)
        {
            return false;
        }
        if (!Biome.isPlayableBiome(newBiome))
        {
            return false;
        }
        if(!Biome.AreAdjacent(currentZone.biome, newBiome))
        {
            return false;
        }
        currentZone = new CardZoneType(CardZones.InPlay, newBiome);
        runnerUsedThisTurn = true;
        tapCard();
        return true;
    }
    // Check if counter exists, subtract amount if it does, remove if amount is 0, if amount bigger then existing amount, also remove.
    public bool removeCounter(string counterName, int amount)
    {
        CounterType counterToRemove = new CounterType(counterName, amount);
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot remove counters
        }
        if(!Counters.isValidCounter(counterToRemove))
        {
            return false; // Counter is not valid
        }
        var existingCounter = currentCounters.FirstOrDefault(c => c.name.Equals(counterName, StringComparison.OrdinalIgnoreCase));
        if(existingCounter != null)
        {
            if(existingCounter.amount <= amount)
            {
                currentCounters.Remove(existingCounter);
            }
            else
            {
                currentCounters.Remove(existingCounter);
                currentCounters.Add(new CounterType(counterName, existingCounter.amount - amount));
            }
            return true;
        }
        return false; // Counter not found
    }
    // Overloaded method to remove counter by CounterType only
    public bool removeCounter(CounterType counter)
    {
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot remove counters
        }
        if(!Counters.isValidCounter(counter))
        {
            return false; // Counter is not valid
        }
        var existingCounter = currentCounters.FirstOrDefault(c => c.name.Equals(counter.name, StringComparison.OrdinalIgnoreCase));
        if(existingCounter != null)
        {
            currentCounters.Remove(existingCounter);
            return true;
        }
        return false; // Counter not found
    }

    // Add counter, if it exists, add amount to existing counter, if not, add new counter
    public bool addCounter(string counterName, int amount)
    {
        if(amount <= 0)
        {
            return false;
        }
        if (CardData is not DinoCardData)
        {
            return false; // Not a dino card, cannot add counters
        }
        CounterType counterTypeToValidate = new CounterType(counterName, 1);
        if (!Counters.isValidCounter(counterTypeToValidate)){
            return false;
        }
        CounterType counterToAdd = new CounterType(counterName, amount);
        if (string.Equals(counterToAdd.name, "poison", StringComparison.OrdinalIgnoreCase) && hasKeyword("immune"))
        {
            return false; // Immune to poison
        }
        var existingCounter = currentCounters.FirstOrDefault(c => c.name.Equals(counterName, StringComparison.OrdinalIgnoreCase));
        if(existingCounter != null)
        {
            if (counterName.Equals("bleed", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            currentCounters.Remove(existingCounter);
            currentCounters.Add(new CounterType(counterName, existingCounter.amount + amount));
        }
        else
        {
            currentCounters.Add(counterToAdd);
        }
        CheckPoisonThreshold();
        return true;
    }

    public bool UpkeepCounterChecks()
    {
        if (CardData is not DinoCardData)
        {
            return false;
        }
        CounterType? bleedingCounter = currentCounters.FirstOrDefault(c => c.name.Equals("Bleed", StringComparison.OrdinalIgnoreCase));
        if (bleedingCounter is null)
        {
            return false;
        }
        ModifyCurrentHealth(-1, false);
        return true;
    }

    private bool CheckPoisonThreshold()
    {
        CounterType? poisonCounter = currentCounters.FirstOrDefault(c => c.name.Equals("Poison", StringComparison.OrdinalIgnoreCase));

    if (poisonCounter is not null && poisonCounter.amount >= 3)
    {
        SendToTarpits();
        return true;
    }
    return false;
    }

    public bool SetFaceUp()
    {
        if (faceUp)
        {
            return false;
        }
        faceUp = true;
        return true;
    }

    public bool SetFaceDown()
    {
        if (!faceUp)
        {
            return false;
        }
        faceUp = false;
        return true;
    }

    public bool SendToExile()
    {
        if(currentZone.zone == "exile")
        {
            return false;
        }
        currentZone = new CardZoneType("exile", BiomeType.None);
        currentCounters.Clear();
        currentArmorDamage = 0;
        return true;
    }

    public bool SendToTarpits()
    {
        if(currentZone.zone == "tarpits")
        {
            return false;
        }
        currentZone = new CardZoneType("tarpits", BiomeType.None);
        currentCounters.Clear();
        currentArmorDamage = 0;
        return true;
    }

    public bool SendToBiomass()
    {
        if(currentZone.zone != "hand")
        {
            return false;
        }
        currentZone = new CardZoneType("biomass", BiomeType.None);
        if(hasKeyword("double biomass")){
            SetFaceUp();
        }
        else
        {
            SetFaceDown();
        }
        untapCard();
        return true;
    }

    public bool SendToHand()
    {
        if(currentZone.zone == "hand")
        {
            return false;
        }
        currentZone = new CardZoneType("hand", BiomeType.None);
        return true;
    }

    public bool AttachCard(CardInstance card)
    {
        attachedCards.Add(card);
        return true;
    }

    public bool DetachCard()
    {
        if(attachedCards.Count == 0)
        {
            return false;
        }
        attachedCards.RemoveAt(0);
        return true;
    }

    public CardInstance? FindAttachedCard(long instanceID)
    {
        return attachedCards.FirstOrDefault(
            card => card.GetInstanceID() == instanceID
        );
    }

    public CardInstance? DetachSpecificCard(long instanceID)
    {
        int index = attachedCards.FindIndex(
            card => card.GetInstanceID() == instanceID
        );

        if (index == -1)
        {
            return null;
        }

        CardInstance card = attachedCards[index];
        attachedCards.RemoveAt(index);

        return card;
    }

    public bool DetachAllCards()
    {
        attachedCards.Clear();
        return true;
    }

    public BiomeType GetCurrentBiome()
    {
        return currentZone.biome;
    }

    public bool DinoEnterPlay(BiomeType biome)
    {
        if (CardData is not DinoCardData dinoCardData)
        {
            return false; // Not a dino card, cannot modify attack
        }
        if(biome == BiomeType.None)
        {
            return false;
        }
        currentZone = new CardZoneType("inplay", biome);
        hasMigratedThisTurn = false;
        if (!hasKeyword("Haste"))
        {
            tapCard();
        }
        return true;
    }

    public bool ApplyArmorDamage(int amount)
    {
        if(amount < 0)
        {
            return false;
        }
        if(CardData is not DinoCardData)
        {
            return false;
        }
        currentArmorDamage = Math.Min(currentDefense, currentArmorDamage + amount);
        return true;
    }

    public bool RepairArmor(int amount)
    {
        if(amount <= 0)
        {
            return false;
        }
        if(CardData is not DinoCardData)
        {
            return false;
        }
        currentArmorDamage = Math.Max(0, currentArmorDamage - amount);
        return true;
    }

    public int GetKeywordLevel(string keyword)
    {
        if(CardData is not DinoCardData)
        {
            return 0;
        }
        // Find all keywords with this name, return the highest level found,
        // or return 0 when the card does not have the keyword.
        return currentKeywords.Where(currentKeywords => currentKeywords.name.Equals(keyword, StringComparison.OrdinalIgnoreCase)).Select(currentKeyword => currentKeyword.level).DefaultIfEmpty(0).Max();
    }

    public bool hasCounter(string counterName)
    {
        if(CardData is not DinoCardData)
        {
            return false;
        }
        return currentCounters.Any(counter => counter.name.Equals(counterName, StringComparison.OrdinalIgnoreCase));
    }

    public bool CanTriggerFeeder()
    {
        if(CardData is not DinoCardData)
        {
            return false;
        }
        if (!hasKeyword(Keywords.Feeder.name))
        {
            return false;
        }
        return !IsTapped();
    }

    public bool HasUsedRunnerThisTurn()
    {
        return runnerUsedThisTurn;
    }

}