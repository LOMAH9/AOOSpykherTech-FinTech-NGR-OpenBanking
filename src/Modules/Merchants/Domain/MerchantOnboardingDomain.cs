namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain;

public enum MerchantOnboardingStatus
{
    Initiated = 1,
    KycCompleted = 2,
    DueDiligenceCompleted = 3,
    VerificationCompleted = 4,
    Approved = 5,
    Rejected = 6,
    ManualReview = 7
}

public enum MerchantOnboardingDecision
{
    Approved = 1,
    Rejected = 2,
    ManualReview = 3
}

public sealed record MerchantIdentityData(
    string LegalEntityName,
    string RcNumber,
    string Tin,
    string Bvn,
    string? Nin,
    string ContactEmail,
    string ContactPhone,
    string RegisteredAddress,
    string MerchantCategoryCode);

public sealed record MerchantSettlementProfile(
    string AccountNumber,
    string BankCode,
    string AccountName);

public sealed record MerchantOnboardingDocument(
    string DocumentType,
    string DocumentReference,
    string Checksum);

public sealed class MerchantOnboardingAggregate
{
    private readonly List<MerchantOnboardingDocument> _documents = [];

    private MerchantOnboardingAggregate(
        string onboardingId,
        string merchantId,
        MerchantIdentityData identity,
        MerchantSettlementProfile settlement,
        IEnumerable<MerchantOnboardingDocument> documents,
        string initiatedBy,
        string correlationId,
        string causationId,
        string idempotencyKey,
        DateTimeOffset initiatedAtUtc)
    {
        OnboardingId = onboardingId;
        MerchantId = merchantId;
        Identity = identity;
        Settlement = settlement;
        InitiatedBy = initiatedBy;
        CorrelationId = correlationId;
        CausationId = causationId;
        IdempotencyKey = idempotencyKey;
        InitiatedAtUtc = initiatedAtUtc;
        LastUpdatedAtUtc = initiatedAtUtc;
        Status = MerchantOnboardingStatus.Initiated;
        _documents.AddRange(documents);
    }

    public string OnboardingId { get; }
    public string MerchantId { get; }
    public MerchantIdentityData Identity { get; }
    public MerchantSettlementProfile Settlement { get; }
    public IReadOnlyCollection<MerchantOnboardingDocument> Documents => _documents;
    public string InitiatedBy { get; }
    public string CorrelationId { get; }
    public string CausationId { get; }
    public string IdempotencyKey { get; }
    public DateTimeOffset InitiatedAtUtc { get; }
    public DateTimeOffset LastUpdatedAtUtc { get; private set; }
    public MerchantOnboardingStatus Status { get; private set; }
    public MerchantKycAssessment? KycAssessment { get; private set; }
    public MerchantDueDiligenceAssessment? DueDiligenceAssessment { get; private set; }
    public MerchantVerificationAssessment? VerificationAssessment { get; private set; }
    public MerchantOnboardingDecision? Decision { get; private set; }
    public string? DecisionReason { get; private set; }

    public static MerchantOnboardingAggregate Create(
        string onboardingId,
        string merchantId,
        MerchantIdentityData identity,
        MerchantSettlementProfile settlement,
        IEnumerable<MerchantOnboardingDocument> documents,
        string initiatedBy,
        string correlationId,
        string causationId,
        string idempotencyKey,
        DateTimeOffset initiatedAtUtc)
    {
        return new MerchantOnboardingAggregate(
            onboardingId,
            merchantId,
            identity,
            settlement,
            documents,
            initiatedBy,
            correlationId,
            causationId,
            idempotencyKey,
            initiatedAtUtc);
    }

    public void CompleteKyc(MerchantKycAssessment assessment, DateTimeOffset completedAtUtc)
    {
        KycAssessment = assessment;
        Status = MerchantOnboardingStatus.KycCompleted;
        LastUpdatedAtUtc = completedAtUtc;
    }

    public void CompleteDueDiligence(MerchantDueDiligenceAssessment assessment, DateTimeOffset completedAtUtc)
    {
        DueDiligenceAssessment = assessment;
        Status = MerchantOnboardingStatus.DueDiligenceCompleted;
        LastUpdatedAtUtc = completedAtUtc;
    }

    public void CompleteVerification(MerchantVerificationAssessment assessment, DateTimeOffset completedAtUtc)
    {
        VerificationAssessment = assessment;
        Status = MerchantOnboardingStatus.VerificationCompleted;
        LastUpdatedAtUtc = completedAtUtc;
    }

    public void Finalize(MerchantOnboardingDecision decision, string reason, DateTimeOffset completedAtUtc)
    {
        Decision = decision;
        DecisionReason = reason;
        LastUpdatedAtUtc = completedAtUtc;
        Status = decision switch
        {
            MerchantOnboardingDecision.Approved => MerchantOnboardingStatus.Approved,
            MerchantOnboardingDecision.Rejected => MerchantOnboardingStatus.Rejected,
            MerchantOnboardingDecision.ManualReview => MerchantOnboardingStatus.ManualReview,
            _ => MerchantOnboardingStatus.ManualReview
        };
    }
}

public sealed record MerchantKycAssessment(
    bool BvnValidated,
    bool NinValidated,
    bool ContactValidated,
    bool DocumentationValidated,
    bool OverallPassed,
    string Summary,
    IReadOnlyCollection<string> Findings);

public sealed record MerchantDueDiligenceAssessment(
    bool SanctionsScreened,
    bool PepScreened,
    bool AdverseMediaScreened,
    bool UboVerified,
    bool HasSanctionsHit,
    bool HasPepHit,
    bool HasAdverseMediaHit,
    int RiskScore,
    bool OverallPassed,
    string Summary,
    IReadOnlyCollection<string> Findings);

public sealed record MerchantVerificationAssessment(
    bool CacRegistrationValidated,
    bool SettlementAccountValidated,
    bool TinValidated,
    bool AddressValidated,
    bool OverallPassed,
    string Summary,
    IReadOnlyCollection<string> Findings);

public sealed record MerchantOnboardingAuditRecord(
    string AuditId,
    string OnboardingId,
    string MerchantId,
    string Stage,
    string Status,
    string CorrelationId,
    DateTimeOffset OccurredAtUtc,
    string DetailsHash);

public interface IMerchantOnboardingRepository
{
    Task AddAsync(MerchantOnboardingAggregate aggregate, CancellationToken cancellationToken);
    Task<MerchantOnboardingAggregate?> GetAsync(string onboardingId, CancellationToken cancellationToken);
    Task UpdateAsync(MerchantOnboardingAggregate aggregate, CancellationToken cancellationToken);
}

public interface IMerchantKycService
{
    Task<MerchantKycAssessment> ExecuteAsync(
        MerchantIdentityData identity,
        IReadOnlyCollection<MerchantOnboardingDocument> documents,
        CancellationToken cancellationToken);
}

public interface IMerchantDueDiligenceService
{
    Task<MerchantDueDiligenceAssessment> ExecuteAsync(
        MerchantIdentityData identity,
        CancellationToken cancellationToken);
}

public interface IMerchantVerificationService
{
    Task<MerchantVerificationAssessment> ExecuteAsync(
        MerchantIdentityData identity,
        MerchantSettlementProfile settlement,
        CancellationToken cancellationToken);
}

public interface IMerchantOnboardingAuditSink
{
    Task WriteAsync(MerchantOnboardingAuditRecord record, CancellationToken cancellationToken);
}
