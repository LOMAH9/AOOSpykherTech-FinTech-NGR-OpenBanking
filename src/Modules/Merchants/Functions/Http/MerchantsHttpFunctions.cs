using System.Net;
using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Health;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Functions.Http;

public sealed class MerchantsHttpFunctions : HealthCheckFunction
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("MerchantsHttpStart")]
    public async Task<HttpResponseData> StartAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "merchants/operations/start")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        return await StartOnboardingInternalAsync(request, durableClient, context);
    }

    [Function("MerchantsOnboardingStart")]
    public async Task<HttpResponseData> StartOnboardingAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "merchants/onboarding/start")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        return await StartOnboardingInternalAsync(request, durableClient, context);
    }

    private static async Task<HttpResponseData> StartOnboardingInternalAsync(
        HttpRequestData request,
        DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = await JsonSerializer.DeserializeAsync<StartRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        if (payload.Documents is null || payload.Documents.Count == 0)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var idempotencyKey = TryGetHeader(request, "x-idempotency-key") ?? Guid.NewGuid().ToString("N");
        var onboardingId = payload.OnboardingId ?? Guid.NewGuid().ToString("N");
        var merchantId = payload.MerchantId ?? Guid.NewGuid().ToString("N");

        var command = new StartMerchantOnboardingCommand(
            onboardingId,
            merchantId,
            new MerchantIdentityData(
                payload.Identity.LegalEntityName,
                payload.Identity.RcNumber,
                payload.Identity.Tin,
                payload.Identity.Bvn,
                payload.Identity.Nin,
                payload.Identity.ContactEmail,
                payload.Identity.ContactPhone,
                payload.Identity.RegisteredAddress,
                payload.Identity.MerchantCategoryCode),
            new MerchantSettlementProfile(
                payload.Settlement.AccountNumber,
                payload.Settlement.BankCode,
                payload.Settlement.AccountName),
            payload.Documents.Select(d => new MerchantOnboardingDocument(d.DocumentType, d.DocumentReference, d.Checksum)).ToArray(),
            payload.InitiatedBy,
            correlationId,
            causationId,
            idempotencyKey);

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.MerchantsOrchestrators.MerchantOnboardingOrchestrator),
            command,
            cancellation: context.CancellationToken);

        var response = request.CreateResponse(HttpStatusCode.Accepted);
        await response.WriteAsJsonAsync(new { InstanceId = instanceId, command.OnboardingId, command.MerchantId }, context.CancellationToken);
        return response;
    }

    [Function("MerchantsStatus")]
    public async Task<HttpResponseData> StatusAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "merchants/operations/status/{instanceId}")] HttpRequestData request,
        string instanceId,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var metadata = await durableClient.GetInstanceAsync(instanceId, getInputsAndOutputs: true, cancellation: context.CancellationToken);
        if (metadata is null)
        {
            return request.CreateResponse(HttpStatusCode.NotFound);
        }

        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            metadata.InstanceId,
            Status = metadata.RuntimeStatus.ToString(),
            metadata.CreatedAt,
            metadata.LastUpdatedAt
        }, context.CancellationToken);
        return response;
    }

    [Function("MerchantsHealth")]
    public HttpResponseData Health([HttpTrigger(AuthorizationLevel.Function, "get", Route = "merchants/health")] HttpRequestData request)
    {
        var response = request.CreateResponse(HttpStatusCode.OK);
        response.WriteString("ok");
        return response;
    }

    private static string? TryGetHeader(HttpRequestData request, string headerName)
    {
        return request.Headers.TryGetValues(headerName, out var values)
            ? values.FirstOrDefault()
            : null;
    }

    private sealed record StartRequest(
        string? OnboardingId,
        string? MerchantId,
        IdentityPayload Identity,
        SettlementPayload Settlement,
        IReadOnlyCollection<DocumentPayload> Documents,
        string InitiatedBy);

    private sealed record IdentityPayload(
        string LegalEntityName,
        string RcNumber,
        string Tin,
        string Bvn,
        string? Nin,
        string ContactEmail,
        string ContactPhone,
        string RegisteredAddress,
        string MerchantCategoryCode);

    private sealed record SettlementPayload(
        string AccountNumber,
        string BankCode,
        string AccountName);

    private sealed record DocumentPayload(
        string DocumentType,
        string DocumentReference,
        string Checksum);
}
