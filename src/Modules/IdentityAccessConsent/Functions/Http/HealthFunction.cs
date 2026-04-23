using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions;

public sealed class HealthFunction : BuildingBlocks.FunctionApp.Health.HealthCheckFunction
{
    [Function("IdentityAccessConsentHealth")]
    public HttpResponseData RunCheck([HttpTrigger(AuthorizationLevel.Function, "get", Route = "health")] HttpRequestData req)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        response.WriteString("ok");
        return response;
    }
}
