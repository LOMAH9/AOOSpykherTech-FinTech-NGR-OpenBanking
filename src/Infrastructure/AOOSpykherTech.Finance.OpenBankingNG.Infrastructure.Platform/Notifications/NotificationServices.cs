using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Security;
using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Notifications;

public sealed record EmailNotificationMessage(
    string ToAddress,
    string Subject,
    string PlainTextContent,
    string? HtmlContent = null);

public sealed record SmsNotificationMessage(
    string ToPhoneNumber,
    string Content);

public interface IEmailNotificationService
{
    Task SendAsync(EmailNotificationMessage message, string correlationId, CancellationToken cancellationToken);
}

public interface ISmsNotificationService
{
    Task SendAsync(SmsNotificationMessage message, string correlationId, CancellationToken cancellationToken);
}

public sealed class NoopEmailNotificationService : IEmailNotificationService
{
    private readonly ILogger<NoopEmailNotificationService> _logger;

    public NoopEmailNotificationService(ILogger<NoopEmailNotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(EmailNotificationMessage message, string correlationId, CancellationToken cancellationToken)
    {
        _logger.LogWarning(
            "Email notification provider is disabled. CorrelationId={CorrelationId}; To={ToAddress}",
            correlationId,
            message.ToAddress);

        return Task.CompletedTask;
    }
}

public sealed class NoopSmsNotificationService : ISmsNotificationService
{
    private readonly ILogger<NoopSmsNotificationService> _logger;

    public NoopSmsNotificationService(ILogger<NoopSmsNotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(SmsNotificationMessage message, string correlationId, CancellationToken cancellationToken)
    {
        _logger.LogWarning(
            "SMS notification provider is disabled. CorrelationId={CorrelationId}; To={ToPhoneNumber}",
            correlationId,
            message.ToPhoneNumber);

        return Task.CompletedTask;
    }
}

public sealed class SendGridEmailNotificationService : IEmailNotificationService
{
    internal const string HttpClientName = "platform-sendgrid-email";
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IKeyVaultSecretProvider _keyVaultSecretProvider;
    private readonly EmailNotificationOptions _options;
    private readonly ILogger<SendGridEmailNotificationService> _logger;
    private readonly SemaphoreSlim _apiKeyLock = new(1, 1);
    private string? _cachedApiKey;

    public SendGridEmailNotificationService(
        IHttpClientFactory httpClientFactory,
        IKeyVaultSecretProvider keyVaultSecretProvider,
        IOptions<NotificationOptions> options,
        ILogger<SendGridEmailNotificationService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _keyVaultSecretProvider = keyVaultSecretProvider;
        _options = options.Value.Email;
        _logger = logger;
    }

    public async Task SendAsync(EmailNotificationMessage message, string correlationId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(message.ToAddress))
        {
            throw new ArgumentException("Recipient email address is required.", nameof(message));
        }

        var fromAddress = _options.FromAddress;
        if (string.IsNullOrWhiteSpace(fromAddress))
        {
            throw new InvalidOperationException("Notifications:Email:FromAddress must be configured for SendGrid.");
        }

        var apiKey = await ResolveApiKeyAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "SendGrid API key is not configured. Set Notifications:Email:SendGridApiKey or Notifications:Email:SendGridApiKeySecretName.");
        }

        var payload = new
        {
            from = new
            {
                email = fromAddress,
                name = _options.FromDisplayName
            },
            personalizations = new[]
            {
                new
                {
                    to = new[]
                    {
                        new
                        {
                            email = message.ToAddress
                        }
                    }
                }
            },
            subject = message.Subject,
            content = BuildContent(message)
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "mail/send");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.TryAddWithoutValidation("x-correlation-id", correlationId);
        request.Content = JsonContent.Create(payload);

