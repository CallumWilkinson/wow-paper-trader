using Dapper;
using Microsoft.EntityFrameworkCore;
using WowPaperTrader.Application.Features.Write.UpdateItems;

namespace WowPaperTrader.Persistence.ReadServices;

public sealed class ItemIdsWithoutMetadataReadService(
    ApplicationDbContext dbContext)
    : IItemIdsWithoutMetadataReadService
{
    public async Task<List<long>> GetItemIdsWithoutMetadataAsync(
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT DISTINCT ims."ItemId"
            FROM public."ItemMarketSnapshots" AS ims
            WHERE NOT EXISTS (
                SELECT 1
                FROM public."ItemMetaData" AS metadata
                WHERE metadata."ItemId" = ims."ItemId"
            );
            """;

        var connection = dbContext.Database.GetDbConnection();

        var command = new CommandDefinition(
            sql,
            cancellationToken: cancellationToken);

        var itemIds = await connection.QueryAsync<long>(command);

        return itemIds.ToList();
    }
}
