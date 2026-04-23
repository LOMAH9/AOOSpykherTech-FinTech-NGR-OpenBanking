namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Middleware;

using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Observability;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Context;

public sealed class CorrelationIdMiddleware : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var accessor = context.InstanceServices.GetRequiredService<FunctionCorrelationContextAccessor>();

        var correlationId = ExtractHeader(context, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = ExtractHeader(context, "x-causation-id") ?? Guid.NewGuid().ToString("N");

        accessor.Set(correlationId, causationId);
        context.Items["CorrelationId"] = correlationId;
        context.Items["CausationId"] = causationId;

        using var correlationScope = LogContext.PushProperty("CorrelationId", correlationId);
        using var causationScope = LogContext.PushProperty("CausationId", causationId);
        using var invocationScope = LogContext.PushProperty("InvocationId", context.InvocationId);
        using var functionScope = LogContext.PushProperty("FunctionName", context.FunctionDefinition.Name);

        await next(context);
    }

    private static string? ExtractHeader(FunctionContext context, string headerName)
    {
        if (context.BindingContext.BindingData.TryGetValue("Headers", out var headersObj)
            && headersObj is string headersJson)
        {
            try
            {
                var headers = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(headersJson);
                if (headers is null)
                {
                    return null;
                }

                if (headers.TryGetValue(headerName, out var value) && !string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }

                var caseInsensitiveValue = headers.FirstOrDefault(x =>
                    x.Key.Equals(headerName, StringComparison.OrdinalIgnoreCase)).Value;

                if (!string.IsNullOrWhiteSpace(caseInsensitiveValue))
                {
                    return caseInsensitiveValue;
                }
            }
            catch
            {
            }
        }

        return null;
    }
}

public sealed class FunctionCorrelationContextAccessor : ICorrelationContextAccessor
{
    private static readonly AsyncLocal<string?> Correlation = new();
    private static readonly AsyncLocal<string?> Causation = new();

    public string CorrelationId => Correlation.Value ?? Guid.NewGuid().ToString("N");
    public string CausationId => Causation.Value ?? Guid.NewGuid().ToString("N");

    public void Set(string correlationId, string causationId)
    {
        Correlation.Value = correlationId;
        Causation.Value = causationId;
    }
}
