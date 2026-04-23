namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Health;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;

public class HealthCheckFunction
{
    [Function("BuildingBlocksHealth")]
    public HttpResponseData Run([HttpTrigger(AuthorizationLevel.Function, "get", Route = "health/building-blocks")] HttpRequestData req)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        response.WriteString("ok");
        return response;
    }
}
