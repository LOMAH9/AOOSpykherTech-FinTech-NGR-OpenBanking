using FluentAssertions;
using NetArchTest.Rules;
using Xunit;

namespace AOOSpykherTech.Finance.OpenBankingNG.Tests.Architecture;

public sealed class DomainArchitectureTests
{
    [Fact]
    public void Collections_Domain_Should_Not_Depend_On_Infrastructure()
    {
        var result = Types.InAssembly(typeof(AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Domain.CollectionAggregate).Assembly)
            .ShouldNot()
            .HaveDependencyOn("AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure")
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }
}
