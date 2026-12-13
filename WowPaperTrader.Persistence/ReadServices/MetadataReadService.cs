using Dapper;
using Microsoft.EntityFrameworkCore;
using WowPaperTrader.Application.Features.Read.GetMetadata;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;

namespace WowPaperTrader.Persistence.ReadServices;

public sealed class MetadataReadService : IMetadataReadService
{
    private readonly ApplicationDbContext _dbContext;

    public MetadataReadService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<MetadataResponse?> GetAsync(
        long itemId,
        string region,
        MarketType marketType,
        long variantKey,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            WITH latest_snapshot AS (
                SELECT snapshot."MarketId", snapshot."ObservedAtUtc", snapshot."FetchedAtUtc"
                FROM public."MarketSnapshots" AS snapshot
                INNER JOIN public."Markets" AS market ON market."Id" = snapshot."MarketId"
                WHERE market."Region" = @Region
                  AND market."MarketType" = @MarketType
                ORDER BY snapshot."ObservedAtUtc" DESC
                LIMIT 1
            )
            SELECT
                item_snapshot."ItemId",
                item_snapshot."MinimumUnitPrice" AS "UnitPrice",
                snapshot."FetchedAtUtc" AS "PriceTakenAtUtc",

                meta."Id",
                meta."ItemId",
                meta."Name",
                meta."QualityType",
                meta."QualityName",
                meta."Level",
                meta."RequiredLevel",
                meta."ItemClassId",
                meta."ItemClassName",
                meta."ItemSubclassId",
                meta."ItemSubclassName",
                meta."ProfessionId",
                meta."ProfessionName",
                meta."ProfessionSkillLevel",
                meta."SkillDisplayString",
                meta."CraftingReagent",
                meta."InventoryType",
                meta."InventoryTypeName",
                meta."PurchasePrice",
                meta."SellPrice",
                meta."MaxCount",
                meta."IsEquippable",
                meta."IsStackable",
                meta."PurchaseQuantity",
                meta."ImageUrl",
                meta."LastFetchedUtc" AS "MetadataLastFetchedUtc"
            FROM latest_snapshot AS snapshot
            INNER JOIN public."ItemMarketSnapshots" AS item_snapshot
                ON item_snapshot."MarketId" = snapshot."MarketId"
               AND item_snapshot."ObservedAtUtc" = snapshot."ObservedAtUtc"
            LEFT JOIN public."ItemMetaData" AS meta
                ON meta."ItemId" = item_snapshot."ItemId"
            WHERE item_snapshot."ItemId" = @ItemId
              AND item_snapshot."VariantKey" = @VariantKey;
            """;

        var connection = _dbContext.Database.GetDbConnection();

        var command = new CommandDefinition(
            sql,
            new
            {
                Region = region,
                MarketType = (int)marketType,
                ItemId = itemId,
                VariantKey = variantKey
            },
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<MetadataResponse>(command);
    }
}