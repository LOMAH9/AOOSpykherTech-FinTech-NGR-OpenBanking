using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

public sealed record RailDispatchContext(
    RoutingContext RoutingContext,
    PaymentInstruction Instruction,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey);

public interface ISpecification<in T>
{
    bool IsSatisfiedBy(T candidate);
}

public abstract class Specification<T> : ISpecification<T>
{
    public abstract bool IsSatisfiedBy(T candidate);

    public Specification<T> And(Specification<T> right) => new AndSpecification<T>(this, right);

    public Specification<T> Or(Specification<T> right) => new OrSpecification<T>(this, right);
}

public sealed class PredicateSpecification<T> : Specification<T>
{
    private readonly Func<T, bool> _predicate;

    public PredicateSpecification(Func<T, bool> predicate)
    {
        _predicate = predicate;
    }

    public override bool IsSatisfiedBy(T candidate) => _predicate(candidate);
}

internal sealed class AndSpecification<T> : Specification<T>
{
    private readonly Specification<T> _left;
    private readonly Specification<T> _right;

    public AndSpecification(Specification<T> left, Specification<T> right)
    {
        _left = left;
        _right = right;
    }

    public override bool IsSatisfiedBy(T candidate) => _left.IsSatisfiedBy(candidate) && _right.IsSatisfiedBy(candidate);
}

internal sealed class OrSpecification<T> : Specification<T>
{
    private readonly Specification<T> _left;
    private readonly Specification<T> _right;

    public OrSpecification(Specification<T> left, Specification<T> right)
    {
        _left = left;
        _right = right;
    }

    public override bool IsSatisfiedBy(T candidate) => _left.IsSatisfiedBy(candidate) || _right.IsSatisfiedBy(candidate);
}

public interface IRailDispatchStrategy
{
    string RailCode { get; }
    RailCapability Capability { get; }
    bool IsApplicable(RailDispatchContext context);
    Task<RailResponse> DispatchAsync(RailRequest request, CancellationToken cancellationToken);
}

public interface IRailStrategySelector
{
    IReadOnlyCollection<IRailDispatchStrategy> GetAvailableStrategies(RailDispatchContext context);
    IRailDispatchStrategy Resolve(string railCode, RailDispatchContext context);
}
