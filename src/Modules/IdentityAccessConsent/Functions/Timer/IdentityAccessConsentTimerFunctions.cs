using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions.Timer;

public sealed class IdentityAccessConsentTimerFunctions
{
    private readonly ILogger<IdentityAccessConsentTimerFunctions> _logger;

    public IdentityAccessConsentTimerFunctions(ILogger<IdentityAccessConsentTimerFunctions> logger)
    {
        _logger = logger;
    }

    [Function("IdentityAccessConsentHeartbeatTimer")]
    public void Heartbeat([TimerTrigger("0 */15 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("IdentityAccessConsent timer heartbeat executed at {UtcNow}", DateTimeOffset.UtcNow);
    }
}
