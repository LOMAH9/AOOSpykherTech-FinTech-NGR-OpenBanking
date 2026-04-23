using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Services;

public interface ICollectionRailDispatchGateway
{
    Task DispatchToRailsAsync(
        RailRequest railRequest,
        string correlationId,
        string causationId,
        string idempotencyKey,
        CancellationToken cancellationToken);
}

public interface ICollectionAuditSink
{
    Task WriteAuditAsync(AuditEvent auditEvent, CancellationToken cancellationToken);
}
