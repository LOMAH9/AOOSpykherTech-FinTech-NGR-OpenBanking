using System.Diagnostics;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Observability;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Observability;

public sealed class CorrelationContextAccessor : ICorrelationContextAccessor
{
    public string CorrelationId => Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
    public string CausationId => Activity.Current?.SpanId.ToString() ?? Guid.NewGuid().ToString("N");
}
