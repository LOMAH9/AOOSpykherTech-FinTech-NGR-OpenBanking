using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Time;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain;
using FluentValidation;
using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Application;

public sealed record StartMerchantOnboardingCommand(
    string OnboardingId,
    string MerchantId,
    MerchantIdentityData Identity,
    MerchantSettlementProfile Settlement,
    IReadOnlyCollection<MerchantOnboardingDocument> Documents,
    string InitiatedBy,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<MerchantOnboardingStartedResult>, IIdempotentCommand, IRequireAuthorization
{
    public string PolicyName => "merchants.onboarding.start";
}

public sealed record MerchantOnboardingStartedResult(
    string OnboardingId,
    string MerchantId,
    string Status,
    string CorrelationId);

public sealed record ExecuteMerchantKycCommand(
    string OnboardingId,
    string CorrelationId,
    string CausationId) : IRequest<MerchantKycAssessment>;

public sealed record ExecuteMerchantDueDiligenceCommand(
    string OnboardingId,
    string CorrelationId,
    string CausationId) : IRequest<MerchantDueDiligenceAssessment>;

public sealed record ExecuteMerchantVerificationCommand(
    string OnboardingId,
    string CorrelationId,
    string CausationId) : IRequest<MerchantVerificationAssessment>;

public sealed record FinalizeMerchantOnboardingCommand(
    string OnboardingId,
    string CorrelationId,
    string CausationId) : IRequest<MerchantOnboardingWorkflowResult>;

public sealed record MerchantOnboardingWorkflowResult(
    string OnboardingId,
    string MerchantId,
    string Status,
    string Decision,
    string Reason,
    string CorrelationId);

public interface IMerchantsOutboundDispatcher
{
    Task DispatchOnboardingOutcomeAsync(MerchantOnboardingWorkflowResult result, CancellationToken cancellationToken);
}

public sealed class StartMerchantOnboardingCommandHandler : IRequestHandler<StartMerchantOnboardingCommand, MerchantOnboardingStartedResult>
{
    private readonly IMerchantOnboardingRepository _repository;
    private readonly IMerchantOnboardingAuditSink _auditSink;
    private readonly ISystemClock _clock;

    public StartMerchantOnboardingCommandHandler(
        IMerchantOnboardingRepository repository,
        IMerchantOnboardingAuditSink auditSink,
        ISystemClock clock)
    {
        _repository = repository;
        _auditSink = auditSink;
        _clock = clock;
    }

    public async Task<MerchantOnboardingStartedResult> Handle(StartMerchantOnboardingCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetAsync(request.OnboardingId, cancellationToken);
        if (existing is not null)
        {
            return new MerchantOnboardingStartedResult(existing.OnboardingId, existing.MerchantId, existing.Status.ToString(), request.CorrelationId);
        }

        var aggregate = MerchantOnboardingAggregate.Create(
            request.OnboardingId,
            request.MerchantId,
            request.Identity,
            request.Settlement,
            request.Documents,
            request.InitiatedBy,
            request.CorrelationId,
            request.CausationId,
            request.IdempotencyKey,
            _clock.UtcNow);

        await _repository.AddAsync(aggregate, cancellationToken);
        await _auditSink.WriteAsync(
            new MerchantOnboardingAuditRecord(
                Guid.NewGuid().ToString("N"),
                aggregate.OnboardingId,
                aggregate.MerchantId,
                Stage: "onboarding.initiated",
                Status: aggregate.Status.ToString(),
                request.CorrelationId,
                _clock.UtcNow,
                DetailsHash: ComputeAuditHash(aggregate.MerchantId + aggregate.Identity.RcNumber + aggregate.Identity.Bvn)),
            cancellationToken);

        return new MerchantOnboardingStartedResult(
            aggregate.OnboardingId,
            aggregate.MerchantId,
            aggregate.Status.ToString(),
            request.CorrelationId);
    }

    private static string ComputeAuditHash(string payload)
    {
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(payload)));
    }
}

public sealed class ExecuteMerchantKycCommandHandler : IRequestHandler<ExecuteMerchantKycCommand, MerchantKycAssessment>
{
    private readonly IMerchantOnboardingRepository _repository;
    private readonly IMerchantKycService _kycService;
    private readonly IMerchantOnboardingAuditSink _auditSink;
    private readonly ISystemClock _clock;

    public ExecuteMerchantKycCommandHandler(
        IMerchantOnboardingRepository repository,
        IMerchantKycService kycService,
        IMerchantOnboardingAuditSink auditSink,
        ISystemClock clock)
    {
        _repository = repository;
        _kycService = kycService;
        _auditSink = auditSink;
        _clock = clock;
    }

