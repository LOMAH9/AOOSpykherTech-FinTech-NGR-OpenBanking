using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters;

public sealed class NpsIso20022RailAdapter : IRailAdapter
{
    public string RailCode => "NPS";

    public Task<RailResponse> SendAsync(RailRequest request, CancellationToken cancellationToken)
    {
        // Mapping seam for canonical -> ISO 20022 payment message family (e.g., pacs.008/pacs.002).
        return Task.FromResult(new RailResponse(
            RequestId: request.RequestId,
            RailCode: RailCode,
            ExternalReference: $"NPS-{request.RequestId}",
            StatusCode: "ACCP",
            StatusDetail: "Accepted by ISO 20022 rail adapter"));
    }
}
