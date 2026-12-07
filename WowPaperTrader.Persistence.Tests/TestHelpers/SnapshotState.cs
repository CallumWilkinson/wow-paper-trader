using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot;

namespace WowPaperTrader.Persistence.Tests.TestHelpers;

public sealed record SnapshotState(
    IReadOnlyList<SavedRun> Runs,
    IReadOnlyList<SavedMarketSnapshot> MarketSnapshots,
    IReadOnlyList<SavedItemSnapshot> ItemSnapshots);

public sealed record SavedRun(
    long Id,
    IngestionRunStatus Status,
    string? ErrorMessage = null);

public sealed record SavedMarketSnapshot(
    long MarketId,
    long IngestionRunId,
    DateTime ObservedAtUtc,
    DateTime FetchedAtUtc,
    string ApiEndpoint);

public sealed record SavedItemSnapshot(
    long MarketId,
    DateTime ObservedAtUtc,
    long ItemId,
    long VariantKey,
    long MinimumUnitPrice,
    long TotalQuantity,
    long ListingCount);