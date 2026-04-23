using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Services;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure.Persistence;

public sealed class LogCollectionAuditSink : ICollectionAuditSink
{
    private readonly ILogger<LogCollectionAuditSink> _logger;

    public LogCollectionAuditSink(ILogger<LogCollectionAuditSink> logger)
    {
        _logger = logger;
    }

    public Task WriteAuditAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Audit event {EventType} {EventId} Correlation {CorrelationId} Hash {Hash}",
            auditEvent.EventType,
            auditEvent.EventId,
            auditEvent.CorrelationId,
            auditEvent.Hash);

        return Task.CompletedTask;
    }
}
