using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Functions.Timer;

public sealed class RiskScoringTimerFunctions
{
    private readonly ILogger<RiskScoringTimerFunctions> _logger;

    public RiskScoringTimerFunctions(ILogger<RiskScoringTimerFunctions> logger)
    {
        _logger = logger;
    }

    [Function("RiskScoringHeartbeatTimer")]
    public void Heartbeat([TimerTrigger("0 */15 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("RiskScoring timer heartbeat executed at {UtcNow}", DateTimeOffset.UtcNow);
    }
}

