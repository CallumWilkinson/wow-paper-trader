using WowPaperTrader.Application.Features.Read.MonthlyPriceQuantity;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Persistence.Tests.Assertions;
using WowPaperTrader.Persistence.Tests.TestBases;
using WowPaperTrader.Persistence.Tests.TestFixtures;

namespace WowPaperTrader.Persistence.Tests.IntegrationTests.QueryTests;

public sealed class MonthlyPriceQuantityReadServiceTests(PostgreSqlIntegrationTestDbFixture db)
    : MarketSnapshotIntegrationTestBase(db)
{
    [Fact]
    public async Task
        Given_SnapshotsBeforeAndAfterTheCutoff_When_GettingPriceHistory_Then_ReturnsPointsSinceTheCutoffInFetchOrder()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        var cutoffUtc = new DateTime(2026, 2, 10, 0, 0, 0, DateTimeKind.Utc);
        var expiredObservationUtc = new DateTime(2026, 2, 9, 8, 0, 0, DateTimeKind.Utc);
        var olderObservationUtc = new DateTime(2026, 2, 12, 8, 0, 0, DateTimeKind.Utc);
        var newerObservationUtc = new DateTime(2026, 3, 11, 8, 0, 0, DateTimeKind.Utc);
        var olderFetchUtc = new DateTime(2026, 2, 12, 8, 14, 0, DateTimeKind.Utc);
        var newerFetchUtc = new DateTime(2026, 3, 11, 8, 37, 0, DateTimeKind.Utc);

        await SaveSnapshotAsync(
            observedAtUtc: newerObservationUtc,
            fetchedAtUtc: newerFetchUtc,
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 80,
                    TotalQuantity: 15,
                    ListingCount: 2)
            ]);

        await SaveSnapshotAsync(
            observedAtUtc: olderObservationUtc,
            fetchedAtUtc: olderFetchUtc,
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 50,
                    TotalQuantity: 10,
                    ListingCount: 1)
            ]);

        await SaveSnapshotAsync(
            observedAtUtc: expiredObservationUtc,
            fetchedAtUtc: new DateTime(2026, 2, 9, 8, 5, 0, DateTimeKind.Utc),
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 30,
                    TotalQuantity: 25,
                    ListingCount: 3)
            ]);

        // When
        var result = await GetPriceHistoryAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base,
            earliestFetchedAtUtc: cutoffUtc);

        // Then
        List<PriceQuantityResponse> expected =
        [
            new PriceQuantityResponse { FetchedAtUtc = olderFetchUtc, LowestUnitPrice = 50, TotalQuantityPosted = 10 },
            new PriceQuantityResponse { FetchedAtUtc = newerFetchUtc, LowestUnitPrice = 80, TotalQuantityPosted = 15 }
        ];
        result.Should().Match(expected);
    }

    [Fact]
    public async Task Given_SnapshotFetchedExactlyAtTheCutoff_When_GettingPriceHistory_Then_ReturnsThatSnapshot()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        var cutoffUtc = new DateTime(2026, 3, 12, 9, 17, 42, DateTimeKind.Utc);
        var observedAtUtc = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);

        await SaveSnapshotAsync(
            observedAtUtc: observedAtUtc,
            fetchedAtUtc: cutoffUtc,
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 50,
                    TotalQuantity: 10,
                    ListingCount: 1)
            ]);

        // When
        var result = await GetPriceHistoryAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base,
            earliestFetchedAtUtc: cutoffUtc);

        // Then
        List<PriceQuantityResponse> expected =
        [
            new PriceQuantityResponse { FetchedAtUtc = cutoffUtc, LowestUnitPrice = 50, TotalQuantityPosted = 10 }
        ];
        result.Should().Match(expected);
    }

    [Fact]
    public async Task Given_OtherVariantAtTheSameHour_When_GettingPriceHistory_Then_ReturnsBaseVariantPoint()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        const long otherVariantKey = 42;
        var cutoffUtc = new DateTime(2026, 3, 12, 0, 0, 0, DateTimeKind.Utc);
        var observedAtUtc = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);
        var fetchedAtUtc = new DateTime(2026, 3, 12, 9, 17, 0, DateTimeKind.Utc);

        await SaveSnapshotAsync(
            observedAtUtc: observedAtUtc,
            fetchedAtUtc: fetchedAtUtc,
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 50,
                    TotalQuantity: 10,
                    ListingCount: 1),
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: otherVariantKey,
                    MinimumUnitPrice: 90,
                    TotalQuantity: 5,
                    ListingCount: 1)
            ]);

        // When
        var result = await GetPriceHistoryAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base,
            earliestFetchedAtUtc: cutoffUtc);

        // Then
        List<PriceQuantityResponse> expected =
        [
            new PriceQuantityResponse { FetchedAtUtc = fetchedAtUtc, LowestUnitPrice = 50, TotalQuantityPosted = 10 }
        ];
        result.Should().Match(expected);
    }

    [Theory]
    [InlineData("EU", MarketType.Commodity, null)]
    [InlineData("US", MarketType.ConnectedRealm, 42L)]
    public async Task Given_SnapshotInAnotherMarketAtTheSameHour_When_GettingPriceHistory_Then_ReturnsUsCommodityPoint(
        string otherRegion,
        MarketType otherMarketType,
        long? otherConnectedRealmId)
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        var cutoffUtc = new DateTime(2026, 3, 12, 0, 0, 0, DateTimeKind.Utc);
        var observedAtUtc = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);
        var usFetchedAtUtc = new DateTime(2026, 3, 12, 9, 17, 0, DateTimeKind.Utc);
        var otherMarket = new Market(
            region: otherRegion,
            marketType: otherMarketType,
            connectedRealmId: otherConnectedRealmId,
            displayName: "Other test market");

        await SaveSnapshotAsync(
            observedAtUtc: observedAtUtc,
            fetchedAtUtc: usFetchedAtUtc,
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 50,
                    TotalQuantity: 10,
                    ListingCount: 1)
            ]);

        await SaveSnapshotForMarketAsync(
            market: otherMarket,
            observedAtUtc: observedAtUtc,
            fetchedAtUtc: new DateTime(2026, 3, 12, 9, 28, 0, DateTimeKind.Utc),
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 70,
                    TotalQuantity: 20,
                    ListingCount: 2)
            ]);

        // When
        var result = await GetPriceHistoryAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base,
            earliestFetchedAtUtc: cutoffUtc);

        // Then
        List<PriceQuantityResponse> expected =
        [
            new PriceQuantityResponse { FetchedAtUtc = usFetchedAtUtc, LowestUnitPrice = 50, TotalQuantityPosted = 10 }
        ];
        result.Should().Match(expected);
    }

    [Fact]
    public async Task Given_OnlyAnotherItemHasSnapshots_When_GettingPriceHistory_Then_ReturnsAnEmptyList()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        const long silverleafItemId = 765;
        var cutoffUtc = new DateTime(2026, 3, 12, 0, 0, 0, DateTimeKind.Utc);
        var observedAtUtc = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);

        await SaveSnapshotAsync(
            observedAtUtc: observedAtUtc,
            fetchedAtUtc: new DateTime(2026, 3, 12, 9, 12, 0, DateTimeKind.Utc),
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: silverleafItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 60,
                    TotalQuantity: 20,
                    ListingCount: 2)
            ]);

        // When
        var result = await GetPriceHistoryAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base,
            earliestFetchedAtUtc: cutoffUtc);

        // Then
        List<PriceQuantityResponse> expected = [];
        result.Should().Match(expected);
    }
}
