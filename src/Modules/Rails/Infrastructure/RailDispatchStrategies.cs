using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Moniepoint;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.OpenBankingNg;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Opay;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Paystack;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure;

public sealed class OPayRailDispatchStrategy : IRailDispatchStrategy
{
    private readonly OpayRailAdapter _adapter;
    private readonly IOptions<OpayApiOptions> _options;
    private readonly Specification<RailDispatchContext> _eligibilitySpecification =
        new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Country.Equals("NG", StringComparison.OrdinalIgnoreCase))
            .And(new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Currency.Equals("NGN", StringComparison.OrdinalIgnoreCase)))
            .And(new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.RealTimeRequired));

    public OPayRailDispatchStrategy(OpayRailAdapter adapter, IOptions<OpayApiOptions> options)
    {
        _adapter = adapter;
        _options = options;
    }

    public string RailCode => _adapter.RailCode;

    public RailCapability Capability => new(
        RailCode: RailCode,
        SupportsIso20022: false,
        SupportsSoapFallback: false,
        Priority: 1);

    public bool IsApplicable(RailDispatchContext context)
    {
        var isConfigured = !string.IsNullOrWhiteSpace(_options.Value.BaseUrl);
        return isConfigured && _eligibilitySpecification.IsSatisfiedBy(context);
    }

    public Task<RailResponse> DispatchAsync(RailRequest request, CancellationToken cancellationToken) =>
        _adapter.SendAsync(request, cancellationToken);
}

public sealed class MoniepointRailDispatchStrategy : IRailDispatchStrategy
{
    private readonly MoniepointRailAdapter _adapter;
    private readonly IOptions<MoniepointApiOptions> _options;
    private readonly Specification<RailDispatchContext> _eligibilitySpecification =
        new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Country.Equals("NG", StringComparison.OrdinalIgnoreCase))
            .And(new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Currency.Equals("NGN", StringComparison.OrdinalIgnoreCase)));

    public MoniepointRailDispatchStrategy(MoniepointRailAdapter adapter, IOptions<MoniepointApiOptions> options)
    {
        _adapter = adapter;
        _options = options;
    }

    public string RailCode => _adapter.RailCode;

    public RailCapability Capability => new(
        RailCode: RailCode,
        SupportsIso20022: false,
        SupportsSoapFallback: false,
        Priority: 2);

    public bool IsApplicable(RailDispatchContext context)
    {
        var isConfigured = !string.IsNullOrWhiteSpace(_options.Value.BaseUrl);
        return isConfigured && _eligibilitySpecification.IsSatisfiedBy(context);
    }

    public Task<RailResponse> DispatchAsync(RailRequest request, CancellationToken cancellationToken) =>
        _adapter.SendAsync(request, cancellationToken);
}

public sealed class PaystackRailDispatchStrategy : IRailDispatchStrategy
{
    private readonly PaystackRailAdapter _adapter;
    private readonly IOptions<PaystackApiOptions> _options;
    private readonly Specification<RailDispatchContext> _eligibilitySpecification =
        new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Country.Equals("NG", StringComparison.OrdinalIgnoreCase))
            .And(new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Currency.Equals("NGN", StringComparison.OrdinalIgnoreCase)));

    public PaystackRailDispatchStrategy(PaystackRailAdapter adapter, IOptions<PaystackApiOptions> options)
    {
        _adapter = adapter;
        _options = options;
    }

    public string RailCode => _adapter.RailCode;

    public RailCapability Capability => new(
        RailCode: RailCode,
        SupportsIso20022: false,
        SupportsSoapFallback: false,
        Priority: 3);

    public bool IsApplicable(RailDispatchContext context)
    {
        var isConfigured = !string.IsNullOrWhiteSpace(_options.Value.BaseUrl);
        return isConfigured && _eligibilitySpecification.IsSatisfiedBy(context);
    }

    public Task<RailResponse> DispatchAsync(RailRequest request, CancellationToken cancellationToken) =>
        _adapter.SendAsync(request, cancellationToken);
}

