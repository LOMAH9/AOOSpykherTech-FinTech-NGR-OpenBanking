using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Functions.ServiceBus;

public sealed class ReconciliationsServiceBusFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("ReconciliationsInboundQueue")]
    public async Task InboundQueueAsync(
        [ServiceBusTrigger("reconciliations-inbound", Connection = "ServiceBusConnection")] string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = JsonSerializer.Deserialize<StartRequest>(message, JsonOptions) ?? new StartRequest("queue", "process");

        var command = new ReconciliationsWorkflowCommand(
            Guid.NewGuid().ToString("N"),
            payload.MerchantId,
            payload.Operation,
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"));

        await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.ReconciliationsOrchestrators.ReconciliationsWorkflowOrchestrator),
            command,
            cancellation: context.CancellationToken);
    }

    private sealed record StartRequest(string MerchantId, string Operation);
}

