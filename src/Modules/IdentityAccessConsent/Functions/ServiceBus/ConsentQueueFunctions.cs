using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Consents;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions;

public sealed class ConsentQueueFunctions
{
    [Function("IdentityAccessConsentInboundQueue")]
    public async Task ProcessInboundAsync(
        [ServiceBusTrigger("identity-access-consent-inbound", Connection = "ServiceBusConnection")] string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var envelope = JsonSerializer.Deserialize<IdentityQueueEnvelope>(message);
        switch (envelope?.Operation?.Trim().ToLowerInvariant())
        {
            case "initiate-auth-challenge":
            {
                var authPayload = envelope.Payload.Deserialize<AuthenticationQueueMessage>();
                if (authPayload is null)
                {
                    return;
                }

                await durableClient.ScheduleNewOrchestrationInstanceAsync(
                    nameof(IdentityAuthenticationOrchestrators.InitiateAuthenticationChallengeOrchestrator),
                    new InitiateAuthenticationChallengeCommand(
                        authPayload.Username,
                        authPayload.Password,
                        authPayload.PreferredFactor,
                        authPayload.DeviceFingerprint,
                        authPayload.CorrelationId ?? Guid.NewGuid().ToString("N"),
                        authPayload.CausationId ?? Guid.NewGuid().ToString("N"),
                        authPayload.IdempotencyKey ?? Guid.NewGuid().ToString("N")),
                    cancellation: context.CancellationToken);
                break;
            }
            case "initiate-stepup-challenge":
            {
                var stepUpPayload = envelope.Payload.Deserialize<StepUpQueueMessage>();
                if (stepUpPayload is null)
                {
                    return;
                }

                await durableClient.ScheduleNewOrchestrationInstanceAsync(
                    nameof(IdentityAuthenticationOrchestrators.InitiateStepUpAuthenticationChallengeOrchestrator),
                    new InitiateStepUpAuthenticationChallengeCommand(
                        stepUpPayload.UserId,
                        stepUpPayload.PreferredFactor,
                        stepUpPayload.DeviceFingerprint,
                        stepUpPayload.CorrelationId ?? Guid.NewGuid().ToString("N"),
                        stepUpPayload.CausationId ?? Guid.NewGuid().ToString("N"),
                        stepUpPayload.IdempotencyKey ?? Guid.NewGuid().ToString("N")),
                    cancellation: context.CancellationToken);
                break;
            }
            default:
            {
                var payload = JsonSerializer.Deserialize<IssueConsentQueueMessage>(message) ?? new IssueConsentQueueMessage(
                    Guid.NewGuid().ToString("N"),
                    "queue-merchant",
                    "queue-partner",
                    "accounts.read",
                    DateTimeOffset.UtcNow.AddDays(90));

                await durableClient.ScheduleNewOrchestrationInstanceAsync(
                    nameof(ConsentOrchestrators.IssueConsentOrchestrator),
                    new IssueConsentCommand(payload.ConsentId, payload.MerchantId, payload.PartnerId, payload.Scope, payload.ExpiresAtUtc),
                    cancellation: context.CancellationToken);
                break;
            }
        }
    }

    private sealed record IdentityQueueEnvelope(string Operation, JsonElement Payload);

    private sealed record IssueConsentQueueMessage(
        string ConsentId,
        string MerchantId,
        string PartnerId,
        string Scope,
        DateTimeOffset ExpiresAtUtc);

    private sealed record AuthenticationQueueMessage(
        string Username,
        string Password,
        string? PreferredFactor,
        string? DeviceFingerprint,
        string? CorrelationId,
        string? CausationId,
        string? IdempotencyKey);

    private sealed record StepUpQueueMessage(
        string UserId,
        string? PreferredFactor,
        string? DeviceFingerprint,
        string? CorrelationId,
        string? CausationId,
        string? IdempotencyKey);
}
