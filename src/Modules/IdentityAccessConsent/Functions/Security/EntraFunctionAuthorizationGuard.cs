using System.Net;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Security;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions.Security;

public sealed class EntraFunctionAuthorizationGuard
{
    private readonly ITokenValidator _tokenValidator;
    private readonly IRequestAuthorizer _requestAuthorizer;
    private readonly IValidatedPrincipalAccessor _principalAccessor;
    private readonly ILogger<EntraFunctionAuthorizationGuard> _logger;

    public EntraFunctionAuthorizationGuard(
        ITokenValidator tokenValidator,
        IRequestAuthorizer requestAuthorizer,
        IValidatedPrincipalAccessor principalAccessor,
        ILogger<EntraFunctionAuthorizationGuard> logger)
    {
        _tokenValidator = tokenValidator;
        _requestAuthorizer = requestAuthorizer;
        _principalAccessor = principalAccessor;
        _logger = logger;
    }

    public async Task<HttpResponseData?> EnsureAuthorizedAsync(
        HttpRequestData request,
        string policyName,
        CancellationToken cancellationToken)
    {
        _principalAccessor.Clear();

        var bearerToken = ExtractBearerToken(request);
        if (string.IsNullOrWhiteSpace(bearerToken))
        {
            return await CreateUnauthorizedAsync(request, "missing_bearer_token", cancellationToken);
        }

        var validation = await _tokenValidator.ValidateAsync(bearerToken, cancellationToken);
        if (!validation.IsValid)
        {
            _logger.LogWarning(
                "Bearer token validation failed. Policy={Policy}; Reason={Reason}",
                policyName,
                validation.FailureReason);

            return await CreateUnauthorizedAsync(
                request,
                string.IsNullOrWhiteSpace(validation.FailureReason) ? "invalid_token" : validation.FailureReason!,
                cancellationToken);
        }

        _principalAccessor.Set(validation);

        try
        {
            await _requestAuthorizer.EnsureAuthorizedAsync(policyName, cancellationToken);
            _principalAccessor.Clear();
            return null;
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Authorization denied for policy {Policy}", policyName);
            _principalAccessor.Clear();
            return await CreateForbiddenAsync(request, "insufficient_permissions", cancellationToken);
        }
    }

    private static string? ExtractBearerToken(HttpRequestData request)
    {
        if (!request.Headers.TryGetValues("Authorization", out var values))
        {
            return null;
        }

        var authorizationHeader = values.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authorizationHeader)
            || !authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return authorizationHeader["Bearer ".Length..].Trim();
    }

    private static async Task<HttpResponseData> CreateUnauthorizedAsync(
        HttpRequestData request,
        string reason,
        CancellationToken cancellationToken)
    {
        var response = request.CreateResponse(HttpStatusCode.Unauthorized);
        await response.WriteAsJsonAsync(new
        {
            error = new
            {
                code = "Unauthorized",
                reason
            }
        }, cancellationToken);
        return response;
    }

    private static async Task<HttpResponseData> CreateForbiddenAsync(
        HttpRequestData request,
        string reason,
        CancellationToken cancellationToken)
    {
        var response = request.CreateResponse(HttpStatusCode.Forbidden);
        await response.WriteAsJsonAsync(new
        {
            error = new
            {
                code = "Forbidden",
                reason
            }
        }, cancellationToken);
        return response;
    }
}
