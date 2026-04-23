using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Functions.ServiceBus;

public sealed class ConsentsAndPartnersServiceBusFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("ConsentsAndPartnersInboundQueue")]
    public async Task InboundQueueAsync(
        [ServiceBusTrigger("consents-partners-inbound", Connection = "ServiceBusConnection")] string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = JsonSerializer.Deserialize<StartRequest>(message, JsonOptions) ?? new StartRequest("queue", "process");

        var command = new ConsentsAndPartnersWorkflowCommand(
            Guid.NewGuid().ToString("N"),
            payload.MerchantId,
            payload.Operation,
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"));

        await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.ConsentsAndPartnersOrchestrators.ConsentsAndPartnersWorkflowOrchestrator),
            command,
            cancellation: context.CancellationToken);
    }

    private sealed record StartRequest(string MerchantId, string Operation);
}

