using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure;

public sealed class DefaultRoutingPolicyEngine : IRoutingPolicyEngine
{
    public RoutingDecision SelectRail(RoutingContext routingContext, IReadOnlyCollection<RailCapability> capabilities)
    {
        if (capabilities.Count == 0)
        {
            throw new InvalidOperationException("No rail capabilities available to route payment.");
        }

        var selected = capabilities
            .OrderBy(capability => capability.Priority)
            .First();

        var reason = selected.RailCode switch
        {
            "OPAY" => "OPAY_REALTIME_ROUTE",
            "MONIEPOINT" => "MONIEPOINT_ROUTE",
            "PAYSTACK" => "PAYSTACK_ROUTE",
            "OBNG" => "OPENBANKING_NG_ROUTE",
            "NPS" => "PRIMARY_ISO20022",
            "NIP" => "LEGACY_FALLBACK",
            _ => "DEFAULT_PRIORITY_ROUTE"
        };

        return new RoutingDecision(
            DecisionId: Guid.NewGuid().ToString("N"),
            SelectedRail: selected.RailCode,
            ReasonCode: reason,
            Rationale: $"Selected {selected.RailCode} based on strategy capability priority and routing policy.",
            DecisionedAtUtc: DateTimeOffset.UtcNow);
    }
}
