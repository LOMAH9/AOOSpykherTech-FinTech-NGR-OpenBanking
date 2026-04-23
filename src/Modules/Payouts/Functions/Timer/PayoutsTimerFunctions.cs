using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Functions.Timer;

public sealed class PayoutsTimerFunctions
{
    private readonly ILogger<PayoutsTimerFunctions> _logger;

    public PayoutsTimerFunctions(ILogger<PayoutsTimerFunctions> logger)
    {
        _logger = logger;
    }

    [Function("PayoutsHeartbeatTimer")]
    public void Heartbeat([TimerTrigger("0 */15 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Payouts timer heartbeat executed at {UtcNow}", DateTimeOffset.UtcNow);
    }
}

