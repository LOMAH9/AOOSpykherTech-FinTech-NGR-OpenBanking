using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Application.Routing;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Functions.ServiceBus;

public sealed class RailsServiceBusFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("RailsInboundRouter")]
    public async Task RunAsync(
        [ServiceBusTrigger("rails-inbound", Connection = "ServiceBusConnection")]
        string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var envelope = JsonSerializer.Deserialize<MessageEnvelope<JsonElement>>(message, JsonOptions)
            ?? throw new InvalidOperationException("Invalid rails inbound envelope");

        var preferredRailCode = ResolvePreferredRailCode(envelope.MessageType, envelope.Payload);
        var routingContext = BuildRoutingContext(envelope.Payload, preferredRailCode);
        var instruction = BuildInstruction(envelope.Payload);
        var requestId = ResolveRequestId(envelope.MessageId, envelope.Payload, instruction);

        var command = new RoutePaymentCommand(
            RequestId: requestId,
            RoutingContext: routingContext,
            Instruction: instruction,
            CorrelationId: envelope.CorrelationId,
            CausationId: envelope.CausationId,
            IdempotencyKey: envelope.IdempotencyKey,
            PreferredRailCode: preferredRailCode);

        await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.RailsOrchestrators.RailsDispatchOrchestrator),
            command,
            cancellation: context.CancellationToken);
    }

    private static string ResolveRequestId(string messageId, JsonElement payload, PaymentInstruction instruction)
    {
        var requestId = TryGetString(payload, "requestId")
            ?? TryGetString(payload, "paymentId")
            ?? TryGetString(payload, "collectionId")
            ?? instruction.InstructionId;

        return string.IsNullOrWhiteSpace(requestId) ? messageId : requestId;
    }

    private static RoutingContext BuildRoutingContext(JsonElement payload, string? preferredRailCode)
    {
        var routingContext = TryGetObject(payload, "routingContext");
        var country = TryGetString(routingContext ?? payload, "country") ?? "NG";
        var currency = TryGetString(routingContext ?? payload, "currency") ?? "NGN";
        var realTimeRequired = TryGetBool(routingContext ?? payload, "realTimeRequired") ?? true;
        var legacyFallbackAllowed = TryGetBool(routingContext ?? payload, "legacyFallbackAllowed") ?? true;

        if (string.Equals(preferredRailCode, "NIP", StringComparison.OrdinalIgnoreCase))
        {
            legacyFallbackAllowed = true;
        }

        return new RoutingContext(country, currency, realTimeRequired, legacyFallbackAllowed);
    }

    private static PaymentInstruction BuildInstruction(JsonElement payload)
    {
        var instructionElement = TryGetObject(payload, "instruction");

        var source = instructionElement ?? payload;
        var amount = TryGetDecimal(source, "amount")
            ?? throw new InvalidOperationException("Rails inbound message is missing 'amount'.");

        var currency = TryGetString(source, "currency") ?? "NGN";
        var instructionId = TryGetString(source, "instructionId")
            ?? TryGetString(payload, "requestId")
            ?? Guid.NewGuid().ToString("N");

        var debtor = BuildAccountReference(source, payload, "debtor", "debtorAccountNumber", "debtorBankCode");
        var creditor = BuildAccountReference(source, payload, "creditor", "creditorAccountNumber", "creditorBankCode");

        return new PaymentInstruction(instructionId, amount, currency, debtor, creditor);
    }

    private static AccountReference BuildAccountReference(
        JsonElement source,
        JsonElement rootPayload,
        string accountObjectName,
        string accountNumberField,
        string providerCodeField)
    {
        var accountObject = TryGetObject(source, accountObjectName) ?? TryGetObject(rootPayload, accountObjectName);

        var identifier = TryGetString(accountObject ?? source, "identifier")
            ?? TryGetString(accountObject ?? source, accountNumberField)
            ?? TryGetString(rootPayload, accountNumberField)
            ?? throw new InvalidOperationException($"Rails inbound message is missing '{accountNumberField}'.");

        var providerCode = TryGetString(accountObject ?? source, "providerCode")
            ?? TryGetString(accountObject ?? source, providerCodeField)
            ?? TryGetString(rootPayload, providerCodeField)
            ?? "000";

        var scheme = TryGetString(accountObject ?? source, "scheme") ?? "NUBAN";
        return new AccountReference(scheme, identifier, providerCode);
    }

    private static string? ResolvePreferredRailCode(string messageType, JsonElement payload)
    {
        var hint = TryGetString(payload, "railCode")
            ?? TryGetString(payload, "rail")
            ?? TryGetString(payload, "provider")
            ?? TryGetString(payload, "downstream")
            ?? messageType;

        if (string.IsNullOrWhiteSpace(hint))
        {
            return null;
        }

        if (Contains(hint, "opay"))
        {
            return "OPAY";
        }

        if (Contains(hint, "moniepoint"))
        {
            return "MONIEPOINT";
        }

        if (Contains(hint, "paystack"))
        {
            return "PAYSTACK";
        }

        if (Contains(hint, "openbanking") || Contains(hint, "obng"))
        {
            return "OBNG";
        }

        if (Contains(hint, "nibss") || Contains(hint, "nps"))
        {
            return "NPS";
        }

        if (Contains(hint, "legacy") || Contains(hint, "soap") || Contains(hint, "nip"))
        {
            return "NIP";
        }

        return null;
    }

    private static bool Contains(string value, string needle) =>
        value.Contains(needle, StringComparison.OrdinalIgnoreCase);

    private static JsonElement? TryGetObject(JsonElement source, string propertyName)
    {
        if (TryGetProperty(source, propertyName, out var property) && property.ValueKind == JsonValueKind.Object)
        {
            return property;
        }

        return null;
    }

    private static string? TryGetString(JsonElement source, string propertyName)
    {
        if (!TryGetProperty(source, propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString(),
            JsonValueKind.Number => property.GetDecimal().ToString(System.Globalization.CultureInfo.InvariantCulture),
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            _ => null
        };
    }

    private static decimal? TryGetDecimal(JsonElement source, string propertyName)
    {
        if (!TryGetProperty(source, propertyName, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetDecimal(out var number))
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String &&
            decimal.TryParse(property.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var fromString))
        {
            return fromString;
        }

        return null;
    }

    private static bool? TryGetBool(JsonElement source, string propertyName)
    {
        if (!TryGetProperty(source, propertyName, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.True)
        {
            return true;
        }

        if (property.ValueKind == JsonValueKind.False)
        {
            return false;
        }

        if (property.ValueKind == JsonValueKind.String && bool.TryParse(property.GetString(), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static bool TryGetProperty(JsonElement source, string propertyName, out JsonElement property)
    {
        property = default;
        if (source.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (var candidate in source.EnumerateObject())
        {
            if (candidate.NameEquals(propertyName) || candidate.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
            {
                property = candidate.Value;
                return true;
            }
        }

        return false;
    }
}
