using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Moniepoint;

public interface IMoniepointApiClient
{
    Task<MoniepointPaymentResponse> CreateTransferAsync(MoniepointPaymentRequest request, CancellationToken cancellationToken);
}

public sealed class MoniepointApiClient : IMoniepointApiClient
{
    private readonly HttpClient _httpClient;
    private readonly MoniepointApiOptions _options;
    private readonly ILogger<MoniepointApiClient> _logger;

    public MoniepointApiClient(HttpClient httpClient, IOptions<MoniepointApiOptions> options, ILogger<MoniepointApiClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<MoniepointPaymentResponse> CreateTransferAsync(MoniepointPaymentRequest request, CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _options.PaymentsPath)
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        }

        var httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var payload = await httpResponse.Content.ReadFromJsonAsync<MoniepointPaymentResponse>(cancellationToken: cancellationToken);

        if (httpResponse.IsSuccessStatusCode)
        {
            return payload ?? new MoniepointPaymentResponse(request.Reference, "FAILED", "Moniepoint response was empty", null);
        }

        var detail = payload?.Message ?? await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogWarning(
            "Moniepoint API request failed. StatusCode={StatusCode} Reference={Reference} Detail={Detail}",
            (int)httpResponse.StatusCode,
            request.Reference,
            detail);

        return new MoniepointPaymentResponse(request.Reference, "FAILED", detail, null);
    }
}
