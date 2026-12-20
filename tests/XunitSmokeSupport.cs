using Xunit;

internal static partial class SmokeTests
{
    private static void Check(bool condition, string message)
    {
        Assert.True(condition, message);
    }
}
