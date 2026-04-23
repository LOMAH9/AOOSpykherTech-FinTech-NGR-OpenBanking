using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Functions;

public sealed class HealthFunction
{
    [Function("CollectionsHealth")]
    public HttpResponseData Run([HttpTrigger(AuthorizationLevel.Function, "get", Route = "health")] HttpRequestData req)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        response.WriteString("ok");
        return response;
    }
}
