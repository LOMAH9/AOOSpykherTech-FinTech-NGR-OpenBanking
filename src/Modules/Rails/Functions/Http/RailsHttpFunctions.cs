using System.Net;
using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Application.Routing;
using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Functions.Http;

public sealed class RailsHttpFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IMediator _mediator;

    public RailsHttpFunctions(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function("RailsHttpStart")]
    public async Task<HttpResponseData> StartAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "rails/operations/start")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = await JsonSerializer.DeserializeAsync<StartRailDispatchRequest>(request.Body, JsonOptions, context.CancellationToken);

        var routingContext = payload is null
            ? new RoutingContext("NG", "NGN", true, true)
            : new RoutingContext(payload.Country, payload.Currency, payload.RealTimeRequired, payload.LegacyFallbackAllowed);

        var instruction = payload is null
            ? new PaymentInstruction(
                Guid.NewGuid().ToString("N"),
                1000m,
                "NGN",
                new AccountReference("NUBAN", "0123456789", "999"),
                new AccountReference("NUBAN", "1234567890", "011"))
            : new PaymentInstruction(
                Guid.NewGuid().ToString("N"),
                payload.Amount,
                payload.Currency,
                new AccountReference("NUBAN", payload.DebtorAccountNumber, payload.DebtorBankCode),
                new AccountReference("NUBAN", payload.CreditorAccountNumber, payload.CreditorBankCode));

        var command = new RoutePaymentCommand(
            RequestId: Guid.NewGuid().ToString("N"),
            RoutingContext: routingContext,
            Instruction: instruction,
            CorrelationId: Guid.NewGuid().ToString("N"),
            CausationId: Guid.NewGuid().ToString("N"),
            IdempotencyKey: Guid.NewGuid().ToString("N"));

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.RailsOrchestrators.RailsDispatchOrchestrator),
            command,
            cancellation: context.CancellationToken);

        var response = request.CreateResponse(HttpStatusCode.Accepted);
        await response.WriteAsJsonAsync(new { InstanceId = instanceId, command.RequestId }, context.CancellationToken);
        return response;
    }

    [Function("RailsStatus")]
    public async Task<HttpResponseData> StatusAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "rails/operations/status/{instanceId}")] HttpRequestData request,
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
        await response.WriteAsJsonAsync(new { metadata.InstanceId, Status = metadata.RuntimeStatus.ToString(), metadata.CreatedAt, metadata.LastUpdatedAt }, context.CancellationToken);
        return response;
    }

    [Function("RailsCapabilities")]
    public async Task<HttpResponseData> CapabilitiesAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "rails/capabilities")] HttpRequestData request,
        FunctionContext context)
    {
        var query = new GetRailCapabilitiesQuery(
            new RoutingContext("NG", "NGN", true, true),
            new PaymentInstruction(
                Guid.NewGuid().ToString("N"),
                1000m,
                "NGN",
                new AccountReference("NUBAN", "0123456789", "999"),
                new AccountReference("NUBAN", "1234567890", "011")));

        var result = await _mediator.Send(query, context.CancellationToken);
        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(result, context.CancellationToken);
        return response;
    }

    [Function("RailsHealth")]
    public HttpResponseData Health([HttpTrigger(AuthorizationLevel.Function, "get", Route = "rails/health")] HttpRequestData request)
    {
        var response = request.CreateResponse(HttpStatusCode.OK);
        response.WriteString("ok");
        return response;
    }

    private sealed record StartRailDispatchRequest(
        decimal Amount,
        string Currency,
        string Country,
        bool RealTimeRequired,
        bool LegacyFallbackAllowed,
        string DebtorAccountNumber,
        string DebtorBankCode,
        string CreditorAccountNumber,
        string CreditorBankCode);
}
