using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Functions.Timer;

public sealed class CashflowAnalyticsIntelTimerFunctions
{
    private readonly ILogger<CashflowAnalyticsIntelTimerFunctions> _logger;

    public CashflowAnalyticsIntelTimerFunctions(ILogger<CashflowAnalyticsIntelTimerFunctions> logger)
    {
        _logger = logger;
    }

    [Function("CashflowAnalyticsIntelHeartbeatTimer")]
    public void Heartbeat([TimerTrigger("0 */15 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("CashflowAnalyticsIntel timer heartbeat executed at {UtcNow}", DateTimeOffset.UtcNow);
    }
}

