using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WowPaperTrader.Persistence.Migrations
{
    /// <summary>
    /// One-off copy of the last 30 days of legacy raw-auction history into the aggregate tables,
    /// so price history charts are complete immediately after the aggregate read path is deployed.
    /// Uses one snapshot per UTC hour (earliest fetch wins), the US commodity market (Id 1) and the
    /// base variant (0). Hours already written by the aggregate ingestion are kept.
    /// </summary>
    public partial class BackfillAggregateHistoryFromLegacyAuctions : Migration
    {
        private const int BackfillDays = 30;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // One command per day keeps each statement well inside the command timeout and limits
            // temporary disk use. EF runs every command in the same transaction, and now() is fixed
            // for the whole transaction, so the daily windows line up exactly. Windows start on a
            // UTC hour, so no hour is split between two commands, and they run oldest first.
            for (var day = 0; day < BackfillDays; day++)
            {
                var windowStart = $"date_trunc('hour', now() - INTERVAL '{BackfillDays} days', 'UTC') + INTERVAL '{day} days'";
                var windowEnd = $"date_trunc('hour', now() - INTERVAL '{BackfillDays} days', 'UTC') + INTERVAL '{day + 1} days'";
                var isLatestDay = day == BackfillDays - 1;
                var windowFilter = isLatestDay
                    ? $"snapshot.\"FetchedAtUtc\" >= {windowStart}"
                    : $"snapshot.\"FetchedAtUtc\" >= {windowStart} AND snapshot.\"FetchedAtUtc\" < {windowEnd}";

                migrationBuilder.Sql(BackfillSql(windowFilter));
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Backfilled snapshots reuse the ingestion run of the legacy snapshot they came from.
            // Aggregate ingestion never writes legacy snapshots, so this only removes backfilled
            // hours. Their item rows are removed by the cascading foreign key.
            migrationBuilder.Sql(
                """
                DELETE FROM public."MarketSnapshots" AS market_snapshot
                USING public."CommodityAuctionSnapshots" AS legacy_snapshot
                WHERE market_snapshot."MarketId" = 1
                  AND market_snapshot."IngestionRunId" = legacy_snapshot."IngestionRunId"
                  AND market_snapshot."ObservedAtUtc" = date_trunc('hour', legacy_snapshot."FetchedAtUtc", 'UTC');
                """);
        }

        // The optional statistic columns still carry defaults from earlier migrations, so they are
        // set to NULL explicitly to match rows written by the aggregate ingestion.
        private static string BackfillSql(string windowFilter) =>
            $"""
            WITH legacy_hours AS (
                SELECT DISTINCT ON (date_trunc('hour', snapshot."FetchedAtUtc", 'UTC'))
                    snapshot."Id" AS "LegacySnapshotId",
                    date_trunc('hour', snapshot."FetchedAtUtc", 'UTC') AS "ObservedAtUtc",
                    snapshot."FetchedAtUtc",
                    snapshot."IngestionRunId",
                    snapshot."ApiEndPoint"
                FROM public."CommodityAuctionSnapshots" AS snapshot
                WHERE {windowFilter}
                ORDER BY
                    date_trunc('hour', snapshot."FetchedAtUtc", 'UTC'),
                    snapshot."FetchedAtUtc",
                    snapshot."Id"
            ),
            inserted_snapshots AS (
                INSERT INTO public."MarketSnapshots"
                    ("MarketId", "ObservedAtUtc", "FetchedAtUtc", "IngestionRunId", "ApiEndPoint")
                SELECT 1, "ObservedAtUtc", "FetchedAtUtc", "IngestionRunId", "ApiEndPoint"
                FROM legacy_hours
                ON CONFLICT ("MarketId", "ObservedAtUtc") DO NOTHING
                RETURNING "ObservedAtUtc"
            )
            INSERT INTO public."ItemMarketSnapshots"
            (
                "MarketId", "ItemId", "VariantKey", "ObservedAtUtc",
                "MinimumUnitPrice", "TotalQuantity", "ListingCount",
                "MedianUnitPrice", "P10UnitPrice", "P25UnitPrice", "P75UnitPrice", "P90UnitPrice",
                "MeanUnitPrice", "QuantityWeightedMeanUnitPrice",
                "LowerFenceUnitPrice", "UpperFenceUnitPrice", "FilterApplied",
                "FilteredListingCount", "FilteredTotalQuantity", "FilteredMinimumUnitPrice",
                "FilteredMeanUnitPrice", "FilteredQuantityWeightedMeanUnitPrice"
            )
            SELECT
                1,
                auction."ItemId",
                0,
                legacy_hours."ObservedAtUtc",
                MIN(auction."UnitPrice"),
                SUM(auction."Quantity"),
                COUNT(*),
                NULL, NULL, NULL, NULL, NULL,
                NULL, NULL,
                NULL, NULL, NULL,
                NULL, NULL, NULL,
                NULL, NULL
            FROM inserted_snapshots
            INNER JOIN legacy_hours
                ON legacy_hours."ObservedAtUtc" = inserted_snapshots."ObservedAtUtc"
            INNER JOIN public."CommodityAuctions" AS auction
                ON auction."CommodityAuctionSnapshotId" = legacy_hours."LegacySnapshotId"
            GROUP BY
                auction."ItemId",
                legacy_hours."ObservedAtUtc";
            """;
    }
}