        var client = _httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await SafeReadResponseBodyAsync(response, cancellationToken);
            throw new InvalidOperationException(
                $"SendGrid email dispatch failed. StatusCode={(int)response.StatusCode}; Response={responseBody}");
        }

        _logger.LogInformation(
            "Email notification dispatched via SendGrid. CorrelationId={CorrelationId}; To={ToAddress}",
            correlationId,
            message.ToAddress);
    }

    private async Task<string?> ResolveApiKeyAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_options.SendGridApiKey))
        {
            return _options.SendGridApiKey;
        }

        if (string.IsNullOrWhiteSpace(_options.SendGridApiKeySecretName))
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(_cachedApiKey))
        {
            return _cachedApiKey;
        }

        await _apiKeyLock.WaitAsync(cancellationToken);
        try
        {
            if (!string.IsNullOrWhiteSpace(_cachedApiKey))
            {
                return _cachedApiKey;
            }

            _cachedApiKey = await _keyVaultSecretProvider.GetSecretAsync(_options.SendGridApiKeySecretName, cancellationToken);
            return _cachedApiKey;
        }
        finally
        {
            _apiKeyLock.Release();
        }
    }

    private static object[] BuildContent(EmailNotificationMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.HtmlContent))
        {
            return
            [
                new
                {
                    type = "text/plain",
                    value = message.PlainTextContent
                }
            ];
        }

        return
        [
            new
            {
                type = "text/plain",
                value = message.PlainTextContent
            },
            new
            {
                type = "text/html",
                value = message.HtmlContent
            }
        ];
    }

    private static async Task<string> SafeReadResponseBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(content))
            {
                return "empty";
            }

            return content.Length > 1024 ? $"{content[..1024]}..." : content;
        }
        catch
        {
            return "unavailable";
        }
    }
}

public sealed class AzureCommunicationServicesSmsNotificationService : ISmsNotificationService
{
    internal const string HttpClientName = "platform-acs-sms";
    private static readonly TokenRequestContext TokenRequestContext = new(["https://communication.azure.com/.default"]);
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SmsNotificationOptions _options;
    private readonly TokenCredential _credential;
    private readonly ILogger<AzureCommunicationServicesSmsNotificationService> _logger;

    public AzureCommunicationServicesSmsNotificationService(
        IHttpClientFactory httpClientFactory,
        IOptions<NotificationOptions> options,
        ILogger<AzureCommunicationServicesSmsNotificationService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value.Sms;
        _credential = new DefaultAzureCredential();
        _logger = logger;
    }

    public async Task SendAsync(SmsNotificationMessage message, string correlationId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(message.ToPhoneNumber))
        {
            throw new ArgumentException("Recipient phone number is required.", nameof(message));
        }

        if (string.IsNullOrWhiteSpace(message.Content))
        {
            throw new ArgumentException("SMS content is required.", nameof(message));
        }

        if (string.IsNullOrWhiteSpace(_options.SenderPhoneNumber))
        {
            throw new InvalidOperationException("Notifications:Sms:SenderPhoneNumber must be configured for ACS SMS.");
        }

        if (string.IsNullOrWhiteSpace(_options.AzureCommunicationServicesEndpoint))
        {
            throw new InvalidOperationException("Notifications:Sms:AzureCommunicationServicesEndpoint must be configured for ACS SMS.");
        }

        var accessToken = await _credential.GetTokenAsync(TokenRequestContext, cancellationToken);
        var endpoint = _options.AzureCommunicationServicesEndpoint.TrimEnd('/');
        var requestUri = $"{endpoint}/sms?api-version=2021-03-07";

        var payload = new
        {
            from = _options.SenderPhoneNumber,
            smsRecipients = new[]
            {
                new
                {
                    to = message.ToPhoneNumber
                }
            },
            message = message.Content,
            smsSendOptions = new
            {
                enableDeliveryReport = true,
                tag = correlationId
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Token);
        request.Headers.TryAddWithoutValidation("x-correlation-id", correlationId);
        request.Content = JsonContent.Create(payload);

        var client = _httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await SafeReadResponseBodyAsync(response, cancellationToken);
            throw new InvalidOperationException(
                $"ACS SMS dispatch failed. StatusCode={(int)response.StatusCode}; Response={responseBody}");
        }

        _logger.LogInformation(
            "SMS notification dispatched via ACS. CorrelationId={CorrelationId}; To={ToPhoneNumber}",
            correlationId,
            message.ToPhoneNumber);
    }

    private static async Task<string> SafeReadResponseBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(content))
            {
                return "empty";
            }

            // Avoid returning full payloads that may contain provider-side diagnostic details.
            using var json = JsonDocument.Parse(content);
            return json.RootElement.ValueKind switch
            {
                JsonValueKind.Object => json.RootElement.TryGetProperty("message", out var message)
                    ? message.GetString() ?? "provider_message_unavailable"
                    : "provider_error",
                _ => content.Length > 256 ? $"{content[..256]}..." : content
            };
        }
        catch
        {
            return "unavailable";
        }
    }
}
