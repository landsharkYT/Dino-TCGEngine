public class ResponseWindow
{
    public EffectStack Effects { get; } = new EffectStack();
    public bool IsOpen { get; private set; }
    public PlayerState? PriorityPlayer { get; private set; }
    public int ConsecutivePasses { get; private set; }
    public bool HasPendingEffects()
    {
        return Effects.HasPendingEffects();
    }
    public IReadOnlyList<PendingEffect> GetPendingEffectsTopFirst()
    {
        return Effects.GetPendingEffectsTopFirst();
    }
    public bool Open(PlayerState firstPriorityPlayer)
    {
        if (firstPriorityPlayer == null)
        {
            return false;
        }

        if (IsOpen || Effects.HasPendingEffects())
        {
            return false;
        }

        IsOpen = true;
        PriorityPlayer = firstPriorityPlayer;
        ConsecutivePasses = 0;
        return true;
    }
    public bool SetPriority(PlayerState player)
    {
        if (!IsOpen || player == null)
        {
            return false;
        }

        PriorityPlayer = player;
        return true;
    }
    public bool RegisterPass()
    {
        if (!IsOpen || PriorityPlayer == null)
        {
            return false;
        }

        ConsecutivePasses++;
        return true;
    }
    public void ResetPasses()
    {
        ConsecutivePasses = 0;
    }
    public void PushEffect(PendingEffect effect)
    {
        Effects.Push(effect);
    }
    public PendingEffect? PeekEffect()
    {
        return Effects.Peek();
    }
    public PendingEffect? PopEffect()
    {
        return Effects.Pop();
    }
    public void Close()
    {
        IsOpen = false;
        PriorityPlayer = null;
        ConsecutivePasses = 0;
    }
    public bool BeginWithEffect(PendingEffect effect, PlayerState firstPriorityPlayer)
    {
        if (effect == null || firstPriorityPlayer == null)
        {
            return false;
        }
        if (IsOpen || Effects.HasPendingEffects())
        {
            return false;
        }
        Effects.Push(effect);
        IsOpen = true;
        PriorityPlayer = firstPriorityPlayer;
        ConsecutivePasses = 0;
        return true;
    }
    public bool AddEffect(PendingEffect effect, PlayerState firstPriorityPlayer)
    {
        if (effect == null || firstPriorityPlayer == null)
        {
            return false;
        }
        if (!IsOpen)
        {
            return false;
        }
        Effects.Push(effect);
        PriorityPlayer = firstPriorityPlayer;
        ConsecutivePasses = 0;
        return true;
    }
    public bool AddEffects(IReadOnlyList<PendingEffect> effects, PlayerState firstPriorityPlayer)
    {
        if (effects == null || effects.Count == 0 || firstPriorityPlayer == null)
        {
            return false;
        }
        foreach (PendingEffect effect in effects)
        {
            if (effect == null)
            {
                return false;
            }
        }
        if (!IsOpen && Effects.HasPendingEffects())
        {
            return false;
        }
        foreach (PendingEffect effect in effects)
        {
            Effects.Push(effect);
        }
        IsOpen = true;
        PriorityPlayer = firstPriorityPlayer;
        ConsecutivePasses = 0;
        return true;
    }
}
