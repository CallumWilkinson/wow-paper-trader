using Dapper;
using Microsoft.EntityFrameworkCore;
using WowPaperTrader.Application.Features.Read.LowestPrice;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;

namespace WowPaperTrader.Persistence.ReadServices;

public sealed class LowestPriceReadService : ILowestPriceReadService
{
    private readonly ApplicationDbContext _dbContext;

    public LowestPriceReadService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<LowestPriceResponse?> GetAsync(
        long itemId,
        string region,
        MarketType marketType,
        long variantKey,
        CancellationToken cancellationToken
    )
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
                snapshot."FetchedAtUtc" AS "PriceTakenAtUtc"
            FROM latest_snapshot AS snapshot
            INNER JOIN public."ItemMarketSnapshots" AS item_snapshot
                ON item_snapshot."MarketId" = snapshot."MarketId"
               AND item_snapshot."ObservedAtUtc" = snapshot."ObservedAtUtc"
            WHERE item_snapshot."ItemId" = @ItemId
              AND item_snapshot."VariantKey" = @VariantKey;
            """;

        var connection = _dbContext.Database.GetDbConnection();

        return await connection.QuerySingleOrDefaultAsync<LowestPriceResponse>(
            new CommandDefinition(
                sql,
                new
                {
                    Region = region,
                    MarketType = (int)marketType,
                    ItemId = itemId,
                    VariantKey = variantKey
                },
                cancellationToken: cancellationToken
            )
        );
    }
}
