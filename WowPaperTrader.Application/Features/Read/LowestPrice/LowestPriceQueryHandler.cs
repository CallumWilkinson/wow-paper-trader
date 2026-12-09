using WowPaperTrader.Application.Architecture;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;

namespace WowPaperTrader.Application.Features.Read.LowestPrice;

public sealed class LowestPriceQueryHandler(ILowestPriceReadService readService) : IQueryHandler<LowestPriceQuery, LowestPriceResponse?>
{
    public async Task<LowestPriceResponse?> HandleAsync(LowestPriceQuery query, CancellationToken cancellationToken)
    {
        if (query.ItemId <= 0)
            throw new ArgumentOutOfRangeException
            (
                nameof(query.ItemId),
                "Invalid itemId"
            );

        return await readService.GetAsync(
            itemId: query.ItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base,
            cancellationToken: cancellationToken
        );
    }
    
}
