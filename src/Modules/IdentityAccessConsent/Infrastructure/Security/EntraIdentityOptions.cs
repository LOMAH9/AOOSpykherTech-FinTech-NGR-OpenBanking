using System.ComponentModel.DataAnnotations;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Security;

public sealed class EntraIdentityOptions
{
    [Range(0, 600)]
    public int ClockSkewSeconds { get; set; } = 120;

    public Dictionary<string, string[]> PolicyScopeRequirements { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, string[]> PolicyRoleRequirements { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public EntraB2BOptions B2B { get; set; } = new();

    public EntraB2COptions B2C { get; set; } = new();
}

public sealed class EntraB2BOptions
{
    public bool Enabled { get; set; } = true;

    public string? TenantId { get; set; }

    public string? ClientId { get; set; }

    public string[] AdditionalAudiences { get; set; } = [];

    public string? MetadataAddress { get; set; }
}

public sealed class EntraB2COptions
{
    public bool Enabled { get; set; } = true;

    public string? AuthorityHost { get; set; }

    public string? TenantDomain { get; set; }

    public string? ClientId { get; set; }

    public string? PrimaryPolicy { get; set; }

    public string[] AdditionalPolicies { get; set; } = [];

    public string[] AdditionalAudiences { get; set; } = [];
}
