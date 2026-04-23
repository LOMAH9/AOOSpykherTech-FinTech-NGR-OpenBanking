using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Functions.Timer;

public sealed class CollectionsTimerFunctions
{
    private readonly ILogger<CollectionsTimerFunctions> _logger;

    public CollectionsTimerFunctions(ILogger<CollectionsTimerFunctions> logger)
    {
        _logger = logger;
    }

    [Function("CollectionsHeartbeatTimer")]
    public void Heartbeat([TimerTrigger("0 */15 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Collections timer heartbeat executed at {UtcNow}", DateTimeOffset.UtcNow);
    }
}