    public async Task<MerchantKycAssessment> Handle(ExecuteMerchantKycCommand request, CancellationToken cancellationToken)
    {
        var aggregate = await _repository.GetAsync(request.OnboardingId, cancellationToken)
            ?? throw new InvalidOperationException("Onboarding record not found.");

        var assessment = await _kycService.ExecuteAsync(aggregate.Identity, aggregate.Documents.ToList(), cancellationToken);
        aggregate.CompleteKyc(assessment, _clock.UtcNow);
        await _repository.UpdateAsync(aggregate, cancellationToken);

        await _auditSink.WriteAsync(
            new MerchantOnboardingAuditRecord(
                Guid.NewGuid().ToString("N"),
                aggregate.OnboardingId,
                aggregate.MerchantId,
                Stage: "onboarding.kyc.completed",
                Status: aggregate.Status.ToString(),
                request.CorrelationId,
                _clock.UtcNow,
                DetailsHash: ComputeAuditHash(string.Join('|', assessment.Findings))),
            cancellationToken);

        return assessment;
    }

    private static string ComputeAuditHash(string payload)
    {
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(payload)));
    }
}

public sealed class ExecuteMerchantDueDiligenceCommandHandler : IRequestHandler<ExecuteMerchantDueDiligenceCommand, MerchantDueDiligenceAssessment>
{
    private readonly IMerchantOnboardingRepository _repository;
    private readonly IMerchantDueDiligenceService _dueDiligenceService;
    private readonly IMerchantOnboardingAuditSink _auditSink;
    private readonly ISystemClock _clock;

    public ExecuteMerchantDueDiligenceCommandHandler(
        IMerchantOnboardingRepository repository,
        IMerchantDueDiligenceService dueDiligenceService,
        IMerchantOnboardingAuditSink auditSink,
        ISystemClock clock)
    {
        _repository = repository;
        _dueDiligenceService = dueDiligenceService;
        _auditSink = auditSink;
        _clock = clock;
    }

    public async Task<MerchantDueDiligenceAssessment> Handle(ExecuteMerchantDueDiligenceCommand request, CancellationToken cancellationToken)
    {
        var aggregate = await _repository.GetAsync(request.OnboardingId, cancellationToken)
            ?? throw new InvalidOperationException("Onboarding record not found.");

        var assessment = await _dueDiligenceService.ExecuteAsync(aggregate.Identity, cancellationToken);
        aggregate.CompleteDueDiligence(assessment, _clock.UtcNow);
        await _repository.UpdateAsync(aggregate, cancellationToken);

        await _auditSink.WriteAsync(
            new MerchantOnboardingAuditRecord(
                Guid.NewGuid().ToString("N"),
                aggregate.OnboardingId,
                aggregate.MerchantId,
                Stage: "onboarding.due_diligence.completed",
                Status: aggregate.Status.ToString(),
                request.CorrelationId,
                _clock.UtcNow,
                DetailsHash: ComputeAuditHash($"{assessment.RiskScore}:{string.Join('|', assessment.Findings)}")),
            cancellationToken);

        return assessment;
    }

    private static string ComputeAuditHash(string payload)
    {
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(payload)));
    }
}

public sealed class ExecuteMerchantVerificationCommandHandler : IRequestHandler<ExecuteMerchantVerificationCommand, MerchantVerificationAssessment>
{
    private readonly IMerchantOnboardingRepository _repository;
    private readonly IMerchantVerificationService _verificationService;
    private readonly IMerchantOnboardingAuditSink _auditSink;
    private readonly ISystemClock _clock;

    public ExecuteMerchantVerificationCommandHandler(
        IMerchantOnboardingRepository repository,
        IMerchantVerificationService verificationService,
        IMerchantOnboardingAuditSink auditSink,
        ISystemClock clock)
    {
        _repository = repository;
        _verificationService = verificationService;
        _auditSink = auditSink;
        _clock = clock;
    }

    public async Task<MerchantVerificationAssessment> Handle(ExecuteMerchantVerificationCommand request, CancellationToken cancellationToken)
    {
        var aggregate = await _repository.GetAsync(request.OnboardingId, cancellationToken)
            ?? throw new InvalidOperationException("Onboarding record not found.");

        var assessment = await _verificationService.ExecuteAsync(aggregate.Identity, aggregate.Settlement, cancellationToken);
        aggregate.CompleteVerification(assessment, _clock.UtcNow);
        await _repository.UpdateAsync(aggregate, cancellationToken);

        await _auditSink.WriteAsync(
            new MerchantOnboardingAuditRecord(
                Guid.NewGuid().ToString("N"),
                aggregate.OnboardingId,
                aggregate.MerchantId,
                Stage: "onboarding.verification.completed",
                Status: aggregate.Status.ToString(),
                request.CorrelationId,
                _clock.UtcNow,
                DetailsHash: ComputeAuditHash(string.Join('|', assessment.Findings))),
            cancellationToken);

        return assessment;
    }

    private static string ComputeAuditHash(string payload)
    {
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(payload)));
    }
}

public sealed class FinalizeMerchantOnboardingCommandHandler : IRequestHandler<FinalizeMerchantOnboardingCommand, MerchantOnboardingWorkflowResult>
{
    private readonly IMerchantOnboardingRepository _repository;
    private readonly IMerchantsOutboundDispatcher _outboundDispatcher;
    private readonly IMerchantOnboardingAuditSink _auditSink;
    private readonly ISystemClock _clock;

