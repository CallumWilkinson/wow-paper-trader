using Microsoft.Extensions.Logging;
using WowPaperTrader.Application.Architecture;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.MarketAggregates.AggregateResult;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.WowApiResult;

namespace WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot;

public sealed class PostAuctionDataCommandHandler(
    ILogger<PostAuctionDataCommandHandler> logger,
    ICommodityAuctionApiAdapter auctionApiAdapter,
    ICommodityAuctionRepository repository) : ICommandHandler<PostAuctionDataCommand>
{
    public async Task HandleAsync(PostAuctionDataCommand command, CancellationToken cancellationToken)
    {
        var run = await repository.CreateIngestionRunAsync(cancellationToken);

        try
        {
            
            var result = await auctionApiAdapter.GetCommodityAuctionsSnapshotAsync(cancellationToken);
            
            Validate(result);

            var listings = result.Payload.Auctions.Select(auction => new CommodityListing(
                auction.ItemId,
                auction.Quantity,
                auction.UnitPrice
            ));

            var aggregates = MarketAggregator.Aggregate(listings);
            
            var fetchedAtUtc = result.DataReturnedAtUtc;
            
            //round down to nearest hour so I can check if a snapshot already exists for this hour
            var observedAtUtc = fetchedAtUtc.Date.AddHours(fetchedAtUtc.Hour);
            Console.WriteLine($"Before save: observed={observedAtUtc:O}, fetched={fetchedAtUtc:O}");

            await repository.SaveMarketSnapshotAsync(run, aggregates, cancellationToken, observedAtUtc, fetchedAtUtc, result.Endpoint);
            
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            try
            {
                await repository.MarkRunCancelledAsync(run);
            }
            catch (Exception statusException)
            {
                logger.LogError(statusException, "Could not mark ingestion run as cancelled.");
            }
            
            throw;
        }
        catch (Exception ex)
        {
            try
            {
                await repository.MarkRunFailedAsync(run, ex);
            }
            catch (Exception statusException)
            {
                logger.LogError(statusException, "Could not mark ingestion run as failed.");
            }
            
            throw;
        }
    }

    private static void Validate(WowApiResult<AuctionSnapshot> result)
    {
        if (result.Payload?.Auctions?.Count is null or 0)
        {
            throw new InvalidDataException("Auction snapshot is empty");
        }
        
        if (result.DataReturnedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new InvalidDataException("Auction snapshot timestamp is not in UTC");
        }
        
        if (string.IsNullOrWhiteSpace(result.Endpoint))
        {
            throw new InvalidDataException("Auction snapshot endpoint is missing");
        }
    }
    
}