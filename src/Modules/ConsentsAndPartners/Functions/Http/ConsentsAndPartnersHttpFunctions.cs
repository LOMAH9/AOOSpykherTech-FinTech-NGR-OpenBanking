using System.Net;
using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Functions.Http;

public sealed class ConsentsAndPartnersHttpFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("ConsentsAndPartnersHttpStart")]
    public async Task<HttpResponseData> StartAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "consents-partners/operations/start")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = await JsonSerializer.DeserializeAsync<StartRequest>(request.Body, JsonOptions, context.CancellationToken)
            ?? new StartRequest("unknown", "start");

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var idempotencyKey = TryGetHeader(request, "x-idempotency-key") ?? Guid.NewGuid().ToString("N");

        var command = new ConsentsAndPartnersWorkflowCommand(
            Guid.NewGuid().ToString("N"),
            payload.MerchantId,
            payload.Operation,
            correlationId,
            causationId,
            idempotencyKey);

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.ConsentsAndPartnersOrchestrators.ConsentsAndPartnersWorkflowOrchestrator),
            command,
            cancellation: context.CancellationToken);

        var response = request.CreateResponse(HttpStatusCode.Accepted);
        await response.WriteAsJsonAsync(new { InstanceId = instanceId, command.RequestId }, context.CancellationToken);
        return response;
    }

    [Function("ConsentsAndPartnersStatus")]
    public async Task<HttpResponseData> StatusAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "consents-partners/operations/status/{instanceId}")] HttpRequestData request,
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

    [Function("ConsentsAndPartnersHealth")]
    public HttpResponseData Health([HttpTrigger(AuthorizationLevel.Function, "get", Route = "consents-partners/health")] HttpRequestData request)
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

    private sealed record StartRequest(string MerchantId, string Operation);
}

