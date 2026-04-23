using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Time;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Infrastructure.Persistence;
using FluentAssertions;
using Xunit;

namespace AOOSpykherTech.Finance.OpenBankingNG.Tests.Merchants.Application;

public sealed class MerchantOnboardingWorkflowTests
{
    [Fact]
    public async Task Should_Approve_Onboarding_When_All_Compliance_Checks_Pass()
    {
        var repository = new InMemoryMerchantOnboardingRepository();
        var clock = new FixedSystemClock(DateTimeOffset.Parse("2026-01-02T10:00:00Z"));
        var outbound = new InMemoryOutboundDispatcher();

        var startHandler = new StartMerchantOnboardingCommandHandler(repository, new NoopAuditSink(), clock);
        var kycHandler = new ExecuteMerchantKycCommandHandler(repository, new PassingKycService(), new NoopAuditSink(), clock);
        var dueDiligenceHandler = new ExecuteMerchantDueDiligenceCommandHandler(repository, new LowRiskDueDiligenceService(), new NoopAuditSink(), clock);
        var verificationHandler = new ExecuteMerchantVerificationCommandHandler(repository, new PassingVerificationService(), new NoopAuditSink(), clock);
        var finalizeHandler = new FinalizeMerchantOnboardingCommandHandler(repository, outbound, new NoopAuditSink(), clock);

        var startCommand = BuildStartCommand();
        await startHandler.Handle(startCommand, CancellationToken.None);
        await kycHandler.Handle(new ExecuteMerchantKycCommand(startCommand.OnboardingId, startCommand.CorrelationId, startCommand.CausationId), CancellationToken.None);
        await dueDiligenceHandler.Handle(new ExecuteMerchantDueDiligenceCommand(startCommand.OnboardingId, startCommand.CorrelationId, startCommand.CausationId), CancellationToken.None);
        await verificationHandler.Handle(new ExecuteMerchantVerificationCommand(startCommand.OnboardingId, startCommand.CorrelationId, startCommand.CausationId), CancellationToken.None);

        var result = await finalizeHandler.Handle(
            new FinalizeMerchantOnboardingCommand(startCommand.OnboardingId, startCommand.CorrelationId, startCommand.CausationId),
            CancellationToken.None);

        result.Decision.Should().Be(MerchantOnboardingDecision.Approved.ToString());
        result.Status.Should().Be(MerchantOnboardingStatus.Approved.ToString());
        outbound.LastResult.Should().NotBeNull();
        outbound.LastResult!.Decision.Should().Be(MerchantOnboardingDecision.Approved.ToString());
    }

    [Fact]
    public async Task Should_Request_ManualReview_When_Pep_Risk_Is_Detected()
    {
        var repository = new InMemoryMerchantOnboardingRepository();
        var clock = new FixedSystemClock(DateTimeOffset.Parse("2026-01-02T10:00:00Z"));
        var outbound = new InMemoryOutboundDispatcher();

        var startHandler = new StartMerchantOnboardingCommandHandler(repository, new NoopAuditSink(), clock);
        var kycHandler = new ExecuteMerchantKycCommandHandler(repository, new PassingKycService(), new NoopAuditSink(), clock);
        var dueDiligenceHandler = new ExecuteMerchantDueDiligenceCommandHandler(repository, new PepRiskDueDiligenceService(), new NoopAuditSink(), clock);
        var verificationHandler = new ExecuteMerchantVerificationCommandHandler(repository, new PassingVerificationService(), new NoopAuditSink(), clock);
        var finalizeHandler = new FinalizeMerchantOnboardingCommandHandler(repository, outbound, new NoopAuditSink(), clock);

        var startCommand = BuildStartCommand();
        await startHandler.Handle(startCommand, CancellationToken.None);
        await kycHandler.Handle(new ExecuteMerchantKycCommand(startCommand.OnboardingId, startCommand.CorrelationId, startCommand.CausationId), CancellationToken.None);
        await dueDiligenceHandler.Handle(new ExecuteMerchantDueDiligenceCommand(startCommand.OnboardingId, startCommand.CorrelationId, startCommand.CausationId), CancellationToken.None);
        await verificationHandler.Handle(new ExecuteMerchantVerificationCommand(startCommand.OnboardingId, startCommand.CorrelationId, startCommand.CausationId), CancellationToken.None);

        var result = await finalizeHandler.Handle(
            new FinalizeMerchantOnboardingCommand(startCommand.OnboardingId, startCommand.CorrelationId, startCommand.CausationId),
            CancellationToken.None);

        result.Decision.Should().Be(MerchantOnboardingDecision.ManualReview.ToString());
        result.Status.Should().Be(MerchantOnboardingStatus.ManualReview.ToString());
    }

