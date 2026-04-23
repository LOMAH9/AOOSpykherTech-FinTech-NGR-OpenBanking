namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Observability;

public interface ICorrelationContextAccessor
{
    string CorrelationId { get; }
    string CausationId { get; }
}
