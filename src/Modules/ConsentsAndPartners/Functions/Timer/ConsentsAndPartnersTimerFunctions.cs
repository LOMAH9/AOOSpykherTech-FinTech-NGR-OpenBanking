using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Functions.Timer;

public sealed class ConsentsAndPartnersTimerFunctions
{
    private readonly ILogger<ConsentsAndPartnersTimerFunctions> _logger;

    public ConsentsAndPartnersTimerFunctions(ILogger<ConsentsAndPartnersTimerFunctions> logger)
    {
        _logger = logger;
    }

    [Function("ConsentsAndPartnersHeartbeatTimer")]
    public void Heartbeat([TimerTrigger("0 */15 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("ConsentsAndPartners timer heartbeat executed at {UtcNow}", DateTimeOffset.UtcNow);
    }
}

