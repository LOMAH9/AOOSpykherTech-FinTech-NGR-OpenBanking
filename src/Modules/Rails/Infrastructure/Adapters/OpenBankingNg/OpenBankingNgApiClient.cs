using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.OpenBankingNg;

public interface IOpenBankingNgApiClient
{
    Task<OpenBankingNgPaymentResponse> CreatePaymentAsync(OpenBankingNgPaymentRequest request, CancellationToken cancellationToken);
}

public sealed class OpenBankingNgApiClient : IOpenBankingNgApiClient
{
    private readonly HttpClient _httpClient;
    private readonly OpenBankingNgApiOptions _options;
    private readonly ILogger<OpenBankingNgApiClient> _logger;

    public OpenBankingNgApiClient(
        HttpClient httpClient,
        IOptions<OpenBankingNgApiOptions> options,
        ILogger<OpenBankingNgApiClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<OpenBankingNgPaymentResponse> CreatePaymentAsync(OpenBankingNgPaymentRequest request, CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _options.PaymentsPath)
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(_options.AccessToken))
        {
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.AccessToken);
        }

        var httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var payload = await httpResponse.Content.ReadFromJsonAsync<OpenBankingNgPaymentResponse>(cancellationToken: cancellationToken);

        if (httpResponse.IsSuccessStatusCode)
        {
            return payload ?? new OpenBankingNgPaymentResponse(request.RequestId, "FAILED", "OpenBanking.ng response was empty", null);
        }

        var detail = payload?.Message ?? await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogWarning(
            "OpenBanking.ng API request failed. StatusCode={StatusCode} RequestId={RequestId} Detail={Detail}",
            (int)httpResponse.StatusCode,
            request.RequestId,
            detail);

        return new OpenBankingNgPaymentResponse(request.RequestId, "FAILED", detail, null);
    }
}
