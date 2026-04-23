using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Persistence;

public sealed class InMemoryRoutingDecisionStore : IRoutingDecisionStore
{
    private readonly List<(RoutingDecision Decision, string CorrelationId)> _decisions = [];

    public Task PersistAsync(RoutingDecision decision, string correlationId, CancellationToken cancellationToken)
    {
        _decisions.Add((decision, correlationId));
        return Task.CompletedTask;
    }
}
