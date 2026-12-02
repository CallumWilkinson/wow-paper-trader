using Microsoft.Extensions.Logging;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot;
using WowPaperTrader.Application.Features.Write.AuctionHouseSnapshot.WowApiResult;
using WowPaperTrader.Infrastructure.ContractMappers;
using WowPaperTrader.Infrastructure.HttpClients;

namespace WowPaperTrader.Infrastructure.Adapters;

public sealed class CommodityAuctionApiAdapter : ICommodityAuctionApiAdapter
{
    private readonly CommodityAuctionClient _auctionClient;
    
    private readonly BattleNetAuthClient _authClient;

    private readonly ILogger<CommodityAuctionApiAdapter> _logger;

    public CommodityAuctionApiAdapter(BattleNetAuthClient authClient, CommodityAuctionClient auctionClient,
        ILogger<CommodityAuctionApiAdapter> logger)
    {
        _authClient = authClient;
        _auctionClient = auctionClient;
        _logger = logger;
    }

    public async Task<WowApiResult<AuctionSnapshot>> GetCommodityAuctionsSnapshotAsync(
        CancellationToken cancellationToken)
    {
        var accessToken = await _authClient.RequestNewTokenAsync(cancellationToken);

        if (accessToken == null)
            throw new InvalidOperationException("Access token is null. OAuth token acquisition likely failed.");

        var resultWithDto = await _auctionClient.GetCommodityAuctionsAsync(accessToken, cancellationToken);

        var auctions = resultWithDto.Payload.CommodityAuctions;

        if (auctions is null || auctions.Count == 0)
            throw new InvalidDataException("Commodity auction response contains no auctions");
        if (auctions.Any(auction => auction is null || auction.Item is null))
            throw new InvalidDataException("Commodity auction response contains an invalid auction");
        
        _logger.LogInformation("Total Auctions Received: {Count}", auctions.Count);

    var resultWithAuctionSnapshot = WowApiResultMapper.MapToContract(resultWithDto);

        return resultWithAuctionSnapshot;
    }
}