using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Functions.Timer;

public sealed class RailsTimerFunctions
{
    private readonly ILogger<RailsTimerFunctions> _logger;

    public RailsTimerFunctions(ILogger<RailsTimerFunctions> logger)
    {
        _logger = logger;
    }

    [Function("RailsHeartbeatTimer")]
    public void Heartbeat([TimerTrigger("0 */15 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Rails timer heartbeat executed at {UtcNow}", DateTimeOffset.UtcNow);
    }
}
