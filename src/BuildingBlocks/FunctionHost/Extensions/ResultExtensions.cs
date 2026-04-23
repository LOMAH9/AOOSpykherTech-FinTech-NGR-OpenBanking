namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;

using Microsoft.Azure.Functions.Worker.Http;
using System.Net;

public static class ResultExtensions
{
    public static async Task<HttpResponseData> ToHttpResponseAsync(this Result result, HttpRequestData request)
    {
        if (result.IsSuccess)
        {
            return request.CreateResponse(HttpStatusCode.OK);
        }

        return await CreateErrorResponse(request, result.Error);
    }

    public static async Task<HttpResponseData> ToHttpResponseAsync<T>(this Result<T> result, HttpRequestData request)
    {
        if (result.IsSuccess)
        {
            var response = request.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(result.Value);
            return response;
        }

        return await CreateErrorResponse(request, result.Error);
    }

    private static async Task<HttpResponseData> CreateErrorResponse(HttpRequestData request, Error error)
    {
        var statusCode = error.Code switch
        {
            _ when error.Code.Contains("NotFound", StringComparison.OrdinalIgnoreCase) => HttpStatusCode.NotFound,
            _ when error.Code.Contains("Validation", StringComparison.OrdinalIgnoreCase) => HttpStatusCode.BadRequest,
            _ when error.Code.Contains("Conflict", StringComparison.OrdinalIgnoreCase) => HttpStatusCode.Conflict,
            _ when error.Code.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase) => HttpStatusCode.Unauthorized,
            _ when error.Code.Contains("Forbidden", StringComparison.OrdinalIgnoreCase) => HttpStatusCode.Forbidden,
            _ => HttpStatusCode.InternalServerError
        };

        var response = request.CreateResponse(statusCode);
        await response.WriteAsJsonAsync(new
        {
            error = new
            {
                code = error.Code,
                message = error.Message
            }
        });
        return response;
    }
}

public readonly record struct Result(bool IsSuccess, Error Error)
{
    public static Result Success() => new(true, default);
    public static Result Failure(string code, string message) => new(false, new Error(code, message));
}

public readonly record struct Result<T>(bool IsSuccess, T? Value, Error Error)
{
    public static Result<T> Success(T value) => new(true, value, default);
    public static Result<T> Failure(string code, string message) => new(false, default, new Error(code, message));
}

public readonly record struct Error(string Code, string Message);
