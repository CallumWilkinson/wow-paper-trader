using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WowPaperTrader.Application.Features.Read.GetMetadata;
using WowPaperTrader.Application.Features.Read.LowestPrice;
using WowPaperTrader.Application.Features.Read.MonthlyPriceQuantity;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Application.Features.Write.UpdateItems;
using WowPaperTrader.Persistence.ReadServices;
using WowPaperTrader.Persistence.Repositories;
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
        await using var dbContext = Db.CreateDbContext();
        
        await MarketSnapshotTestFactory.EnsureUsCommodityMarketExistsAsync(dbContext);
    }

    protected async Task<long> SaveSnapshotAsync(
        DateTime observedAtUtc,
        DateTime fetchedAtUtc,
        IReadOnlyList<CommodityAggregate> aggregates)
    {
        await using var dbContext = Db.CreateDbContext();
        
        return await MarketSnapshotTestFactory.SaveAsync(dbContext, observedAtUtc, fetchedAtUtc, aggregates);
    }

    protected async Task SaveSnapshotForMarketAsync(
        Market market,
        DateTime observedAtUtc,
        DateTime fetchedAtUtc,
        IReadOnlyList<CommodityAggregate> aggregates)
    {
        await using var dbContext = Db.CreateDbContext();

        await MarketSnapshotTestFactory.SaveForMarketAsync(dbContext, market, observedAtUtc, fetchedAtUtc, aggregates);
    }

    protected async Task SaveItemMetadataAsync(ItemMetadataRecord itemMetadata)
    {
        await using var dbContext = Db.CreateDbContext();
        var repository = new ItemMetadataRepository(dbContext, NullLogger<ItemMetadataRepository>.Instance);

        await repository.SaveItemMetaDataAsync([itemMetadata], CancellationToken.None);
    }

    protected async Task<List<long>> GetItemIdsWithoutMetadataAsync()
    {
        await using var dbContext = Db.CreateDbContext();
        var readService = new ItemIdsWithoutMetadataReadService(dbContext);

        return await readService.GetItemIdsWithoutMetadataAsync(CancellationToken.None);
    }

    protected async Task<LowestPriceResponse?> GetLowestPriceAsync(
        long itemId,
        string region,
        MarketType marketType,
        long variantKey)
    {
        await using var dbContext = Db.CreateDbContext();
        var readService = new LowestPriceReadService(dbContext);

        return await readService.GetAsync(
            itemId: itemId,
            region: region,
            marketType: marketType,
            variantKey: variantKey,
            cancellationToken: CancellationToken.None);
    }

    protected async Task<MetadataResponse?> GetMetadataAsync(
        long itemId,
        string region,
        MarketType marketType,
        long variantKey)
    {
        await using var dbContext = Db.CreateDbContext();
        var readService = new MetadataReadService(dbContext);

        return await readService.GetAsync(
            itemId: itemId,
            region: region,
            marketType: marketType,
            variantKey: variantKey,
            cancellationToken: CancellationToken.None);
    }

    protected async Task<List<PriceQuantityResponse>> GetPriceHistoryAsync(
        long itemId,
        string region,
        MarketType marketType,
        long variantKey,
        DateTime earliestFetchedAtUtc)
    {
        await using var dbContext = Db.CreateDbContext();
        var readService = new MonthlyPriceQuantityReadService(dbContext);

        return await readService.GetAsync(
            itemId: itemId,
            region: region,
            marketType: marketType,
            variantKey: variantKey,
            earliestFetchedAtUtc: earliestFetchedAtUtc,
            cancellationToken: CancellationToken.None);
    }

    protected async Task<long> CreateIngestionRunAsync()
    {
        await using var dbContext = Db.CreateDbContext();
        var repository = CreateRepository(dbContext);

        var run = await repository.CreateIngestionRunAsync(CancellationToken.None);
        return run.Id;
    }

    protected async Task MarkRunFailedAsync(long runId, Exception exception)
    {
        await using var dbContext = Db.CreateDbContext();
        var repository = CreateRepository(dbContext);
        var run = await GetIngestionRunAsync(dbContext, runId);

        await repository.MarkRunFailedAsync(run, exception);
    }

    protected async Task MarkRunCancelledAsync(long runId)
    {
        await using var dbContext = Db.CreateDbContext();
        var repository = CreateRepository(dbContext);
        var run = await GetIngestionRunAsync(dbContext, runId);

        await repository.MarkRunCancelledAsync(run);
    }

    protected async Task<SnapshotState> GetSnapshotStateAsync()
    {
        await using var dbContext = Db.CreateDbContext();
        
        var runs = await dbContext.IngestionRuns
            .AsNoTracking()
            .Select(run => new SavedRun(
                run.Id,
                run.Status,
                run.ErrorMessage))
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

    private static CommodityAuctionRepository CreateRepository(ApplicationDbContext dbContext)
    {
        return new CommodityAuctionRepository(dbContext, NullLogger<CommodityAuctionRepository>.Instance);
    }

    private static Task<IngestionRun> GetIngestionRunAsync(ApplicationDbContext dbContext, long runId)
    {
        return dbContext.IngestionRuns
            .AsNoTracking()
            .SingleAsync(run => run.Id == runId);
    }
}

