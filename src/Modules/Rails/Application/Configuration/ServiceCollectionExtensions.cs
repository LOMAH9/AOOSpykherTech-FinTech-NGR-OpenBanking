using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Application.Routing;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Application.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRailsApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(RoutePaymentCommand).Assembly));
        services.AddValidatorsFromAssembly(typeof(RoutePaymentCommand).Assembly);
        return services;
    }
}

public sealed class RoutePaymentCommandValidator : AbstractValidator<RoutePaymentCommand>
{
    public RoutePaymentCommandValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
        RuleFor(x => x.Instruction.Amount).GreaterThan(0);
        RuleFor(x => x.PreferredRailCode)
            .Must(value => string.IsNullOrWhiteSpace(value) || value.Length <= 16)
            .WithMessage("Preferred rail code must be empty or <= 16 characters.");
    }
}
