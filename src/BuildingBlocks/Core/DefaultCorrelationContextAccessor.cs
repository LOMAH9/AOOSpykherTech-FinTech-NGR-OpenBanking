using System.Diagnostics;

namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Observability;

public sealed class DefaultCorrelationContextAccessor : ICorrelationContextAccessor
{
    public string CorrelationId => Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
    public string CausationId => Activity.Current?.SpanId.ToString() ?? Guid.NewGuid().ToString("N");
}
