using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Persistence.Tests.TestBases;
using WowPaperTrader.Persistence.Tests.TestFixtures;
using WowPaperTrader.Persistence.Tests.TestHelpers;
using WowPaperTrader.Persistence.Tests.Assertions;

namespace WowPaperTrader.Persistence.Tests.IntegrationTests.CommandTests;

public sealed class CommodityAuctionRepositoryTests(PostgreSqlIntegrationTestDbFixture db) : MarketSnapshotIntegrationTestBase(db)
{
    [Fact]
    public async Task GivenTwoCommodityAggregates_WhenSavingSnapshot_ThenBothAggregatesArePersisted()
    {
        //arrange
        await GivenUsCommodityMarketExistsAsync();
        
        var observedAtUtc = new DateTime(2026,12,2,4,0,0, DateTimeKind.Utc);

        var fetchedAtUtc = observedAtUtc.AddMinutes(12);

        CommodityAggregate[] aggregates =
        [
            new (
                ItemId: 2770,
                VariantKey: 0,
                MinimumUnitPrice: 50,
                TotalQuantity: 10,
                ListingCount: 1),
            new(
                ItemId: 1234,
                VariantKey: 0,
                MinimumUnitPrice: 999,
                TotalQuantity: 20,
                ListingCount: 3)
        ];

        //act
        var runId = SaveSnapshotAsync(observedAtUtc, fetchedAtUtc, aggregates);
        
        //assert
        var expected = new SnapshotState(
            Runs:
            [
                new SavedRun(await runId, IngestionRunStatus.Finished)
            ],
            MarketSnapshots:
            [
                new SavedMarketSnapshot(
                    UsCommodityMarketId,
                    await runId,
                    observedAtUtc,
                    fetchedAtUtc,
                    ApiEndpoint)
            ],
            ItemSnapshots:
            [
                new SavedItemSnapshot(
                    MarketId: UsCommodityMarketId,
                    ObservedAtUtc: observedAtUtc,
                    ItemId: 2770,
                    VariantKey: 0,
                    MinimumUnitPrice: 50,
                    TotalQuantity: 10,
                    ListingCount: 1),
                new SavedItemSnapshot(
                    MarketId: UsCommodityMarketId,
                    ObservedAtUtc: observedAtUtc,
                    ItemId: 1234,
                    VariantKey: 0,
                    MinimumUnitPrice: 999,
                    TotalQuantity: 20,
                    ListingCount: 3)
            ]);

        var actual = await GetSnapshotStateAsync();
        
        actual.Should().Match(expected);

    }
    
    [Fact]
    public async Task GivenAnExistingSnapshot_WhenSavingForTheNextHour_ThenBothHoursOfItemHistoryArePreserved()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        var firstHourUtc = new DateTime(
            2026, 11, 19, 4, 0, 0, DateTimeKind.Utc);

        var secondHourUtc = firstHourUtc.AddHours(1);

        var firstFetchUtc = firstHourUtc.AddMinutes(12);
        var secondFetchUtc = secondHourUtc.AddMinutes(12);

        var firstRunId = await SaveSnapshotAsync(
            firstHourUtc,
            firstFetchUtc,
            [
                new CommodityAggregate(
                    ItemId: 2770,
                    VariantKey: 0,
                    MinimumUnitPrice: 50,
                    TotalQuantity: 10,
                    ListingCount: 1)
            ]);

        // When
        var secondRunId = await SaveSnapshotAsync(
            secondHourUtc,
            secondFetchUtc,
            [
                new CommodityAggregate(
                    ItemId: 2770,
                    VariantKey: 0,
                    MinimumUnitPrice: 80,
                    TotalQuantity: 15,
                    ListingCount: 2)
            ]);

        // Then
        var expected = new SnapshotState(
            Runs:
            [
                new SavedRun(firstRunId, IngestionRunStatus.Finished),
                new SavedRun(secondRunId, IngestionRunStatus.Finished)
            ],
            MarketSnapshots:
            [
                new SavedMarketSnapshot(
                    UsCommodityMarketId,
                    firstRunId,
                    firstHourUtc,
                    firstFetchUtc,
                    ApiEndpoint),
                new SavedMarketSnapshot(
                    UsCommodityMarketId,
                    secondRunId,
                    secondHourUtc,
                    secondFetchUtc,
                    ApiEndpoint)
            ],
            ItemSnapshots:
            [
                new SavedItemSnapshot(
                    MarketId: UsCommodityMarketId,
                    ObservedAtUtc: firstHourUtc,
                    ItemId: 2770,
                    VariantKey: 0,
                    MinimumUnitPrice: 50,
                    TotalQuantity: 10,
                    ListingCount: 1),
                new SavedItemSnapshot(
                    MarketId: UsCommodityMarketId,
                    ItemId: 2770,
                    ObservedAtUtc: secondHourUtc,
                    VariantKey: 0,
                    MinimumUnitPrice: 80,
                    TotalQuantity: 15,
                    ListingCount: 2)
            ]);

        var actual = await GetSnapshotStateAsync();

        actual.Should().Match(expected);
    }
}