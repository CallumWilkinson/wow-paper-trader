using AwesomeAssertions;
using WowPaperTrader.Application.Features.Read.MonthlyPriceQuantity;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Persistence.Tests.TestBases;
using WowPaperTrader.Persistence.Tests.TestFixtures;

namespace WowPaperTrader.Persistence.Tests.IntegrationTests.QueryTests;

public sealed class MonthlyPriceQuantityReadServiceTests(PostgreSqlIntegrationTestDbFixture db)
    : MarketSnapshotIntegrationTestBase(db)
{
    [Fact]
    public async Task
        Given_RecentAndExpiredSnapshots_When_GettingPriceHistory_Then_ReturnsRecentPointsInFetchOrder()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        var todayUtc = DateTime.UtcNow.Date;
        var expiredObservationUtc = todayUtc.AddDays(-31);
        var olderObservationUtc = todayUtc.AddDays(-29);
        var newerObservationUtc = todayUtc.AddDays(-1);
        var olderFetchUtc = olderObservationUtc.AddMinutes(14);
        var newerFetchUtc = newerObservationUtc.AddMinutes(37);

        await SaveSnapshotAsync(
            observedAtUtc: newerObservationUtc,
            fetchedAtUtc: newerFetchUtc,
            aggregates:
            [
                new CommodityAggregate(copperOreItemId, VariantKeys.Base,
                    MinimumUnitPrice: 80, TotalQuantity: 15, ListingCount: 2)
            ]);

        await SaveSnapshotAsync(
            observedAtUtc: olderObservationUtc,
            fetchedAtUtc: olderFetchUtc,
            aggregates:
            [
                new CommodityAggregate(copperOreItemId, VariantKeys.Base,
                    MinimumUnitPrice: 50, TotalQuantity: 10, ListingCount: 1)
            ]);

        await SaveSnapshotAsync(
            observedAtUtc: expiredObservationUtc,
            fetchedAtUtc: expiredObservationUtc.AddMinutes(5),
            aggregates:
            [
                new CommodityAggregate(copperOreItemId, VariantKeys.Base,
                    MinimumUnitPrice: 30, TotalQuantity: 25, ListingCount: 3)
            ]);

        // When
        var result = await GetPriceHistoryAsync(copperOreItemId);

        // Then
        var expected = new MonthlyPriceQuantityResponse
        {
            ItemId = copperOreItemId,
            PriceQuantityResponses =
            [
                new PriceQuantityResponse { FetchedAtUtc = olderFetchUtc, LowestUnitPrice = 50, TotalQuantityPosted = 10 },
                new PriceQuantityResponse { FetchedAtUtc = newerFetchUtc, LowestUnitPrice = 80, TotalQuantityPosted = 15 }
            ]
        };
        result.Should().BeEquivalentTo(expected, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task
        Given_MultipleMarketsAndVariantsAtTheSameHour_When_GettingPriceHistory_Then_ReturnsUsBaseCommodityPoint()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        const long otherVariantKey = 42;
        var observedAtUtc = DateTime.UtcNow.Date.AddDays(-1);
        var fetchedAtUtc = observedAtUtc.AddMinutes(17);
        var europeanMarket = new Market(
            region: "EU",
            marketType: MarketType.Commodity,
            connectedRealmId: null,
            displayName: "EU Commodities");

        await SaveSnapshotAsync(
            observedAtUtc: observedAtUtc,
            fetchedAtUtc: fetchedAtUtc,
            aggregates:
            [
                new CommodityAggregate(copperOreItemId, VariantKeys.Base,
                    MinimumUnitPrice: 50, TotalQuantity: 10, ListingCount: 1),
                new CommodityAggregate(copperOreItemId, otherVariantKey,
                    MinimumUnitPrice: 90, TotalQuantity: 5, ListingCount: 1)
            ]);

        await SaveSnapshotForMarketAsync(
            market: europeanMarket,
            observedAtUtc: observedAtUtc,
            fetchedAtUtc: observedAtUtc.AddMinutes(28),
            aggregates:
            [
                new CommodityAggregate(copperOreItemId, VariantKeys.Base,
                    MinimumUnitPrice: 70, TotalQuantity: 20, ListingCount: 2)
            ]);

        // When
        var result = await GetPriceHistoryAsync(copperOreItemId);

        // Then
        var expected = new MonthlyPriceQuantityResponse
        {
            ItemId = copperOreItemId,
            PriceQuantityResponses =
            [
                new PriceQuantityResponse { FetchedAtUtc = fetchedAtUtc, LowestUnitPrice = 50, TotalQuantityPosted = 10 }
            ]
        };
        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Given_OnlyAnotherItemHasSnapshots_When_GettingPriceHistory_Then_ReturnsAnEmptyList()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        const long silverleafItemId = 765;
        var observedAtUtc = DateTime.UtcNow.Date.AddDays(-1);

        await SaveSnapshotAsync(
            observedAtUtc: observedAtUtc,
            fetchedAtUtc: observedAtUtc.AddMinutes(12),
            aggregates:
            [
                new CommodityAggregate(silverleafItemId, VariantKeys.Base,
                    MinimumUnitPrice: 60, TotalQuantity: 20, ListingCount: 2)
            ]);

        // When
        var result = await GetPriceHistoryAsync(copperOreItemId);

        // Then
        var expected = new MonthlyPriceQuantityResponse
        {
            ItemId = copperOreItemId,
            PriceQuantityResponses = []
        };
        result.Should().BeEquivalentTo(expected);
    }
}
