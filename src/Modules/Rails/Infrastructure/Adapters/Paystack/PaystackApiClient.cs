using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Paystack;

public interface IPaystackApiClient
{
    Task<PaystackTransferResponse> CreateTransferAsync(PaystackTransferRequest request, CancellationToken cancellationToken);
}

public sealed class PaystackApiClient : IPaystackApiClient
{
    private readonly HttpClient _httpClient;
    private readonly PaystackApiOptions _options;
    private readonly ILogger<PaystackApiClient> _logger;

    public PaystackApiClient(HttpClient httpClient, IOptions<PaystackApiOptions> options, ILogger<PaystackApiClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<PaystackTransferResponse> CreateTransferAsync(PaystackTransferRequest request, CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _options.TransfersPath)
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(_options.SecretKey))
        {
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.SecretKey);
        }

        var httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var payload = await httpResponse.Content.ReadFromJsonAsync<PaystackTransferResponse>(cancellationToken: cancellationToken);

        if (httpResponse.IsSuccessStatusCode)
        {
            return payload ?? new PaystackTransferResponse(request.Reference, "FAILED", "Paystack response was empty", null);
        }

        var detail = payload?.Message ?? await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogWarning(
            "Paystack API request failed. StatusCode={StatusCode} Reference={Reference} Detail={Detail}",
            (int)httpResponse.StatusCode,
            request.Reference,
            detail);

        return new PaystackTransferResponse(request.Reference, "FAILED", detail, null);
    }
}
