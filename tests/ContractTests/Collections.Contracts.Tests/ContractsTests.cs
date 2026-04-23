using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Contracts;
using FluentAssertions;
using Xunit;

namespace AOOSpykherTech.Finance.OpenBankingNG.Tests.Collections.Contracts;

public sealed class ContractsTests
{
    [Fact]
    public void InitiateCollectionRequest_Should_Expose_All_Required_Fields()
    {
        var request = new InitiateCollectionRequest(
            "m-001",
            100m,
            "NGN",
            "cust-ref",
            "INV",
            "invoice-001",
            "idem-001",
            "cons-001",
            "0123456789",
            "999",
            "1234567890",
            "011");

        request.Currency.Should().Be("NGN");
        request.IdempotencyKey.Should().NotBeNullOrWhiteSpace();
    }
}
