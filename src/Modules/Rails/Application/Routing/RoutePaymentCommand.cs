using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;
using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Application.Routing;

public sealed record RoutePaymentCommand(
    string RequestId,
    RoutingContext RoutingContext,
    PaymentInstruction Instruction,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey,
    string? PreferredRailCode = null) : IRequest<RailResponse>;

public sealed class RoutePaymentCommandHandler : IRequestHandler<RoutePaymentCommand, RailResponse>
{
    private readonly IRoutingPolicyEngine _routingPolicy;
    private readonly IRailStrategySelector _strategySelector;
    private readonly IRoutingDecisionStore _decisionStore;
    private readonly IRoutingDecisionCache _decisionCache;

    public RoutePaymentCommandHandler(
        IRoutingPolicyEngine routingPolicy,
        IRailStrategySelector strategySelector,
        IRoutingDecisionStore decisionStore,
        IRoutingDecisionCache decisionCache)
    {
        _routingPolicy = routingPolicy;
        _strategySelector = strategySelector;
        _decisionStore = decisionStore;
        _decisionCache = decisionCache;
    }

    public async Task<RailResponse> Handle(RoutePaymentCommand request, CancellationToken cancellationToken)
    {
        var dispatchContext = new RailDispatchContext(
            request.RoutingContext,
            request.Instruction,
            request.CorrelationId,
            request.CausationId,
            request.IdempotencyKey);

        var strategies = _strategySelector.GetAvailableStrategies(dispatchContext);
        if (strategies.Count == 0)
        {
            throw new InvalidOperationException("No available rail strategy for the supplied routing context.");
        }

        var capabilities = strategies
            .Select(strategy => strategy.Capability)
            .ToArray();

        var cacheKey = BuildDecisionCacheKey(request);
        var cachedDecision = await _decisionCache.TryGetAsync(cacheKey, cancellationToken);
        var isCachedDecisionUsable = cachedDecision is not null &&
            capabilities.Any(c => c.RailCode.Equals(cachedDecision.SelectedRail, StringComparison.OrdinalIgnoreCase));

        var decision = isCachedDecisionUsable
            ? cachedDecision!
            : TryCreatePreferredRailDecision(request, capabilities) ?? _routingPolicy.SelectRail(request.RoutingContext, capabilities);

        if (!isCachedDecisionUsable)
        {
            await _decisionCache.SetAsync(cacheKey, decision, TimeSpan.FromMinutes(5), cancellationToken);
        }

        await _decisionStore.PersistAsync(decision, request.CorrelationId, cancellationToken);

        var selectedStrategy = _strategySelector.Resolve(decision.SelectedRail, dispatchContext);

        var canonicalRequest = new RailRequest(request.RequestId, decision.SelectedRail, request.Instruction, request.RoutingContext);
        return await selectedStrategy.DispatchAsync(canonicalRequest, cancellationToken);
    }

    private static RoutingDecision? TryCreatePreferredRailDecision(RoutePaymentCommand request, IReadOnlyCollection<RailCapability> capabilities)
    {
        if (string.IsNullOrWhiteSpace(request.PreferredRailCode))
        {
            return null;
        }

        var selected = capabilities.FirstOrDefault(capability =>
            capability.RailCode.Equals(request.PreferredRailCode, StringComparison.OrdinalIgnoreCase));

        if (selected is null)
        {
            return null;
        }

        return new RoutingDecision(
            DecisionId: Guid.NewGuid().ToString("N"),
            SelectedRail: selected.RailCode,
            ReasonCode: "PREFERRED_RAIL_REQUESTED",
            Rationale: $"Caller requested preferred rail {selected.RailCode} and it is currently available.",
            DecisionedAtUtc: DateTimeOffset.UtcNow);
    }

    private static string BuildDecisionCacheKey(RoutePaymentCommand request)
    {
        return string.Join(
            ":",
            "rails",
            "decision",
            request.IdempotencyKey,
            request.RoutingContext.Country,
            request.RoutingContext.Currency,
            request.PreferredRailCode ?? "auto");
    }
}
