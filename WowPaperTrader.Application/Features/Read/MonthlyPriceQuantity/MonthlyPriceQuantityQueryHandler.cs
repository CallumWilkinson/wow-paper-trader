using WowPaperTrader.Application.Architecture;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;

namespace WowPaperTrader.Application.Features.Read.MonthlyPriceQuantity;

public sealed class MonthlyPriceQuantityQueryHandler(IMonthlyPriceQuantityReadService readService): IQueryHandler<MonthlyPriceQuantityQuery, MonthlyPriceQuantityResponse>
{
    public async Task<MonthlyPriceQuantityResponse> HandleAsync(MonthlyPriceQuantityQuery query, CancellationToken cancellationToken)
    {
        if (query.ItemId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(query.ItemId),
                "Invalid itemId");
        
        return await readService.GetAsync(
            itemId: query.ItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base,
            cancellationToken: cancellationToken);
    }
}
