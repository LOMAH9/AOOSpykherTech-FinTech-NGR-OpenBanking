using System.Net;
using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Consents;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions.Security;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions;

public sealed class ConsentIngressFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly EntraFunctionAuthorizationGuard _authorizationGuard;

    public ConsentIngressFunctions(EntraFunctionAuthorizationGuard authorizationGuard)
    {
        _authorizationGuard = authorizationGuard;
    }

    [Function("IssueConsent")]
    public async Task<HttpResponseData> IssueConsentAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "consents")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.consent.issue",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var payload = await JsonSerializer.DeserializeAsync<IssueConsentHttpRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var command = new IssueConsentCommand(
            payload.ConsentId,
            payload.MerchantId,
            payload.PartnerId,
            payload.Scope,
            payload.ExpiresAtUtc);

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(ConsentOrchestrators.IssueConsentOrchestrator),
            command,
            cancellation: context.CancellationToken);

        var response = request.CreateResponse(HttpStatusCode.Accepted);
        await response.WriteAsJsonAsync(new { InstanceId = instanceId }, context.CancellationToken);
        return response;
    }

    [Function("RevokeConsent")]
    public async Task<HttpResponseData> RevokeConsentAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "consents/{consentId}/revoke")] HttpRequestData request,
        string consentId,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.consent.revoke",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(ConsentOrchestrators.RevokeConsentOrchestrator),
            new RevokeConsentCommand(consentId),
            cancellation: context.CancellationToken);

        var response = request.CreateResponse(HttpStatusCode.Accepted);
        await response.WriteAsJsonAsync(new { InstanceId = instanceId }, context.CancellationToken);
        return response;
    }

    [Function("RenewConsent")]
    public async Task<HttpResponseData> RenewConsentAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "consents/{consentId}/renew")] HttpRequestData request,
        string consentId,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.consent.renew",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var payload = await JsonSerializer.DeserializeAsync<RenewConsentHttpRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(ConsentOrchestrators.RenewConsentOrchestrator),
            new RenewConsentCommand(consentId, payload.NewExpiresAtUtc),
            cancellation: context.CancellationToken);

        var response = request.CreateResponse(HttpStatusCode.Accepted);
        await response.WriteAsJsonAsync(new { InstanceId = instanceId }, context.CancellationToken);
        return response;
    }

    private sealed record IssueConsentHttpRequest(
        string ConsentId,
        string MerchantId,
        string PartnerId,
        string Scope,
        DateTimeOffset ExpiresAtUtc);

    private sealed record RenewConsentHttpRequest(DateTimeOffset NewExpiresAtUtc);
}
