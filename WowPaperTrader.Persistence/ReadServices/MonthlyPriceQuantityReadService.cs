using Dapper;
using Microsoft.EntityFrameworkCore;
using WowPaperTrader.Application.Features.Read.MonthlyPriceQuantity;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;

namespace WowPaperTrader.Persistence.ReadServices;

public class MonthlyPriceQuantityReadService(ApplicationDbContext dbContext) : IMonthlyPriceQuantityReadService
{
    public async Task<MonthlyPriceQuantityResponse> GetAsync(
        long itemId,
        string region,
        MarketType marketType,
        long variantKey,
        DateTime earliestFetchedAtUtc,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT
                snapshot."FetchedAtUtc",
                item_snapshot."MinimumUnitPrice" AS "LowestUnitPrice",
                item_snapshot."TotalQuantity" AS "TotalQuantityPosted"
            FROM public."ItemMarketSnapshots" AS item_snapshot
            INNER JOIN public."MarketSnapshots" AS snapshot
                ON snapshot."MarketId" = item_snapshot."MarketId"
               AND snapshot."ObservedAtUtc" = item_snapshot."ObservedAtUtc"
            INNER JOIN public."Markets" AS market ON market."Id" = snapshot."MarketId"
            WHERE item_snapshot."ItemId" = @ItemId
              AND item_snapshot."VariantKey" = @VariantKey
              AND market."Region" = @Region
              AND market."MarketType" = @MarketType
              AND snapshot."FetchedAtUtc" >= @EarliestFetchedAtUtc
            ORDER BY snapshot."FetchedAtUtc" ASC;
            """;

        var connection = dbContext.Database.GetDbConnection();
        var command = new CommandDefinition(
            sql,
            new
            {
                ItemId = itemId,
                Region = region,
                MarketType = (int)marketType,
                VariantKey = variantKey,
                EarliestFetchedAtUtc = earliestFetchedAtUtc
            },
            cancellationToken: cancellationToken);
        var history = (await connection.QueryAsync<PriceQuantityResponse>(command)).ToList();

        return new MonthlyPriceQuantityResponse
        {
            ItemId = itemId,
            PriceQuantityResponses = history
        };
    }
}
