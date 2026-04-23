using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;

public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
        {
            return await next();
        }

        var context = new ValidationContext<TRequest>(request);
        var failures = new List<FluentValidation.Results.ValidationFailure>();

        foreach (var validator in _validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            failures.AddRange(result.Errors.Where(x => x is not null));
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        return await next();
    }
}

public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Handling request {RequestType}", typeof(TRequest).Name);
        var response = await next();
        _logger.LogInformation("Handled request {RequestType}", typeof(TRequest).Name);
        return response;
    }
}

public sealed class CorrelationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly Observability.ICorrelationContextAccessor _correlation;
    private readonly ILogger<CorrelationBehavior<TRequest, TResponse>> _logger;

    public CorrelationBehavior(
        Observability.ICorrelationContextAccessor correlation,
        ILogger<CorrelationBehavior<TRequest, TResponse>> logger)
    {
        _correlation = correlation;
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Correlation {CorrelationId}, Causation {CausationId}, Request {RequestType}",
            _correlation.CorrelationId,
            _correlation.CausationId,
            typeof(TRequest).Name);

        return await next();
    }
}

public sealed class AuthorizationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IRequestAuthorizer _authorizer;

    public AuthorizationBehavior(IRequestAuthorizer authorizer)
    {
        _authorizer = authorizer;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is IRequireAuthorization authorized)
        {
            await _authorizer.EnsureAuthorizedAsync(authorized.PolicyName, cancellationToken);
        }

        return await next();
    }
}

public sealed class IdempotencyBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly Persistence.IIdempotencyStore _idempotencyStore;

    public IdempotencyBehavior(Persistence.IIdempotencyStore idempotencyStore)
    {
        _idempotencyStore = idempotencyStore;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IIdempotentCommand idempotent)
        {
            return await next();
        }

        if (await _idempotencyStore.HasProcessedAsync(idempotent.IdempotencyKey, cancellationToken))
        {
            return await next();
        }

        var response = await next();
        await _idempotencyStore.MarkProcessedAsync(idempotent.IdempotencyKey, cancellationToken);
        return response;
    }
}