public sealed class OpenBankingNgRailDispatchStrategy : IRailDispatchStrategy
{
    private readonly OpenBankingNgRailAdapter _adapter;
    private readonly IOptions<OpenBankingNgApiOptions> _options;
    private readonly Specification<RailDispatchContext> _eligibilitySpecification =
        new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Country.Equals("NG", StringComparison.OrdinalIgnoreCase))
            .And(new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Currency.Equals("NGN", StringComparison.OrdinalIgnoreCase)));

    public OpenBankingNgRailDispatchStrategy(OpenBankingNgRailAdapter adapter, IOptions<OpenBankingNgApiOptions> options)
    {
        _adapter = adapter;
        _options = options;
    }

    public string RailCode => _adapter.RailCode;

    public RailCapability Capability => new(
        RailCode: RailCode,
        SupportsIso20022: true,
        SupportsSoapFallback: false,
        Priority: 4);

    public bool IsApplicable(RailDispatchContext context)
    {
        var isConfigured = !string.IsNullOrWhiteSpace(_options.Value.BaseUrl);
        return isConfigured && _eligibilitySpecification.IsSatisfiedBy(context);
    }

    public Task<RailResponse> DispatchAsync(RailRequest request, CancellationToken cancellationToken) =>
        _adapter.SendAsync(request, cancellationToken);
}

public sealed class NpsRailDispatchStrategy : IRailDispatchStrategy
{
    private readonly NpsIso20022RailAdapter _adapter;
    private readonly Specification<RailDispatchContext> _eligibilitySpecification =
        new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Country.Equals("NG", StringComparison.OrdinalIgnoreCase))
            .And(new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.Currency.Equals("NGN", StringComparison.OrdinalIgnoreCase)));

    public NpsRailDispatchStrategy(NpsIso20022RailAdapter adapter)
    {
        _adapter = adapter;
    }

    public string RailCode => _adapter.RailCode;

    public RailCapability Capability => new(
        RailCode: RailCode,
        SupportsIso20022: true,
        SupportsSoapFallback: false,
        Priority: 5);

    public bool IsApplicable(RailDispatchContext context) => _eligibilitySpecification.IsSatisfiedBy(context);

    public Task<RailResponse> DispatchAsync(RailRequest request, CancellationToken cancellationToken) =>
        _adapter.SendAsync(request, cancellationToken);
}

public sealed class NipRailDispatchStrategy : IRailDispatchStrategy
{
    private readonly LegacyNipSoapRailAdapter _adapter;
    private readonly Specification<RailDispatchContext> _eligibilitySpecification =
        new PredicateSpecification<RailDispatchContext>(context => context.RoutingContext.LegacyFallbackAllowed);

    public NipRailDispatchStrategy(LegacyNipSoapRailAdapter adapter)
    {
        _adapter = adapter;
    }

    public string RailCode => _adapter.RailCode;

    public RailCapability Capability => new(
        RailCode: RailCode,
        SupportsIso20022: false,
        SupportsSoapFallback: true,
        Priority: 6);

    public bool IsApplicable(RailDispatchContext context) => _eligibilitySpecification.IsSatisfiedBy(context);

    public Task<RailResponse> DispatchAsync(RailRequest request, CancellationToken cancellationToken) =>
        _adapter.SendAsync(request, cancellationToken);
}

public sealed class DefaultRailStrategySelector : IRailStrategySelector
{
    private readonly IReadOnlyCollection<IRailDispatchStrategy> _strategies;

    public DefaultRailStrategySelector(IEnumerable<IRailDispatchStrategy> strategies)
    {
        _strategies = strategies.ToArray();
    }

    public IReadOnlyCollection<IRailDispatchStrategy> GetAvailableStrategies(RailDispatchContext context)
    {
        return _strategies
            .Where(strategy => strategy.IsApplicable(context))
            .OrderBy(strategy => strategy.Capability.Priority)
            .ToArray();
    }

    public IRailDispatchStrategy Resolve(string railCode, RailDispatchContext context)
    {
        var strategy = _strategies.FirstOrDefault(candidate =>
            candidate.RailCode.Equals(railCode, StringComparison.OrdinalIgnoreCase) &&
            candidate.IsApplicable(context));

        if (strategy is null)
        {
            throw new InvalidOperationException($"No applicable rail strategy found for {railCode}.");
        }

        return strategy;
    }
}
