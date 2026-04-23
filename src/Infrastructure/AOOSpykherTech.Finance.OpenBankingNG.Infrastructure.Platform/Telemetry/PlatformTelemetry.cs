using Microsoft.ApplicationInsights;
namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Telemetry;

public interface IPlatformTelemetry
{
    void TrackBusinessEvent(string eventName, IDictionary<string, string>? properties = null);
    void TrackException(Exception exception, IDictionary<string, string>? properties = null);
}

public sealed class PlatformTelemetry : IPlatformTelemetry
{
    private readonly TelemetryClient _telemetryClient;

    public PlatformTelemetry(TelemetryClient telemetryClient)
    {
        _telemetryClient = telemetryClient;
    }

    public void TrackBusinessEvent(string eventName, IDictionary<string, string>? properties = null)
    {
        _telemetryClient.TrackEvent(eventName, properties);
    }

    public void TrackException(Exception exception, IDictionary<string, string>? properties = null)
    {
        _telemetryClient.TrackException(exception, properties);
    }
}
