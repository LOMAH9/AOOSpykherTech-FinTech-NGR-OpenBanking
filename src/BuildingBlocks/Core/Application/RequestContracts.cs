namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;

public interface IRequireAuthorization
{
    string PolicyName { get; }
}

public interface IIdempotentCommand
{
    string IdempotencyKey { get; }
}

public interface IRequestAuthorizer
{
    Task EnsureAuthorizedAsync(string policyName, CancellationToken cancellationToken);
}
