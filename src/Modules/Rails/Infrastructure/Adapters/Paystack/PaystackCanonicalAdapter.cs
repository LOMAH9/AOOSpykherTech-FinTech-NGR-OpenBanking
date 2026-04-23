using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Paystack;

public sealed class PaystackCanonicalAdapter : ICanonicalRailMapper<PaystackTransferRequest, PaystackTransferResponse>
{
    private readonly PaystackApiOptions _options;

    public PaystackCanonicalAdapter(IOptions<PaystackApiOptions> options)
    {
        _options = options.Value;
    }

    public PaystackTransferRequest ToExternal(RailRequest canonicalRequest)
    {
        var recipient = $"{canonicalRequest.Instruction.Creditor.ProviderCode}:{canonicalRequest.Instruction.Creditor.Identifier}";
        return new PaystackTransferRequest(
            Reference: canonicalRequest.RequestId,
            Amount: canonicalRequest.Instruction.Amount,
            Currency: canonicalRequest.Instruction.Currency,
            Source: _options.Source,
            Recipient: recipient,
            Reason: $"Rails payment {canonicalRequest.Instruction.InstructionId}");
    }

    public RailResponse ToCanonical(PaystackTransferResponse externalResponse, string requestId, string railCode)
    {
        var isSuccess = externalResponse.Status.Equals("SUCCESS", StringComparison.OrdinalIgnoreCase)
            || externalResponse.Status.Equals("PENDING", StringComparison.OrdinalIgnoreCase);

        return new RailResponse(
            RequestId: requestId,
            RailCode: railCode,
            ExternalReference: externalResponse.TransferCode ?? externalResponse.Reference,
            StatusCode: isSuccess ? "ACCP" : "RJCT",
            StatusDetail: externalResponse.Message);
    }
}

public sealed class PaystackRailAdapter : IRailAdapter
{
    private readonly IPaystackApiClient _client;
    private readonly ICanonicalRailMapper<PaystackTransferRequest, PaystackTransferResponse> _mapper;

    public PaystackRailAdapter(
        IPaystackApiClient client,
        ICanonicalRailMapper<PaystackTransferRequest, PaystackTransferResponse> mapper)
    {
        _client = client;
        _mapper = mapper;
    }

    public string RailCode => "PAYSTACK";

    public async Task<RailResponse> SendAsync(RailRequest request, CancellationToken cancellationToken)
    {
        var externalRequest = _mapper.ToExternal(request);
        var externalResponse = await _client.CreateTransferAsync(externalRequest, cancellationToken);
        return _mapper.ToCanonical(externalResponse, request.RequestId, RailCode);
    }
}
