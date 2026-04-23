using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Azure.Cosmos;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Data;

public interface ICosmosDocumentStore
{
    Task UpsertAsync<T>(string containerName, string id, string partitionKey, T document, CancellationToken cancellationToken);
    Task<T?> ReadAsync<T>(string containerName, string id, string partitionKey, CancellationToken cancellationToken);
}

public sealed class CosmosDocumentStore : ICosmosDocumentStore
{
    private readonly CosmosClient _client;
    private readonly CosmosOptions _options;

    public CosmosDocumentStore(CosmosClient client, IOptions<CosmosOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task UpsertAsync<T>(string containerName, string id, string partitionKey, T document, CancellationToken cancellationToken)
    {
        var container = _client.GetContainer(_options.DatabaseName, containerName);
        var payload = JsonSerializer.SerializeToNode(document)!.AsObject();
        payload["id"] = id;
        await container.UpsertItemAsync(payload, new PartitionKey(partitionKey), cancellationToken: cancellationToken);
    }

    public async Task<T?> ReadAsync<T>(string containerName, string id, string partitionKey, CancellationToken cancellationToken)
    {
        var container = _client.GetContainer(_options.DatabaseName, containerName);

        try
        {
            var response = await container.ReadItemAsync<T>(id, new PartitionKey(partitionKey), cancellationToken: cancellationToken);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return default;
        }
    }
}
