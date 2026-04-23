namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Middleware;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;

public sealed class FunctionInvocationLoggingMiddleware(ILogger<FunctionInvocationLoggingMiddleware> logger) : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var functionName = context.FunctionDefinition.Name;
        var invocationId = context.InvocationId;
        var triggerType = ResolveTriggerType(context);
        var startedAtUtc = DateTimeOffset.UtcNow;
        var startTicks = System.Diagnostics.Stopwatch.GetTimestamp();
        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["FunctionName"] = functionName,
            ["InvocationId"] = invocationId,
            ["TriggerType"] = triggerType
        });

        logger.LogInformation(
            "Function invocation started. Function={FunctionName} InvocationId={InvocationId} TriggerType={TriggerType} StartedAtUtc={StartedAtUtc}",
            functionName,
            invocationId,
            triggerType,
            startedAtUtc);

        await next(context);

        var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(startTicks);
        var statusCode = ResolveStatusCode(context);

        logger.LogInformation(
            "Function invocation completed. Function={FunctionName} InvocationId={InvocationId} TriggerType={TriggerType} DurationMs={DurationMs} StatusCode={StatusCode}",
            functionName,
            invocationId,
            triggerType,
            elapsed.TotalMilliseconds,
            statusCode);
    }

    private static string ResolveTriggerType(FunctionContext context)
    {
        var trigger = context.FunctionDefinition.InputBindings.Values
            .FirstOrDefault(binding => binding.Type.EndsWith("Trigger", StringComparison.OrdinalIgnoreCase));

        return trigger?.Type ?? "UnknownTrigger";
    }

    private static int? ResolveStatusCode(FunctionContext context)
    {
        return context.GetInvocationResult().Value switch
        {
            HttpResponseData response => (int)response.StatusCode,
            _ => null
        };
    }
}
