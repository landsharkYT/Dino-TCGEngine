using System;

internal static class TestCardIDs
{
    public static Guid FromInt(int number)
    {
        if (number <= 0)
        {
            return Guid.Empty;
        }

        return Guid.Parse($"00000000-0000-0000-0000-{number:D12}");
    }
}
