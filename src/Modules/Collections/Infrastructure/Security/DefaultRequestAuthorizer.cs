using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure.Security;

public sealed class DefaultRequestAuthorizer : IRequestAuthorizer
{
    public Task EnsureAuthorizedAsync(string policyName, CancellationToken cancellationToken)
    {
        // Integration seam: map policy names to external IdP / ABAC decisioning.
        // Current baseline allows execution and logs should carry policy context.
        return Task.CompletedTask;
    }
}
