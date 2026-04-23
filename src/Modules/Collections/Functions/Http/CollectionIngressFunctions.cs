using System.Net;
using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Commands;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Contracts;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Functions;

public sealed class CollectionIngressFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("CollectionsInitiate")]
    public async Task<HttpResponseData> InitiateCollectionAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "collections/initiate")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = await JsonSerializer.DeserializeAsync<InitiateCollectionRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            var badRequest = request.CreateResponse(HttpStatusCode.BadRequest);
            await badRequest.WriteStringAsync("Request body is required.", context.CancellationToken);
            return badRequest;
        }

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var collectionId = Guid.NewGuid().ToString("N");

        var command = new InitiateCollectionCommand(
            CollectionId: collectionId,
            MerchantId: payload.MerchantId,
            Amount: payload.Amount,
            Currency: payload.Currency,
            CustomerReference: payload.CustomerReference,
            PaymentPurposeCode: payload.PaymentPurposeCode,
            RemittanceReference: payload.RemittanceReference,
            IdempotencyKey: payload.IdempotencyKey,
            ConsentId: payload.ConsentId,
            DebtorAccountNumber: payload.DebtorAccountNumber,
            DebtorBankCode: payload.DebtorBankCode,
            CreditorAccountNumber: payload.CreditorAccountNumber,
            CreditorBankCode: payload.CreditorBankCode,
            CorrelationId: correlationId,
            CausationId: causationId);

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(CollectionOrchestrators.CollectionInitiationOrchestrator),
            command,
            cancellation: context.CancellationToken);

        var accepted = request.CreateResponse(HttpStatusCode.Accepted);
        accepted.Headers.Add("x-correlation-id", correlationId);
        accepted.Headers.Add("Location", $"/api/collections/status/{instanceId}");

        await accepted.WriteAsJsonAsync(new
        {
            InstanceId = instanceId,
            CollectionId = collectionId,
            CorrelationId = correlationId,
            Status = "Accepted"
        }, context.CancellationToken);

        return accepted;
    }

    [Function("CollectionsStatus")]
    public async Task<HttpResponseData> GetStatusAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "collections/status/{instanceId}")] HttpRequestData request,
        string instanceId,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var metadata = await durableClient.GetInstanceAsync(instanceId, getInputsAndOutputs: true, cancellation: context.CancellationToken);
        if (metadata is null)
        {
            var notFound = request.CreateResponse(HttpStatusCode.NotFound);
            await notFound.WriteStringAsync("Workflow instance not found.", context.CancellationToken);
            return notFound;
        }

        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            metadata.InstanceId,
            RuntimeStatus = metadata.RuntimeStatus.ToString(),
            CreatedAt = metadata.CreatedAt,
            LastUpdatedAt = metadata.LastUpdatedAt,
        }, context.CancellationToken);

        return response;
    }

    private static string? TryGetHeader(HttpRequestData request, string name)
    {
        return request.Headers.TryGetValues(name, out var values)
            ? values.FirstOrDefault()
            : null;
    }
}