    private static StartMerchantOnboardingCommand BuildStartCommand()
    {
        return new StartMerchantOnboardingCommand(
            OnboardingId: Guid.NewGuid().ToString("N"),
            MerchantId: "merchant-001",
            Identity: new MerchantIdentityData(
                "Test Merchant Limited",
                "RC-12345",
                "1234567890",
                "12345678901",
                null,
                "merchant@test.ng",
                "08000000000",
                "Lagos, Nigeria",
                "6012"),
            Settlement: new MerchantSettlementProfile("0123456789", "999", "Test Merchant Limited"),
            Documents:
            [
                new MerchantOnboardingDocument("government-id", "blob://kyc/id.pdf", "abc1234567890def"),
                new MerchantOnboardingDocument("proof-of-address", "blob://kyc/address.pdf", "def1234567890abc")
            ],
            InitiatedBy: "tester",
            CorrelationId: "corr-001",
            CausationId: "caus-001",
            IdempotencyKey: "idem-001");
    }

    private sealed class FixedSystemClock : ISystemClock
    {
        public FixedSystemClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }

    private sealed class NoopAuditSink : IMerchantOnboardingAuditSink
    {
        public Task WriteAsync(MerchantOnboardingAuditRecord record, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryOutboundDispatcher : IMerchantsOutboundDispatcher
    {
        public MerchantOnboardingWorkflowResult? LastResult { get; private set; }

        public Task DispatchOnboardingOutcomeAsync(MerchantOnboardingWorkflowResult result, CancellationToken cancellationToken)
        {
            LastResult = result;
            return Task.CompletedTask;
        }
    }

    private sealed class PassingKycService : IMerchantKycService
    {
        public Task<MerchantKycAssessment> ExecuteAsync(MerchantIdentityData identity, IReadOnlyCollection<MerchantOnboardingDocument> documents, CancellationToken cancellationToken)
        {
            return Task.FromResult(new MerchantKycAssessment(true, true, true, true, true, "ok", []));
        }
    }

    private sealed class PassingVerificationService : IMerchantVerificationService
    {
        public Task<MerchantVerificationAssessment> ExecuteAsync(MerchantIdentityData identity, MerchantSettlementProfile settlement, CancellationToken cancellationToken)
        {
            return Task.FromResult(new MerchantVerificationAssessment(true, true, true, true, true, "ok", []));
        }
    }

    private sealed class LowRiskDueDiligenceService : IMerchantDueDiligenceService
    {
        public Task<MerchantDueDiligenceAssessment> ExecuteAsync(MerchantIdentityData identity, CancellationToken cancellationToken)
        {
            return Task.FromResult(new MerchantDueDiligenceAssessment(true, true, true, true, false, false, false, 20, true, "ok", []));
        }
    }

    private sealed class PepRiskDueDiligenceService : IMerchantDueDiligenceService
    {
        public Task<MerchantDueDiligenceAssessment> ExecuteAsync(MerchantIdentityData identity, CancellationToken cancellationToken)
        {
            return Task.FromResult(new MerchantDueDiligenceAssessment(true, true, true, true, false, true, false, 55, true, "pep", ["PEP match"]));
        }
    }
}
