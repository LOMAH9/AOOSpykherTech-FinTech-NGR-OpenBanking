using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Security;

public interface IKeyVaultSecretProvider
{
    Task<string?> GetSecretAsync(string name, CancellationToken cancellationToken);
}

public sealed class KeyVaultSecretProvider : IKeyVaultSecretProvider
{
    private readonly SecretClient _secretClient;

    public KeyVaultSecretProvider(IOptions<KeyVaultOptions> options)
    {
        _secretClient = new SecretClient(new Uri(options.Value.VaultUri), new DefaultAzureCredential());
    }

    public async Task<string?> GetSecretAsync(string name, CancellationToken cancellationToken)
    {
        try
        {
            var secret = await _secretClient.GetSecretAsync(name, cancellationToken: cancellationToken);
            return secret.Value.Value;
        }
        catch
        {
            return null;
        }
    }
}
