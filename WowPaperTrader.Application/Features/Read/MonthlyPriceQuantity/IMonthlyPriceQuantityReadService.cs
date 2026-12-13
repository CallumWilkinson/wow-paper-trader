using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;

namespace WowPaperTrader.Application.Features.Read.MonthlyPriceQuantity;

public interface IMonthlyPriceQuantityReadService
{
    Task<MonthlyPriceQuantityResponse> GetAsync(
        long itemId,
        string region,
        MarketType marketType,
        long variantKey,
        CancellationToken cancellationToken);
}
