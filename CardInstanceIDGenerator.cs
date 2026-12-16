public class CardInstanceIDGenerator
{
    private long nextID = 1;
    public long GetNextID()
    {
        return nextID++;
    }
}