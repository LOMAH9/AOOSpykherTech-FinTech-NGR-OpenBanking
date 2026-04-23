using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Opay;

public sealed class OpayCanonicalAdapter : ICanonicalRailMapper<OpayPaymentRequest, OpayPaymentResponse>
{
    private readonly OpayApiOptions _options;

    public OpayCanonicalAdapter(Microsoft.Extensions.Options.IOptions<OpayApiOptions> options)
    {
        _options = options.Value;
    }

    public OpayPaymentRequest ToExternal(RailRequest canonicalRequest)
    {
        return new OpayPaymentRequest(
            MerchantId: _options.MerchantId,
            Reference: canonicalRequest.RequestId,
            Amount: canonicalRequest.Instruction.Amount,
            Currency: canonicalRequest.Instruction.Currency,
            PayerAccountNumber: canonicalRequest.Instruction.Debtor.Identifier,
            PayerBankCode: canonicalRequest.Instruction.Debtor.ProviderCode,
            BeneficiaryAccountNumber: canonicalRequest.Instruction.Creditor.Identifier,
            BeneficiaryBankCode: canonicalRequest.Instruction.Creditor.ProviderCode,
            Narration: $"Rails payment {canonicalRequest.Instruction.InstructionId}");
    }

    public RailResponse ToCanonical(OpayPaymentResponse externalResponse, string requestId, string railCode)
    {
        var isSuccess = externalResponse.Status.Equals("SUCCESS", StringComparison.OrdinalIgnoreCase)
            || externalResponse.Status.Equals("COMPLETED", StringComparison.OrdinalIgnoreCase);

        return new RailResponse(
            RequestId: requestId,
            RailCode: railCode,
            ExternalReference: externalResponse.TransactionId ?? externalResponse.Reference,
            StatusCode: isSuccess ? "ACCP" : "RJCT",
            StatusDetail: externalResponse.Message);
    }
}

public sealed class OpayRailAdapter : IRailAdapter
{
    private readonly IOpayApiClient _client;
    private readonly ICanonicalRailMapper<OpayPaymentRequest, OpayPaymentResponse> _mapper;

    public OpayRailAdapter(
        IOpayApiClient client,
        ICanonicalRailMapper<OpayPaymentRequest, OpayPaymentResponse> mapper)
    {
        _client = client;
        _mapper = mapper;
    }

    public string RailCode => "OPAY";

    public async Task<RailResponse> SendAsync(RailRequest request, CancellationToken cancellationToken)
    {
        var externalRequest = _mapper.ToExternal(request);
        var externalResponse = await _client.InitiatePaymentAsync(externalRequest, cancellationToken);
        return _mapper.ToCanonical(externalResponse, request.RequestId, RailCode);
    }
}
