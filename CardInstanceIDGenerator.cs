using System.Threading;
public sealed class CardInstanceIDGenerator
{
    private long _nextID = 0;
    public long GetNextID()
    {
        return Interlocked.Increment(ref _nextID);
    }
}