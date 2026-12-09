using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;

namespace WowPaperTrader.Application.Features.Read.LowestPrice;

public interface ILowestPriceReadService
{
    Task<LowestPriceResponse?> GetAsync(
        long itemId,
        string region,
        MarketType marketType,
        long variantKey,
        CancellationToken cancellationToken
    );
}
