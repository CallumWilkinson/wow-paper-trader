using AwesomeAssertions;
using WowPaperTrader.Application.Features.Read.GetMetadata;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Application.Features.Write.UpdateItems;
using WowPaperTrader.Persistence.Tests.TestBases;
using WowPaperTrader.Persistence.Tests.TestFixtures;

namespace WowPaperTrader.Persistence.Tests.IntegrationTests.QueryTests;

public sealed class MetadataReadServiceTests(PostgreSqlIntegrationTestDbFixture db)
    : MarketSnapshotIntegrationTestBase(db)
{
    [Fact]
    public async Task
        Given_ItemWithMetadataInTwoSnapshots_When_GettingMetadata_Then_ReturnsLatestPriceFetchTimeAndMetadata()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        var olderObservationUtc = new DateTime(2026, 3, 12, 8, 0, 0, DateTimeKind.Utc);
        var latestObservationUtc = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);
        var latestFetchUtc = new DateTime(2026, 3, 12, 9, 17, 42, DateTimeKind.Utc);
        var metadataFetchedUtc = new DateTime(2026, 3, 1, 12, 30, 0, DateTimeKind.Utc);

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

        await SaveItemMetadataAsync(new ItemMetadataRecord
        {
            ItemId = copperOreItemId,
            Name = "Copper Ore",
            QualityType = "COMMON",
            QualityName = "Common",
            Level = 10,
            RequiredLevel = 0,
            ItemClassId = 7,
            ItemClassName = "Trade Goods",
            ItemSubclassId = 7,
            ItemSubclassName = "Metal & Stone",
            ProfessionId = 186,
            ProfessionName = "Mining",
            ProfessionSkillLevel = 1,
            SkillDisplayString = "Mining (1)",
            CraftingReagent = "Blacksmithing, Engineering",
            InventoryType = null,
            InventoryTypeName = null,
            PurchasePrice = null,
            SellPrice = 25,
            MaxCount = 1000,
            IsEquippable = false,
            IsStackable = true,
            PurchaseQuantity = null,
            ImageUrl = "https://example.test/icons/copper-ore.jpg",
            LastFetchedUtc = metadataFetchedUtc
        });

        // When
        var result = await GetMetadataAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base);

        // Then
        var expected = new MetadataResponse
        {
            ItemId = copperOreItemId,
            UnitPrice = 80,
            PriceTakenAtUtc = latestFetchUtc,
            Name = "Copper Ore",
            QualityType = "COMMON",
            QualityName = "Common",
            Level = 10,
            RequiredLevel = 0,
            ItemClassId = 7,
            ItemClassName = "Trade Goods",
            ItemSubclassId = 7,
            ItemSubclassName = "Metal & Stone",
            ProfessionId = 186,
            ProfessionName = "Mining",
            ProfessionSkillLevel = 1,
            SkillDisplayString = "Mining (1)",
            CraftingReagent = "Blacksmithing, Engineering",
            InventoryType = null,
            InventoryTypeName = null,
            PurchasePrice = null,
            SellPrice = 25,
            MaxCount = 1000,
            IsEquippable = false,
            IsStackable = true,
            PurchaseQuantity = null,
            ImageUrl = "https://example.test/icons/copper-ore.jpg",
            MetadataLastFetchedUtc = metadataFetchedUtc
        };
        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Given_ItemOnlyInOlderSnapshot_When_GettingMetadata_Then_ReturnsNull()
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
                    MinimumUnitPrice: 60,
                    TotalQuantity: 20,
                    ListingCount: 3)
            ]);

        await SaveItemMetadataAsync(new ItemMetadataRecord
        {
            ItemId = copperOreItemId,
            Name = "Copper Ore",
            LastFetchedUtc = new DateTime(2026, 3, 1, 12, 30, 0, DateTimeKind.Utc)
        });

        // When
        var result = await GetMetadataAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base);

        // Then
        result.Should().BeNull();
    }

    [Fact]
    public async Task Given_ItemPriceWithoutMetadata_When_GettingMetadata_Then_ReturnsPriceWithMetadataAsNull()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;
        var observedAtUtc = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);
        var fetchedAtUtc = new DateTime(2026, 3, 12, 9, 17, 42, DateTimeKind.Utc);

        await SaveSnapshotAsync(
            observedAtUtc: observedAtUtc,
            fetchedAtUtc: fetchedAtUtc,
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
        var result = await GetMetadataAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base);

        // Then
        var expected = new MetadataResponse
        {
            ItemId = copperOreItemId,
            UnitPrice = 80,
            PriceTakenAtUtc = fetchedAtUtc,
            Name = string.Empty,
            QualityType = null,
            QualityName = null,
            Level = 0,
            RequiredLevel = 0,
            ItemClassId = null,
            ItemClassName = null,
            ItemSubclassId = null,
            ItemSubclassName = null,
            ProfessionId = null,
            ProfessionName = null,
            ProfessionSkillLevel = null,
            SkillDisplayString = null,
            CraftingReagent = null,
            InventoryType = null,
            InventoryTypeName = null,
            PurchasePrice = null,
            SellPrice = null,
            MaxCount = null,
            IsEquippable = false,
            IsStackable = false,
            PurchaseQuantity = null,
            ImageUrl = null,
            MetadataLastFetchedUtc = default
        };
        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Given_NoMarketSnapshots_When_GettingMetadata_Then_ReturnsNull()
    {
        // Given
        await GivenUsCommodityMarketExistsAsync();

        const long copperOreItemId = 2770;

        await SaveItemMetadataAsync(new ItemMetadataRecord
        {
            ItemId = copperOreItemId,
            Name = "Copper Ore",
            LastFetchedUtc = new DateTime(2026, 3, 1, 12, 30, 0, DateTimeKind.Utc)
        });

        // When
        var result = await GetMetadataAsync(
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
    public async Task Given_NewerSnapshotInAnotherMarket_When_GettingMetadata_Then_ReturnsRequestedMarketPrice(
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
        var result = await GetMetadataAsync(
            itemId: copperOreItemId,
            region: "US",
            marketType: MarketType.Commodity,
            variantKey: VariantKeys.Base);

        // Then
        var expected = new MetadataResponse
        {
            ItemId = copperOreItemId,
            UnitPrice = 80,
            PriceTakenAtUtc = usFetchUtc
        };
        result.Should().BeEquivalentTo(expected);
    }
}
