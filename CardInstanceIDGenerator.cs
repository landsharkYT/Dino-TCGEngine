public class CardInstanceIDGenerator
{
    private long _nextID = 1;
    public long GetNextID()
    {
        return _nextID++;
    }
}