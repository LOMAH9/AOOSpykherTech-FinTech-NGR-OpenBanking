using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Functions.ServiceBus;

public sealed class RiskScoringServiceBusFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("RiskScoringInboundQueue")]
    public async Task InboundQueueAsync(
        [ServiceBusTrigger("risk-scoring-inbound", Connection = "ServiceBusConnection")] string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = JsonSerializer.Deserialize<StartRequest>(message, JsonOptions) ?? new StartRequest("queue", "process");

        var command = new RiskScoringWorkflowCommand(
            Guid.NewGuid().ToString("N"),
            payload.MerchantId,
            payload.Operation,
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"));

        await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.RiskScoringOrchestrators.RiskScoringWorkflowOrchestrator),
            command,
            cancellation: context.CancellationToken);
    }

    private sealed record StartRequest(string MerchantId, string Operation);
}

