using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.OpenBankingNg;

public sealed class OpenBankingNgCanonicalAdapter : ICanonicalRailMapper<OpenBankingNgPaymentRequest, OpenBankingNgPaymentResponse>
{
    public OpenBankingNgPaymentRequest ToExternal(RailRequest canonicalRequest)
    {
        return new OpenBankingNgPaymentRequest(
            RequestId: canonicalRequest.RequestId,
            Amount: canonicalRequest.Instruction.Amount,
            Currency: canonicalRequest.Instruction.Currency,
            DebtorAccountNumber: canonicalRequest.Instruction.Debtor.Identifier,
            DebtorBankCode: canonicalRequest.Instruction.Debtor.ProviderCode,
            CreditorAccountNumber: canonicalRequest.Instruction.Creditor.Identifier,
            CreditorBankCode: canonicalRequest.Instruction.Creditor.ProviderCode,
            Narration: $"Rails payment {canonicalRequest.Instruction.InstructionId}");
    }

    public RailResponse ToCanonical(OpenBankingNgPaymentResponse externalResponse, string requestId, string railCode)
    {
        var isSuccess = externalResponse.Status.Equals("SUCCESS", StringComparison.OrdinalIgnoreCase)
            || externalResponse.Status.Equals("ACCEPTED", StringComparison.OrdinalIgnoreCase);

        return new RailResponse(
            RequestId: requestId,
            RailCode: railCode,
            ExternalReference: externalResponse.ProviderReference ?? externalResponse.RequestId,
            StatusCode: isSuccess ? "ACCP" : "RJCT",
            StatusDetail: externalResponse.Message);
    }
}

public sealed class OpenBankingNgRailAdapter : IRailAdapter
{
    private readonly IOpenBankingNgApiClient _client;
    private readonly ICanonicalRailMapper<OpenBankingNgPaymentRequest, OpenBankingNgPaymentResponse> _mapper;

    public OpenBankingNgRailAdapter(
        IOpenBankingNgApiClient client,
        ICanonicalRailMapper<OpenBankingNgPaymentRequest, OpenBankingNgPaymentResponse> mapper)
    {
        _client = client;
        _mapper = mapper;
    }

    public string RailCode => "OBNG";

    public async Task<RailResponse> SendAsync(RailRequest request, CancellationToken cancellationToken)
    {
        var externalRequest = _mapper.ToExternal(request);
        var externalResponse = await _client.CreatePaymentAsync(externalRequest, cancellationToken);
        return _mapper.ToCanonical(externalResponse, request.RequestId, RailCode);
    }
}
