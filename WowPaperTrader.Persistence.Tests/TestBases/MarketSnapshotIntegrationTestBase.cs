using Microsoft.EntityFrameworkCore;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Persistence.Tests.TestFixtures;
using WowPaperTrader.Persistence.Tests.TestHelpers;

namespace WowPaperTrader.Persistence.Tests.TestBases;

public abstract class MarketSnapshotIntegrationTestBase(PostgreSqlIntegrationTestDbFixture db)
    : PostgreSqlIntegrationTestBase(db)
{
    protected const long UsCommodityMarketId = MarketSnapshotTestFactory.UsCommodityMarketId;
    
    protected const string ApiEndpoint = MarketSnapshotTestFactory.ApiEndpoint;

    protected async Task GivenUsCommodityMarketExistsAsync()
    {
        await using var dbContext = db.CreateDbContext();
        
        await MarketSnapshotTestFactory.EnsureUsCommodityMarketExistsAsync(dbContext);
    }

    protected async Task<long> SaveSnapshotAsync(
        DateTime observedAtUtc,
        DateTime fetchedAtUtc,
        IReadOnlyList<CommodityAggregate> aggregates)
    {
        await using var dbContext = db.CreateDbContext();
        
        return await MarketSnapshotTestFactory.SaveAsync(dbContext, observedAtUtc, fetchedAtUtc, aggregates);
        
    }

    protected async Task<SnapshotState> GetSnapshotStateAsync()
    {
        await using var dbContext = db.CreateDbContext();
        
        var runs = await dbContext.IngestionRuns
            .AsNoTracking()
            .Select(run => new SavedRun(
                run.Id,
                run.Status))
            .ToListAsync();
        
        var marketSnapshots = await dbContext.MarketSnapshots
            .AsNoTracking()
            .Select(snapshot => new SavedMarketSnapshot(
                snapshot.MarketId,
                snapshot.IngestionRunId,
                snapshot.ObservedAtUtc,
                snapshot.FetchedAtUtc,
                snapshot.ApiEndPoint))
            .ToListAsync();
        
        var itemSnapshots = await dbContext.ItemMarketSnapshots
            .AsNoTracking()
            .Select(snapshot => new SavedItemSnapshot(
                snapshot.MarketId,
                snapshot.ObservedAtUtc,
                snapshot.ItemId,
                snapshot.VariantKey,
                snapshot.MinimumUnitPrice,
                snapshot.TotalQuantity,
                snapshot.ListingCount))
            .ToListAsync();
        
        return new SnapshotState(runs, marketSnapshots, itemSnapshots);
     
    }
}

