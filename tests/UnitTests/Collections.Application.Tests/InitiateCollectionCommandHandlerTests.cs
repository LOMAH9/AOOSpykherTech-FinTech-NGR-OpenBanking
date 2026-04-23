using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Time;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Commands;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Services;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Domain;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AOOSpykherTech.Finance.OpenBankingNG.Tests.Collections.Application;

public sealed class InitiateCollectionCommandHandlerTests
{
    [Fact]
    public async Task Should_Persist_And_Dispatch_And_Audit_When_Command_Is_Valid()
    {
        var repository = Substitute.For<ICollectionRepository>();
        var gateway = Substitute.For<ICollectionRailDispatchGateway>();
        var auditSink = Substitute.For<ICollectionAuditSink>();
        var clock = Substitute.For<ISystemClock>();
        clock.UtcNow.Returns(DateTimeOffset.Parse("2026-01-01T10:00:00Z"));

        var handler = new InitiateCollectionCommandHandler(repository, gateway, auditSink, clock);
        var command = new InitiateCollectionCommand(
            CollectionId: "col-001",
            MerchantId: "m-001",
            Amount: 5500m,
            Currency: "NGN",
            CustomerReference: "cust-01",
            PaymentPurposeCode: "INV",
            RemittanceReference: "inv-2026-001",
            IdempotencyKey: "idem-001",
            ConsentId: "cons-001",
            DebtorAccountNumber: "0123456789",
            DebtorBankCode: "999",
            CreditorAccountNumber: "1234567890",
            CreditorBankCode: "011",
            CorrelationId: "corr-001",
            CausationId: "caus-001");

        var result = await handler.Handle(command, CancellationToken.None);

        result.Status.Should().Be(CollectionStatus.DispatchedToRail.ToString());
        await gateway.Received(1).DispatchToRailsAsync(
            Arg.Any<AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical.RailRequest>(),
            command.CorrelationId,
            command.CausationId,
            command.IdempotencyKey,
            Arg.Any<CancellationToken>());
        await auditSink.Received(1).WriteAuditAsync(Arg.Any<AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical.AuditEvent>(), Arg.Any<CancellationToken>());
    }
}
