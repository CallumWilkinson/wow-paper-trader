using AwesomeAssertions;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Application.Features.Write.UpdateItems;
using WowPaperTrader.Persistence.Tests.TestBases;
using WowPaperTrader.Persistence.Tests.TestFixtures;

namespace WowPaperTrader.Persistence.Tests.IntegrationTests.QueryTests;

public sealed class ItemIdsWithoutMetadataReadServiceTests(PostgreSqlIntegrationTestDbFixture db)
    : MarketSnapshotIntegrationTestBase(db)
{
    [Fact]
    public async Task
        Given_HistoricalItemSnapshots_When_GettingItemIdsWithoutMetadata_Then_ReturnsEachItemWithoutMetadataOnce()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long itemInBothSnapshots = 2770;
        const long itemOnlyInOlderSnapshot = 9999;
        const long itemWithMetadata = 765;

        var olderSnapshotUtc = new DateTime(
            2026, 3, 12, 8, 0, 0, DateTimeKind.Utc);
        var newerSnapshotUtc = olderSnapshotUtc.AddHours(1);

        await SaveSnapshotAsync(
            observedAtUtc: olderSnapshotUtc,
            fetchedAtUtc: olderSnapshotUtc.AddMinutes(10),
            aggregates:
            [
                CreateAggregate(itemInBothSnapshots),
                CreateAggregate(itemOnlyInOlderSnapshot)
            ]);

        await SaveSnapshotAsync(
            observedAtUtc: newerSnapshotUtc,
            fetchedAtUtc: newerSnapshotUtc.AddMinutes(10),
            aggregates:
            [
                CreateAggregate(itemInBothSnapshots),
                CreateAggregate(itemWithMetadata)
            ]);

        await SaveItemMetadataAsync(new ItemMetadataRecord
        {
            ItemId = itemWithMetadata,
            Name = "Silverleaf",
            LastFetchedUtc = newerSnapshotUtc.AddMinutes(30)
        });

        // When
        var result = await GetItemIdsWithoutMetadataAsync();

        // Then
        long[] expectedItemIds =
        [
            itemInBothSnapshots,
            itemOnlyInOlderSnapshot
        ];

        result.Should().BeEquivalentTo(expectedItemIds);
    }

    private static CommodityAggregate CreateAggregate(long itemId)
    {
        return new CommodityAggregate(
            ItemId: itemId,
            VariantKey: 0,
            MinimumUnitPrice: 80,
            TotalQuantity: 15,
            ListingCount: 2);
    }
}
