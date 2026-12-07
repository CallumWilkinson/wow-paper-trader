using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;


namespace WowPaperTrader.Persistence.Repositories;

public class CommodityAuctionRepository(
    ApplicationDbContext dbContext,
    ILogger<CommodityAuctionRepository> logger)
    : ICommodityAuctionRepository
{

    public async Task<IngestionRun> CreateIngestionRunAsync(CancellationToken cancellationToken)
    {
        var run = new IngestionRun();
        dbContext.IngestionRuns.Add(run);
        await dbContext.SaveChangesAsync(cancellationToken);

        return run;
    }

    public async Task SaveMarketSnapshotAsync(
        IngestionRun run,
        IReadOnlyList<CommodityAggregate> aggregates,
        CancellationToken cancellationToken,
        DateTime observedAtUtc,
        DateTime fetchedAtUtc,
        string apiEndpoint)
    {
        var marketId = await GetUsCommodityMarketIdAsync(cancellationToken);

        if (await SkipIfSnapshotExistsAsync(run, marketId, observedAtUtc, cancellationToken))
        {
            return;
        }

        var marketSnapshot = CreateMarketSnapshot(run, marketId, aggregates, observedAtUtc, fetchedAtUtc, apiEndpoint, cancellationToken);
        
        var startingAdd = DateTime.UtcNow;
        
        logger.LogInformation("Adding to DbContext at {Time}", startingAdd);
        
        dbContext.MarketSnapshots.Add(marketSnapshot);
        
        logger.LogInformation("DbContext Add took {Seconds} Seconds",
            (DateTime.UtcNow - startingAdd).TotalSeconds);
        
        run.TransitionTo(IngestionRunStatus.Finished, DateTime.UtcNow);
        
        var startingSaveToDb = DateTime.UtcNow;
        
        logger.LogInformation("Starting SQL Write at {Time}", startingSaveToDb);
        
        await dbContext.SaveChangesAsync(cancellationToken);
        
        logger.LogInformation("SQL Write took {Seconds} Seconds",
            (DateTime.UtcNow - startingSaveToDb).TotalSeconds);
        
        logger.LogInformation(
            "Saved market observation for {ObservedAtUtc} with {Count} item aggregates.",
            observedAtUtc,
            aggregates.Count);
        
    }
    
    public async Task MarkRunFailedAsync(IngestionRun run, Exception exception)
    {
        
        var persistedRun = await ReloadRunAsync(run);
        
        if (persistedRun.Status == IngestionRunStatus.Finished)
        {
            return;
        }

        persistedRun.MarkFailed(exception, DateTime.UtcNow);

        await dbContext.SaveChangesAsync(CancellationToken.None);
        logger.LogError(exception, "Ingestion Run Failed. IngestionRunId={RunId}", run.Id);
    }

    public async Task MarkRunCancelledAsync(IngestionRun run)
    {
        var persistedRun = await ReloadRunAsync(run);
        
        if (persistedRun.Status == IngestionRunStatus.Finished)
        {
            return;
        }
        
        persistedRun.TransitionTo(IngestionRunStatus.Cancelled, DateTime.UtcNow);

        await dbContext.SaveChangesAsync(CancellationToken.None);
        logger.LogError("Ingestion Run Cancelled. RunId={RunId}", run.Id);
    }
    

    private Task<long> GetUsCommodityMarketIdAsync(CancellationToken cancellationToken)
    {
        return dbContext.Markets
            .Where(market => market.Region == "US" && market.MarketType == MarketType.Commodity)
            .Select(market => market.Id)
            .SingleAsync(cancellationToken);
    }

    private static MarketSnapshot CreateMarketSnapshot(
        IngestionRun run,
        long marketId,
        IReadOnlyList<CommodityAggregate> aggregates,
        DateTime observedAtUtc,
        DateTime fetchedAtUtc,
        string apiEndpoint,
        CancellationToken cancellationToken)
    {
        var snapshot = new MarketSnapshot(marketId, fetchedAtUtc, observedAtUtc, run.Id, apiEndpoint);

        cancellationToken.ThrowIfCancellationRequested();
            
        foreach (var aggregate in aggregates)
        {
            var itemSnapshot = ItemMarketSnapshot.FromAggregate(marketId, observedAtUtc, aggregate);
            
            snapshot.ItemMarketSnapshots.Add(itemSnapshot);
        }

        return snapshot;
    }
    
    private async Task<bool> SkipIfSnapshotExistsAsync(
        IngestionRun run,
        long marketId,
        DateTime observedAtUtc,
        CancellationToken cancellationToken)
    {
        var snapshotAlreadyExists = await dbContext.MarketSnapshots.AnyAsync(
            snapshot =>
                snapshot.MarketId == marketId &&
                snapshot.ObservedAtUtc == observedAtUtc,
            cancellationToken);

        if (!snapshotAlreadyExists)
        {
            return false;
        }

        run.TransitionTo(IngestionRunStatus.Finished, DateTime.UtcNow);
        
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Skipped market observation for {ObservedAtUtc} because it already exists.",
            observedAtUtc);

        return true;
    }
    
    private Task<IngestionRun> ReloadRunAsync(IngestionRun run)
    {
        dbContext.ChangeTracker.Clear();
        
        return dbContext.IngestionRuns.SingleAsync(
            existingRun => existingRun.Id == run.Id, CancellationToken.None);
    }

    
}