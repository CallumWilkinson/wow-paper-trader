using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;

namespace WowPaperTrader.Application.Features.Read.GetMetadata;

public interface IMetadataReadService
{
    Task<MetadataResponse?> GetAsync(
        long itemId,
        string region,
        MarketType marketType,
        long variantKey,
        CancellationToken cancellationToken
    );
}