using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

public interface IRoutingPolicyEngine
{
    RoutingDecision SelectRail(RoutingContext routingContext, IReadOnlyCollection<RailCapability> capabilities);
}

public interface ICanonicalRailMapper<TExternalRequest, TExternalResponse>
{
    TExternalRequest ToExternal(RailRequest canonicalRequest);
    RailResponse ToCanonical(TExternalResponse externalResponse, string requestId, string railCode);
}

public interface IRailAdapter
{
    string RailCode { get; }
    Task<RailResponse> SendAsync(RailRequest request, CancellationToken cancellationToken);
}

public interface IRoutingDecisionStore
{
    Task PersistAsync(RoutingDecision decision, string correlationId, CancellationToken cancellationToken);
}
