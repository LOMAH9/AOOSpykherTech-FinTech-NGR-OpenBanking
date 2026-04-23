using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Moniepoint;

public sealed class MoniepointCanonicalAdapter : ICanonicalRailMapper<MoniepointPaymentRequest, MoniepointPaymentResponse>
{
    public MoniepointPaymentRequest ToExternal(RailRequest canonicalRequest)
    {
        return new MoniepointPaymentRequest(
            Reference: canonicalRequest.RequestId,
            Amount: canonicalRequest.Instruction.Amount,
            Currency: canonicalRequest.Instruction.Currency,
            SourceAccountNumber: canonicalRequest.Instruction.Debtor.Identifier,
            SourceBankCode: canonicalRequest.Instruction.Debtor.ProviderCode,
            DestinationAccountNumber: canonicalRequest.Instruction.Creditor.Identifier,
            DestinationBankCode: canonicalRequest.Instruction.Creditor.ProviderCode,
            Narration: $"Rails payment {canonicalRequest.Instruction.InstructionId}");
    }

    public RailResponse ToCanonical(MoniepointPaymentResponse externalResponse, string requestId, string railCode)
    {
        var isSuccess = externalResponse.Status.Equals("SUCCESS", StringComparison.OrdinalIgnoreCase)
            || externalResponse.Status.Equals("COMPLETED", StringComparison.OrdinalIgnoreCase);

        return new RailResponse(
            RequestId: requestId,
            RailCode: railCode,
            ExternalReference: externalResponse.SessionId ?? externalResponse.Reference,
            StatusCode: isSuccess ? "ACCP" : "RJCT",
            StatusDetail: externalResponse.Message);
    }
}

public sealed class MoniepointRailAdapter : IRailAdapter
{
    private readonly IMoniepointApiClient _client;
    private readonly ICanonicalRailMapper<MoniepointPaymentRequest, MoniepointPaymentResponse> _mapper;

    public MoniepointRailAdapter(
        IMoniepointApiClient client,
        ICanonicalRailMapper<MoniepointPaymentRequest, MoniepointPaymentResponse> mapper)
    {
        _client = client;
        _mapper = mapper;
    }

    public string RailCode => "MONIEPOINT";

    public async Task<RailResponse> SendAsync(RailRequest request, CancellationToken cancellationToken)
    {
        var externalRequest = _mapper.ToExternal(request);
        var externalResponse = await _client.CreateTransferAsync(externalRequest, cancellationToken);
        return _mapper.ToCanonical(externalResponse, request.RequestId, RailCode);
    }
}
