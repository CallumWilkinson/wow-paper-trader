using AwesomeAssertions.Execution;
using WowPaperTrader.Persistence.Tests.TestHelpers;

namespace WowPaperTrader.Persistence.Tests.Assertions;

public static class SnapshotStateAssertionExtensions
{
    public static SnapshotStateAssertions Should(
        this SnapshotState actual)
    {
        return new SnapshotStateAssertions(
            actual,
            AssertionChain.GetOrCreate());
    }
}