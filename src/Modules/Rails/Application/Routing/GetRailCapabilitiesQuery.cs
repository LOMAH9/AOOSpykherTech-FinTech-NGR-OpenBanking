using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;
using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Application.Routing;

public sealed record GetRailCapabilitiesQuery(
    RoutingContext RoutingContext,
    PaymentInstruction Instruction) : IRequest<IReadOnlyCollection<RailCapability>>;

public sealed class GetRailCapabilitiesQueryHandler : IRequestHandler<GetRailCapabilitiesQuery, IReadOnlyCollection<RailCapability>>
{
    private readonly IRailStrategySelector _strategySelector;

    public GetRailCapabilitiesQueryHandler(IRailStrategySelector strategySelector)
    {
        _strategySelector = strategySelector;
    }

    public Task<IReadOnlyCollection<RailCapability>> Handle(GetRailCapabilitiesQuery request, CancellationToken cancellationToken)
    {
        var context = new RailDispatchContext(
            request.RoutingContext,
            request.Instruction,
            CorrelationId: "capabilities-query",
            CausationId: "capabilities-query",
            IdempotencyKey: "capabilities-query");

        var capabilities = _strategySelector
            .GetAvailableStrategies(context)
            .Select(strategy => strategy.Capability)
            .OrderBy(capability => capability.Priority)
            .ToArray();

        return Task.FromResult<IReadOnlyCollection<RailCapability>>(capabilities);
    }
}
