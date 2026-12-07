using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.WowApiResult;
using WowPaperTrader.Persistence.EntityMappers;

namespace WowPaperTrader.Persistence.Tests.TestHelpers;

// Temporary fixture for read services that still query the legacy raw auction tables.
public static class CommodityAuctionSnapshotTestFactory
{
    public static Task AddOlderSnapshotToDbAsync(ApplicationDbContext arrangeDbContext, DateTime olderTime)
    {
        return SaveLegacySnapshotAsync(arrangeDbContext, WowApiResultFactory.CreateOlderApiResult(olderTime));
    }

    public static Task AddNewerSnapshotToDbAsync(ApplicationDbContext arrangeDbContext, DateTime newerTime)
    {
        return SaveLegacySnapshotAsync(arrangeDbContext, WowApiResultFactory.CreateNewerApiResult(newerTime));
    }

    private static async Task SaveLegacySnapshotAsync(
        ApplicationDbContext dbContext,
        WowApiResult<AuctionSnapshot> result)
    {
        var run = new IngestionRun();
        run.TransitionTo(IngestionRunStatus.Finished, DateTime.UtcNow);
        dbContext.IngestionRuns.Add(run);
        await dbContext.SaveChangesAsync();

        var snapshot = CommodityAuctionSnapshotMapper.MapToEntity(result, run.Id);
        dbContext.CommodityAuctionSnapshots.Add(snapshot);
        await dbContext.SaveChangesAsync();
    }
}
