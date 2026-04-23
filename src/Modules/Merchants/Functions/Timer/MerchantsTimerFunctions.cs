using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Functions.Timer;

public sealed class MerchantsTimerFunctions
{
    private readonly ILogger<MerchantsTimerFunctions> _logger;

    public MerchantsTimerFunctions(ILogger<MerchantsTimerFunctions> logger)
    {
        _logger = logger;
    }

    [Function("MerchantsHeartbeatTimer")]
    public void Heartbeat([TimerTrigger("0 */15 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Merchants timer heartbeat executed at {UtcNow}", DateTimeOffset.UtcNow);
    }
}
