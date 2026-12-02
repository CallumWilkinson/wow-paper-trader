using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Persistence.Repositories;

namespace WowPaperTrader.Persistence.Tests.TestHelpers;

public static class MarketSnapshotTestFactory
{
    public const long UsCommodityMarketId = 1;

    public const string ApiEndpoint = "https://example.test/auctions/commodities";

    public static async Task<long> SaveAsync(
        ApplicationDbContext dbContext,
        DateTime observedAtUtc,
        DateTime fetchedAtUtc,
        IReadOnlyList<CommodityAggregate> aggregates)
    {
        var repo = new CommodityAuctionRepository(dbContext, NullLogger<CommodityAuctionRepository>.Instance);
        
        var run = await repo.CreateIngestionRunAsync(CancellationToken.None);
        
        await repo.SaveMarketSnapshotAsync(run, aggregates, CancellationToken.None, observedAtUtc, fetchedAtUtc, ApiEndpoint);
        
        return run.Id;
    }

    public static async Task EnsureUsCommodityMarketExistsAsync(ApplicationDbContext dbContext)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
              INSERT INTO "Markets"
                  ("Id", "Region", "MarketType",
                   "ConnectedRealmId", "DisplayName")
              VALUES
                  ({UsCommodityMarketId}, 'US', 1,
                   NULL, 'US Commodities')
              ON CONFLICT ("Id") DO NOTHING;
              """);
    }
}
