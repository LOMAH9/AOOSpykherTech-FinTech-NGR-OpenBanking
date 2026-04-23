namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Middleware;

using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Observability;
using FluentValidation;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;

public sealed class ExceptionHandlingMiddleware(ILogger<ExceptionHandlingMiddleware> logger) : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var correlation = ResolveCorrelationId(context);

        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            logger.LogWarning(ex, "Validation failure in {FunctionName} CorrelationId={CorrelationId}", context.FunctionDefinition.Name, correlation);
            await WriteErrorResponse(context, HttpStatusCode.BadRequest, "Validation failed.", correlation);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Business operation failure in {FunctionName} CorrelationId={CorrelationId}", context.FunctionDefinition.Name, correlation);
            await WriteErrorResponse(context, HttpStatusCode.UnprocessableEntity, ex.Message, correlation);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception in {FunctionName} CorrelationId={CorrelationId}", context.FunctionDefinition.Name, correlation);
            await WriteErrorResponse(context, HttpStatusCode.InternalServerError, "An unexpected error occurred.", correlation);
        }
    }

    private static async Task WriteErrorResponse(FunctionContext context, HttpStatusCode statusCode, string message, string correlationId)
    {
        var httpReqData = await context.GetHttpRequestDataAsync();
        if (httpReqData is not null)
        {
            var response = httpReqData.CreateResponse(statusCode);
            await response.WriteAsJsonAsync(new
            {
                error = new
                {
                    code = statusCode.ToString(),
                    message,
                    correlationId
                }
            });
            context.GetInvocationResult().Value = response;
        }
    }

    private static string ResolveCorrelationId(FunctionContext context)
    {
        var accessor = context.InstanceServices.GetService<ICorrelationContextAccessor>();
        return accessor?.CorrelationId ?? context.InvocationId;
    }
}
