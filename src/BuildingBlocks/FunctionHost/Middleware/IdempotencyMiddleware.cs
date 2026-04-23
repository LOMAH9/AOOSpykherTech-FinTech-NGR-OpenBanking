namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Middleware;

using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Persistence;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;

public sealed class IdempotencyMiddleware(ILogger<IdempotencyMiddleware> logger) : IFunctionsWorkerMiddleware
{
    private const string IdempotencyKeyHeader = "Idempotency-Key";

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var httpReqData = await context.GetHttpRequestDataAsync();

        if (httpReqData is null || !httpReqData.Headers.TryGetValues(IdempotencyKeyHeader, out var values))
        {
            await next(context);
            return;
        }

        var idempotencyKey = values.FirstOrDefault();
        if (string.IsNullOrEmpty(idempotencyKey))
        {
            await next(context);
            return;
        }

        var idempotencyStore = context.InstanceServices.GetRequiredService<IIdempotencyStore>();

        if (await idempotencyStore.HasProcessedAsync(idempotencyKey, context.CancellationToken))
        {
            logger.LogInformation("Duplicate request detected with key {IdempotencyKey}", idempotencyKey);

            var response = httpReqData.CreateResponse(HttpStatusCode.Conflict);
            await response.WriteAsJsonAsync(new
            {
                error = new
                {
                    code = "DuplicateRequest",
                    message = "This request has already been processed."
                }
            }, context.CancellationToken);
            context.GetInvocationResult().Value = response;
            return;
        }

        await next(context);

        await idempotencyStore.MarkProcessedAsync(idempotencyKey, context.CancellationToken);
    }
}
