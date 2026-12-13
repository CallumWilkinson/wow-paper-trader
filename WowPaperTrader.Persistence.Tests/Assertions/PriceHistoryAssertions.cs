using AwesomeAssertions;
using AwesomeAssertions.Execution;
using AwesomeAssertions.Primitives;
using WowPaperTrader.Application.Features.Read.MonthlyPriceQuantity;

namespace WowPaperTrader.Persistence.Tests.Assertions;

public sealed class PriceHistoryAssertions(
    List<PriceQuantityResponse> subject,
    AssertionChain assertionChain)
    : ReferenceTypeAssertions<List<PriceQuantityResponse>, PriceHistoryAssertions>(
        subject,
        assertionChain)
{
    protected override string Identifier => "price history";

    [CustomAssertion]
    public AndConstraint<PriceHistoryAssertions> Match(
        List<PriceQuantityResponse> expected,
        string because = "",
        params object[] becauseArgs)
    {
        ((object)Subject).Should().BeEquivalentTo(
            expected,
            options => options.WithStrictOrdering(),
            because,
            becauseArgs);

        return new AndConstraint<PriceHistoryAssertions>(this);
    }
}
