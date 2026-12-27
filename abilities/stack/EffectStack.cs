public class EffectStack
{
    private readonly Stack<PendingEffect> _effects = new Stack<PendingEffect>();
    public bool HasPendingEffects()
    {
        return _effects.Count > 0;
    }
    public IReadOnlyList<PendingEffect> GetPendingEffectsTopFirst()
    {
        // Stack.ToArray() returns the next effect to resolve first.
        return _effects.ToArray();
    }
    public int Count()
    {
        return _effects.Count;
    }
    public void Push(PendingEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        _effects.Push(effect);
    }
    public PendingEffect? Peek()
    {
        if(_effects.Count == 0)
        {
            return null;
        }
        return _effects.Peek();
    }
    public PendingEffect? Pop()
    {
        if(_effects.Count == 0)
        {
            return null;
        }
        return _effects.Pop();
    }
    public EffectStack(){}
}
