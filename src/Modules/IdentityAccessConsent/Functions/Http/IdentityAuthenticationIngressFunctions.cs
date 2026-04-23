using System.Net;
using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions.Security;
using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions;

public sealed class IdentityAuthenticationIngressFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IMediator _mediator;
    private readonly EntraFunctionAuthorizationGuard _authorizationGuard;

    public IdentityAuthenticationIngressFunctions(
        IMediator mediator,
        EntraFunctionAuthorizationGuard authorizationGuard)
    {
        _mediator = mediator;
        _authorizationGuard = authorizationGuard;
    }

    [Function("IdentityRegisterUser")]
    public async Task<HttpResponseData> RegisterIdentityUserAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "identity/users/register")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.users.register",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var payload = await JsonSerializer.DeserializeAsync<RegisterIdentityUserHttpRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var idempotencyKey = TryGetHeader(request, "x-idempotency-key") ?? payload.IdempotencyKey ?? Guid.NewGuid().ToString("N");

        var command = new RegisterIdentityUserCommand(
            UserId: string.IsNullOrWhiteSpace(payload.UserId) ? Guid.NewGuid().ToString("N") : payload.UserId,
            Username: payload.Username,
            Password: payload.Password,
            MerchantId: payload.MerchantId,
            PartnerId: payload.PartnerId,
            EmailAddress: payload.EmailAddress,
            PhoneNumber: payload.PhoneNumber,
            CorrelationId: correlationId,
            CausationId: causationId,
            IdempotencyKey: idempotencyKey);

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(IdentityAuthenticationOrchestrators.RegisterIdentityUserOrchestrator),
            command,
            cancellation: context.CancellationToken);

        return await CreateAcceptedAsync(request, context, correlationId, instanceId, "/api/identity/auth/workflows");
    }

    [Function("IdentityStartTotpEnrollment")]
    public async Task<HttpResponseData> StartTotpEnrollmentAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "identity/mfa/totp/enrollments")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.mfa.totp.enroll",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var payload = await JsonSerializer.DeserializeAsync<StartTotpEnrollmentHttpRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var idempotencyKey = TryGetHeader(request, "x-idempotency-key") ?? payload.IdempotencyKey ?? Guid.NewGuid().ToString("N");

        var command = new StartTotpEnrollmentCommand(payload.UserId, correlationId, causationId, idempotencyKey);
        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(IdentityAuthenticationOrchestrators.StartTotpEnrollmentOrchestrator),
            command,
            cancellation: context.CancellationToken);

        return await CreateAcceptedAsync(request, context, correlationId, instanceId, "/api/identity/auth/workflows");
    }

    [Function("IdentityActivateTotpEnrollment")]
    public async Task<HttpResponseData> ActivateTotpEnrollmentAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "identity/mfa/totp/enrollments/{enrollmentId}/activate")] HttpRequestData request,
        string enrollmentId,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.mfa.totp.activate",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var payload = await JsonSerializer.DeserializeAsync<ActivateTotpEnrollmentHttpRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var idempotencyKey = TryGetHeader(request, "x-idempotency-key") ?? payload.IdempotencyKey ?? Guid.NewGuid().ToString("N");

        var command = new ActivateTotpEnrollmentCommand(
            payload.UserId,
            enrollmentId,
            payload.VerificationCode,
            correlationId,
            causationId,
            idempotencyKey);

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(IdentityAuthenticationOrchestrators.ActivateTotpEnrollmentOrchestrator),
            command,
            cancellation: context.CancellationToken);

        return await CreateAcceptedAsync(request, context, correlationId, instanceId, "/api/identity/auth/workflows");
    }

    [Function("IdentityRotateRecoveryCodes")]
    public async Task<HttpResponseData> RotateRecoveryCodesAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "identity/mfa/recovery-codes/rotate")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.mfa.recovery.rotate",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var payload = await JsonSerializer.DeserializeAsync<RotateRecoveryCodesHttpRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var idempotencyKey = TryGetHeader(request, "x-idempotency-key") ?? payload.IdempotencyKey ?? Guid.NewGuid().ToString("N");

        var command = new RotateRecoveryCodesCommand(payload.UserId, payload.Count, correlationId, causationId, idempotencyKey);
        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(IdentityAuthenticationOrchestrators.RotateRecoveryCodesOrchestrator),
            command,
            cancellation: context.CancellationToken);

        return await CreateAcceptedAsync(request, context, correlationId, instanceId, "/api/identity/auth/workflows");
    }

    [Function("IdentityInitiateAuthenticationChallenge")]
    public async Task<HttpResponseData> InitiateAuthenticationChallengeAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "identity/auth/challenges")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = await JsonSerializer.DeserializeAsync<InitiateAuthenticationChallengeHttpRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var idempotencyKey = TryGetHeader(request, "x-idempotency-key") ?? payload.IdempotencyKey ?? Guid.NewGuid().ToString("N");

        var command = new InitiateAuthenticationChallengeCommand(
            payload.Username,
            payload.Password,
            payload.PreferredFactor,
            payload.DeviceFingerprint,
            correlationId,
            causationId,
            idempotencyKey);

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(IdentityAuthenticationOrchestrators.InitiateAuthenticationChallengeOrchestrator),
            command,
            cancellation: context.CancellationToken);

        return await CreateAcceptedAsync(request, context, correlationId, instanceId, "/api/identity/auth/workflows");
    }

    [Function("IdentityInitiateStepUpChallenge")]
    public async Task<HttpResponseData> InitiateStepUpChallengeAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "identity/auth/step-up/challenges")] HttpRequestData request,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.auth.stepup.initiate",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var payload = await JsonSerializer.DeserializeAsync<InitiateStepUpChallengeHttpRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var idempotencyKey = TryGetHeader(request, "x-idempotency-key") ?? payload.IdempotencyKey ?? Guid.NewGuid().ToString("N");

        var command = new InitiateStepUpAuthenticationChallengeCommand(
            payload.UserId,
            payload.PreferredFactor,
            payload.DeviceFingerprint,
            correlationId,
            causationId,
            idempotencyKey);

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(IdentityAuthenticationOrchestrators.InitiateStepUpAuthenticationChallengeOrchestrator),
            command,
            cancellation: context.CancellationToken);

        return await CreateAcceptedAsync(request, context, correlationId, instanceId, "/api/identity/auth/workflows");
    }

    [Function("IdentityCompleteAuthenticationChallenge")]
    public async Task<HttpResponseData> CompleteAuthenticationChallengeAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "identity/auth/challenges/{challengeId}/verify")] HttpRequestData request,
        string challengeId,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = await JsonSerializer.DeserializeAsync<CompleteAuthenticationChallengeHttpRequest>(request.Body, JsonOptions, context.CancellationToken);
        if (payload is null)
        {
            return request.CreateResponse(HttpStatusCode.BadRequest);
        }

        var correlationId = TryGetHeader(request, "x-correlation-id") ?? Guid.NewGuid().ToString("N");
        var causationId = TryGetHeader(request, "x-causation-id") ?? Guid.NewGuid().ToString("N");
        var idempotencyKey = TryGetHeader(request, "x-idempotency-key") ?? payload.IdempotencyKey ?? Guid.NewGuid().ToString("N");

        var command = new CompleteAuthenticationChallengeCommand(
            challengeId,
            payload.UserId,
            payload.VerificationCode,
            payload.DeviceFingerprint,
            payload.RememberDevice,
            correlationId,
            causationId,
            idempotencyKey);

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(IdentityAuthenticationOrchestrators.CompleteAuthenticationChallengeOrchestrator),
            command,
            cancellation: context.CancellationToken);

        return await CreateAcceptedAsync(request, context, correlationId, instanceId, "/api/identity/auth/workflows");
    }

    [Function("IdentityAuthenticationWorkflowStatus")]
    public async Task<HttpResponseData> GetWorkflowStatusAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "identity/auth/workflows/{instanceId}")] HttpRequestData request,
        string instanceId,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.auth.workflow.read",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var metadata = await durableClient.GetInstanceAsync(instanceId, getInputsAndOutputs: true, cancellation: context.CancellationToken);
        if (metadata is null)
        {
            var notFound = request.CreateResponse(HttpStatusCode.NotFound);
            await notFound.WriteStringAsync("Workflow instance not found.", context.CancellationToken);
            return notFound;
        }

        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            metadata.InstanceId,
            RuntimeStatus = metadata.RuntimeStatus.ToString(),
            CreatedAt = metadata.CreatedAt,
            LastUpdatedAt = metadata.LastUpdatedAt,
            metadata.SerializedOutput
        }, context.CancellationToken);

        return response;
    }

    [Function("IdentityAuthenticationChallengeStatus")]
    public async Task<HttpResponseData> GetChallengeStatusAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "identity/auth/challenges/{challengeId}")] HttpRequestData request,
        string challengeId,
        FunctionContext context)
    {
        var unauthorized = await _authorizationGuard.EnsureAuthorizedAsync(
            request,
            policyName: "identity.auth.challenge.read",
            context.CancellationToken);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var result = await _mediator.Send(new GetAuthenticationChallengeStatusQuery(challengeId), context.CancellationToken);
        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(result, context.CancellationToken);
        return response;
    }

    private static async Task<HttpResponseData> CreateAcceptedAsync(
        HttpRequestData request,
        FunctionContext context,
        string correlationId,
        string instanceId,
        string locationBasePath)
    {
        var accepted = request.CreateResponse(HttpStatusCode.Accepted);
        accepted.Headers.Add("x-correlation-id", correlationId);
        accepted.Headers.Add("Location", $"{locationBasePath}/{instanceId}");

        await accepted.WriteAsJsonAsync(new
        {
            InstanceId = instanceId,
            CorrelationId = correlationId,
            Status = "Accepted"
        }, context.CancellationToken);

        return accepted;
    }

    private static string? TryGetHeader(HttpRequestData request, string name)
    {
        return request.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;
    }

    private sealed record RegisterIdentityUserHttpRequest(
        string? UserId,
        string Username,
        string Password,
        string? MerchantId,
        string? PartnerId,
        string? EmailAddress,
        string? PhoneNumber,
        string? IdempotencyKey);

    private sealed record StartTotpEnrollmentHttpRequest(string UserId, string? IdempotencyKey);

    private sealed record ActivateTotpEnrollmentHttpRequest(string UserId, string VerificationCode, string? IdempotencyKey);

    private sealed record RotateRecoveryCodesHttpRequest(string UserId, int Count, string? IdempotencyKey);

    private sealed record InitiateAuthenticationChallengeHttpRequest(
        string Username,
        string Password,
        string? PreferredFactor,
        string? DeviceFingerprint,
        string? IdempotencyKey);

    private sealed record InitiateStepUpChallengeHttpRequest(
        string UserId,
        string? PreferredFactor,
        string? DeviceFingerprint,
        string? IdempotencyKey);

    private sealed record CompleteAuthenticationChallengeHttpRequest(
        string UserId,
        string VerificationCode,
        string? DeviceFingerprint,
        bool RememberDevice,
        string? IdempotencyKey);
}