    public FinalizeMerchantOnboardingCommandHandler(
        IMerchantOnboardingRepository repository,
        IMerchantsOutboundDispatcher outboundDispatcher,
        IMerchantOnboardingAuditSink auditSink,
        ISystemClock clock)
    {
        _repository = repository;
        _outboundDispatcher = outboundDispatcher;
        _auditSink = auditSink;
        _clock = clock;
    }

    public async Task<MerchantOnboardingWorkflowResult> Handle(FinalizeMerchantOnboardingCommand request, CancellationToken cancellationToken)
    {
        var aggregate = await _repository.GetAsync(request.OnboardingId, cancellationToken)
            ?? throw new InvalidOperationException("Onboarding record not found.");

        var decision = Decide(aggregate, out var reason);
        aggregate.Finalize(decision, reason, _clock.UtcNow);
        await _repository.UpdateAsync(aggregate, cancellationToken);

        var result = new MerchantOnboardingWorkflowResult(
            aggregate.OnboardingId,
            aggregate.MerchantId,
            aggregate.Status.ToString(),
            decision.ToString(),
            reason,
            request.CorrelationId);

        await _outboundDispatcher.DispatchOnboardingOutcomeAsync(result, cancellationToken);

        await _auditSink.WriteAsync(
            new MerchantOnboardingAuditRecord(
                Guid.NewGuid().ToString("N"),
                aggregate.OnboardingId,
                aggregate.MerchantId,
                Stage: "onboarding.finalized",
                Status: aggregate.Status.ToString(),
                request.CorrelationId,
                _clock.UtcNow,
                DetailsHash: ComputeAuditHash($"{decision}:{reason}")),
            cancellationToken);

        return result;
    }

    private static MerchantOnboardingDecision Decide(MerchantOnboardingAggregate aggregate, out string reason)
    {
        var kyc = aggregate.KycAssessment ?? throw new InvalidOperationException("KYC assessment is missing.");
        var dueDiligence = aggregate.DueDiligenceAssessment ?? throw new InvalidOperationException("Due diligence assessment is missing.");
        var verification = aggregate.VerificationAssessment ?? throw new InvalidOperationException("Verification assessment is missing.");

        if (!kyc.OverallPassed || !verification.OverallPassed)
        {
            reason = "KYC or verification checks failed.";
            return MerchantOnboardingDecision.Rejected;
        }

        if (dueDiligence.HasSanctionsHit)
        {
            reason = "Sanctions hit detected.";
            return MerchantOnboardingDecision.Rejected;
        }

        if (dueDiligence.RiskScore >= 80)
        {
            reason = "Risk score exceeds rejection threshold.";
            return MerchantOnboardingDecision.Rejected;
        }

        if (dueDiligence.HasPepHit || dueDiligence.HasAdverseMediaHit || dueDiligence.RiskScore >= 50)
        {
            reason = "Enhanced due diligence and manual review required.";
            return MerchantOnboardingDecision.ManualReview;
        }

        reason = "All mandatory onboarding checks passed.";
        return MerchantOnboardingDecision.Approved;
    }

    private static string ComputeAuditHash(string payload)
    {
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(payload)));
    }
}

public sealed class StartMerchantOnboardingCommandValidator : AbstractValidator<StartMerchantOnboardingCommand>
{
    public StartMerchantOnboardingCommandValidator()
    {
        RuleFor(x => x.OnboardingId).NotEmpty();
        RuleFor(x => x.MerchantId).NotEmpty();
        RuleFor(x => x.InitiatedBy).NotEmpty();
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();

        RuleFor(x => x.Identity.LegalEntityName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Identity.RcNumber).NotEmpty().Matches("^[A-Za-z0-9-]{5,30}$");
        RuleFor(x => x.Identity.Tin).NotEmpty().Matches("^[0-9]{8,15}$");
        RuleFor(x => x.Identity.Bvn).NotEmpty().Length(11).Matches("^[0-9]{11}$");
        RuleFor(x => x.Identity.Nin).Must(nin => string.IsNullOrWhiteSpace(nin) || nin.Length == 11);
        RuleFor(x => x.Identity.ContactEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.Identity.ContactPhone).NotEmpty().MinimumLength(10);
        RuleFor(x => x.Identity.RegisteredAddress).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Identity.MerchantCategoryCode).NotEmpty().Length(4);

        RuleFor(x => x.Settlement.AccountNumber).NotEmpty().Length(10).Matches("^[0-9]{10}$");
        RuleFor(x => x.Settlement.BankCode).NotEmpty().Length(3).Matches("^[0-9]{3}$");
        RuleFor(x => x.Settlement.AccountName).NotEmpty().MaximumLength(200);

        RuleFor(x => x.Documents).NotNull().Must(d => d.Count > 0);
        RuleForEach(x => x.Documents).SetValidator(new MerchantOnboardingDocumentValidator());
    }
}

public sealed class MerchantOnboardingDocumentValidator : AbstractValidator<MerchantOnboardingDocument>
{
    public MerchantOnboardingDocumentValidator()
    {
        RuleFor(x => x.DocumentType).NotEmpty();
        RuleFor(x => x.DocumentReference).NotEmpty();
        RuleFor(x => x.Checksum).NotEmpty().MinimumLength(16);
    }
}
