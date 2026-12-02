using AwesomeAssertions;
using AwesomeAssertions.Execution;
using AwesomeAssertions.Primitives;
using WowPaperTrader.Persistence.Tests.TestHelpers;

namespace WowPaperTrader.Persistence.Tests.Assertions;

public sealed class SnapshotStateAssertions(
    SnapshotState subject,
    AssertionChain assertionChain)
    : ReferenceTypeAssertions<SnapshotState, SnapshotStateAssertions>(
        subject,
        assertionChain)
{
    protected override string Identifier => "snapshot state";

    [CustomAssertion]
    public AndConstraint<SnapshotStateAssertions> Match(
        SnapshotState expected,
        string because = "",
        params object[] becauseArgs)
    {
        ((object)Subject).Should().BeEquivalentTo(
            expected,
            because,
            becauseArgs);

        return new AndConstraint<SnapshotStateAssertions>(this);
    }
}