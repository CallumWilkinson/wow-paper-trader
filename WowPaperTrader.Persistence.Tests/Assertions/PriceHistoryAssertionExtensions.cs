using AwesomeAssertions.Execution;
using WowPaperTrader.Application.Features.Read.MonthlyPriceQuantity;

namespace WowPaperTrader.Persistence.Tests.Assertions;

public static class PriceHistoryAssertionExtensions
{
    public static PriceHistoryAssertions Should(
        this List<PriceQuantityResponse> actual)
    {
        return new PriceHistoryAssertions(
            actual,
            AssertionChain.GetOrCreate());
    }
}
