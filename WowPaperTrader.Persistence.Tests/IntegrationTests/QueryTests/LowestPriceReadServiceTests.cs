using AwesomeAssertions;
using WowPaperTrader.Application.Features.Read.LowestPrice;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Persistence.Tests.TestBases;
using WowPaperTrader.Persistence.Tests.TestFixtures;

namespace WowPaperTrader.Persistence.Tests.IntegrationTests.QueryTests;

public sealed class LowestPriceReadServiceTests(PostgreSqlIntegrationTestDbFixture db)
    : MarketSnapshotIntegrationTestBase(db)
{
    [Fact]
    public async Task Given_ItemInTwoSnapshots_When_GettingLowestPrice_Then_ReturnsLatestStoredPriceAndFetchTime()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        var olderObservationUtc = new DateTime(2026, 3, 12, 8, 0, 0, DateTimeKind.Utc);
        var latestObservationUtc = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);
        var latestFetchUtc = new DateTime(2026, 3, 12, 9, 17, 42, DateTimeKind.Utc);

        await SaveSnapshotAsync(
            observedAtUtc: olderObservationUtc,
            fetchedAtUtc: olderObservationUtc.AddMinutes(10),
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 40,
                    TotalQuantity: 15,
                    ListingCount: 2)
            ]);

        await SaveSnapshotAsync(
            observedAtUtc: latestObservationUtc,
            fetchedAtUtc: latestFetchUtc,
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 80,
                    TotalQuantity: 15,
                    ListingCount: 2)
            ]);

        // When
        var result = await GetLowestPriceAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base);

        // Then
        var expected = new LowestPriceResponse
        {
            ItemId = copperOreItemId,
            UnitPrice = 80,
            PriceTakenAtUtc = latestFetchUtc
        };
        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Given_ItemOnlyInOlderSnapshot_When_GettingLowestPrice_Then_ReturnsNull()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        const long silverleafItemId = 765;
        var olderObservationUtc = new DateTime(2026, 3, 12, 8, 0, 0, DateTimeKind.Utc);
        var latestObservationUtc = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);

        await SaveSnapshotAsync(
            observedAtUtc: olderObservationUtc,
            fetchedAtUtc: olderObservationUtc.AddMinutes(10),
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 40,
                    TotalQuantity: 15,
                    ListingCount: 2)
            ]);

        await SaveSnapshotAsync(
            observedAtUtc: latestObservationUtc,
            fetchedAtUtc: latestObservationUtc.AddMinutes(10),
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: silverleafItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 80,
                    TotalQuantity: 15,
                    ListingCount: 2)
            ]);

        // When
        var result = await GetLowestPriceAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base);

        // Then
        result.Should().BeNull();
    }

    [Fact]
    public async Task Given_NoMarketSnapshots_When_GettingLowestPrice_Then_ReturnsNull()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;

        // When
        var result = await GetLowestPriceAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base);

        // Then
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("EU", MarketType.Commodity, null)]
    [InlineData("US", MarketType.ConnectedRealm, 42L)]
    public async Task Given_NewerSnapshotInAnotherMarket_When_GettingLowestPrice_Then_ReturnsRequestedMarketPrice(
        string otherRegion,
        MarketType otherMarketType,
        long? otherConnectedRealmId)
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        var usObservationUtc = new DateTime(2026, 3, 12, 8, 0, 0, DateTimeKind.Utc);
        var usFetchUtc = new DateTime(2026, 3, 12, 8, 10, 0, DateTimeKind.Utc);
        var otherMarketObservationUtc = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);
        var otherMarketFetchUtc = new DateTime(2026, 3, 12, 9, 15, 0, DateTimeKind.Utc);
        var otherMarket = new Market(
            region: otherRegion,
            marketType: otherMarketType,
            connectedRealmId: otherConnectedRealmId,
            displayName: "Other test market");

        await SaveSnapshotAsync(
            observedAtUtc: usObservationUtc,
            fetchedAtUtc: usFetchUtc,
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 80,
                    TotalQuantity: 15,
                    ListingCount: 2)
            ]);

        await SaveSnapshotForMarketAsync(
            market: otherMarket,
            observedAtUtc: otherMarketObservationUtc,
            fetchedAtUtc: otherMarketFetchUtc,
            aggregates:
            [
                new CommodityAggregate(
                    ItemId: copperOreItemId,
                    VariantKey: VariantKeys.Base,
                    MinimumUnitPrice: 40,
                    TotalQuantity: 15,
                    ListingCount: 2)
            ]);

        // When
        var result = await GetLowestPriceAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base);

        // Then
        var expected = new LowestPriceResponse
        {
            ItemId = copperOreItemId,
            UnitPrice = 80,
            PriceTakenAtUtc = usFetchUtc
        };
        result.Should().BeEquivalentTo(expected);
    }
}
