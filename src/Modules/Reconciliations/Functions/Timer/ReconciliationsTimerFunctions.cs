using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Functions.Timer;

public sealed class ReconciliationsTimerFunctions
{
    private readonly ILogger<ReconciliationsTimerFunctions> _logger;

    public ReconciliationsTimerFunctions(ILogger<ReconciliationsTimerFunctions> logger)
    {
        _logger = logger;
    }

    [Function("ReconciliationsHeartbeatTimer")]
    public void Heartbeat([TimerTrigger("0 */15 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Reconciliations timer heartbeat executed at {UtcNow}", DateTimeOffset.UtcNow);
    }
}

