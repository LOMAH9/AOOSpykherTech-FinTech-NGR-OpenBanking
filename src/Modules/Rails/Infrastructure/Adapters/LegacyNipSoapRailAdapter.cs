using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters;

public sealed class LegacyNipSoapRailAdapter : IRailAdapter
{
    public string RailCode => "NIP";

    public Task<RailResponse> SendAsync(RailRequest request, CancellationToken cancellationToken)
    {
        // Anti-corruption seam for canonical -> legacy NIP/SOAP payload mapping.
        return Task.FromResult(new RailResponse(
            RequestId: request.RequestId,
            RailCode: RailCode,
            ExternalReference: $"NIP-{request.RequestId}",
            StatusCode: "ACCP",
            StatusDetail: "Accepted by legacy NIP SOAP-compatible adapter"));
    }
}
