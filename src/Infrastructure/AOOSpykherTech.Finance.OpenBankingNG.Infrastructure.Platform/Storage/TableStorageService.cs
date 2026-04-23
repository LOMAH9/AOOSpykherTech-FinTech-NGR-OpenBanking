using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Storage;

public interface ITableStorageService
{
    Task UpsertEntityAsync(string partitionKey, string rowKey, IDictionary<string, object> properties, CancellationToken cancellationToken);
    Task<TableEntity?> GetEntityAsync(string partitionKey, string rowKey, CancellationToken cancellationToken);
}

public sealed class TableStorageService : ITableStorageService
{
    private readonly TableClient _tableClient;

    public TableStorageService(IOptions<TableStorageOptions> options)
    {
        var tableOptions = options.Value;
        _tableClient = new TableClient(tableOptions.ConnectionString, tableOptions.TableName);
        _tableClient.CreateIfNotExists();
    }

    public async Task UpsertEntityAsync(string partitionKey, string rowKey, IDictionary<string, object> properties, CancellationToken cancellationToken)
    {
        var entity = new TableEntity(partitionKey, rowKey);
        foreach (var property in properties)
        {
            entity[property.Key] = property.Value;
        }

        await _tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace, cancellationToken);
    }

    public async Task<TableEntity?> GetEntityAsync(string partitionKey, string rowKey, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _tableClient.GetEntityAsync<TableEntity>(partitionKey, rowKey, cancellationToken: cancellationToken);
            return response.Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }
}
