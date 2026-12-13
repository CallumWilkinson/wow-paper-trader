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

        var earliestFetchedAtUtc = DateTime.UtcNow.AddDays(-30);

        var priceQuantityResponses = await readService.GetAsync(
            itemId: query.ItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base,
            earliestFetchedAtUtc: earliestFetchedAtUtc,
            cancellationToken: cancellationToken);

        return new MonthlyPriceQuantityResponse
        {
            ItemId = query.ItemId,
            PriceQuantityResponses = priceQuantityResponses
        };
    }
}
