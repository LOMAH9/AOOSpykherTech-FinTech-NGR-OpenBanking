using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Functions.ServiceBus;

public sealed class PayoutsServiceBusFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("PayoutsInboundQueue")]
    public async Task InboundQueueAsync(
        [ServiceBusTrigger("payouts-inbound", Connection = "ServiceBusConnection")] string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = JsonSerializer.Deserialize<StartRequest>(message, JsonOptions) ?? new StartRequest("queue", "process");

        var command = new PayoutsWorkflowCommand(
            Guid.NewGuid().ToString("N"),
            payload.MerchantId,
            payload.Operation,
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"));

        await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.PayoutsOrchestrators.PayoutsWorkflowOrchestrator),
            command,
            cancellation: context.CancellationToken);
    }

    private sealed record StartRequest(string MerchantId, string Operation);
}

