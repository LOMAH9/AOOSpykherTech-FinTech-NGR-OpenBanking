using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Functions.ServiceBus;

public sealed class CashflowAnalyticsIntelServiceBusFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("CashflowAnalyticsIntelInboundQueue")]
    public async Task InboundQueueAsync(
        [ServiceBusTrigger("cashflow-intel-inbound", Connection = "ServiceBusConnection")] string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = JsonSerializer.Deserialize<StartRequest>(message, JsonOptions) ?? new StartRequest("queue", "process");

        var command = new CashflowAnalyticsIntelWorkflowCommand(
            Guid.NewGuid().ToString("N"),
            payload.MerchantId,
            payload.Operation,
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"));

        await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.CashflowAnalyticsIntelOrchestrators.CashflowAnalyticsIntelWorkflowOrchestrator),
            command,
            cancellation: context.CancellationToken);
    }

    private sealed record StartRequest(string MerchantId, string Operation);
}

