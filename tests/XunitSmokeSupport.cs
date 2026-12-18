using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

internal static partial class SmokeTests
{
    private static void Check(bool condition, string message)
    {
        Assert.True(condition, message);
    }
}
