using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Opay;

public interface IOpayApiClient
{
    Task<OpayPaymentResponse> InitiatePaymentAsync(OpayPaymentRequest request, CancellationToken cancellationToken);
}

public sealed class OpayApiClient : IOpayApiClient
{
    private readonly HttpClient _httpClient;
    private readonly OpayApiOptions _options;
    private readonly ILogger<OpayApiClient> _logger;

    public OpayApiClient(HttpClient httpClient, IOptions<OpayApiOptions> options, ILogger<OpayApiClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<OpayPaymentResponse> InitiatePaymentAsync(OpayPaymentRequest request, CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _options.PaymentsPath)
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        }

        if (!string.IsNullOrWhiteSpace(_options.MerchantId))
        {
            httpRequest.Headers.Add("X-Merchant-Id", _options.MerchantId);
        }

        var httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var payload = await httpResponse.Content.ReadFromJsonAsync<OpayPaymentResponse>(cancellationToken: cancellationToken);

        if (httpResponse.IsSuccessStatusCode)
        {
            return payload ?? new OpayPaymentResponse(request.Reference, "FAILED", "OPay response was empty", null);
        }

        var detail = payload?.Message ?? await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogWarning(
            "OPay API request failed. StatusCode={StatusCode} Reference={Reference} Detail={Detail}",
            (int)httpResponse.StatusCode,
            request.Reference,
            detail);

        return new OpayPaymentResponse(request.Reference, "FAILED", detail, null);
    }
}
