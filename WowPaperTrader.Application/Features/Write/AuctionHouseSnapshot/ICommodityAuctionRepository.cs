using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.WowApiResult;

namespace WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot;

public interface ICommodityAuctionRepository
{
    Task<IngestionRun> CreateIngestionRunAsync(CancellationToken cancellationToken);

    Task SaveMarketSnapshotAsync(
        IngestionRun run,
        IReadOnlyList<CommodityAggregate> aggregates,
        CancellationToken cancellationToken,
        DateTime observedAtUtc,
        DateTime fetchedAtUtc,
        string apiEndpoint);
    
    Task MarkRunFailedAsync(IngestionRun run, Exception exception);
    
    Task MarkRunCancelledAsync(IngestionRun run);
}