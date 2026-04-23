using FluentAssertions;
using Xunit;

namespace AOOSpykherTech.Finance.OpenBankingNG.Tests.Collections.Functions.Integration;

public sealed class WiringSmokeTests
{
    [Fact]
    public void Should_Load_Collections_Functions_Assembly()
    {
        var assembly = typeof(AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Functions.CollectionIngressFunctions).Assembly;
        assembly.FullName.Should().NotBeNullOrWhiteSpace();
    }
}
