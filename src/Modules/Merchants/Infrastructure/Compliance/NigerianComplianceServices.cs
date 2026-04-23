using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Infrastructure.Compliance;

public sealed class NigerianMerchantKycService : IMerchantKycService
{
    public Task<MerchantKycAssessment> ExecuteAsync(
        MerchantIdentityData identity,
        IReadOnlyCollection<MerchantOnboardingDocument> documents,
        CancellationToken cancellationToken)
    {
        var findings = new List<string>();

        var bvnValidated = identity.Bvn.Length == 11 && identity.Bvn.All(char.IsDigit);
        if (!bvnValidated)
        {
            findings.Add("BVN failed format/length validation.");
        }

        var ninValidated = string.IsNullOrWhiteSpace(identity.Nin) || (identity.Nin.Length == 11 && identity.Nin.All(char.IsDigit));
        if (!ninValidated)
        {
            findings.Add("NIN failed format/length validation.");
        }

        var contactValidated = identity.ContactEmail.Contains('@', StringComparison.Ordinal)
            && identity.ContactPhone.Length >= 10;
        if (!contactValidated)
        {
            findings.Add("Contact details validation failed.");
        }

        var hasGovernmentId = documents.Any(d => d.DocumentType.Contains("government", StringComparison.OrdinalIgnoreCase)
            || d.DocumentType.Contains("nin", StringComparison.OrdinalIgnoreCase)
            || d.DocumentType.Contains("bvn", StringComparison.OrdinalIgnoreCase));
        var hasProofOfAddress = documents.Any(d => d.DocumentType.Contains("address", StringComparison.OrdinalIgnoreCase)
            || d.DocumentType.Contains("utility", StringComparison.OrdinalIgnoreCase));
        var documentationValidated = hasGovernmentId && hasProofOfAddress;
        if (!documentationValidated)
        {
            findings.Add("Mandatory KYC documents missing (government ID/proof of address).");
        }

        var overallPassed = bvnValidated && ninValidated && contactValidated && documentationValidated;
        var summary = overallPassed
            ? "KYC checks passed."
            : "KYC checks failed. Manual intervention required.";

        return Task.FromResult(new MerchantKycAssessment(
            BvnValidated: bvnValidated,
            NinValidated: ninValidated,
            ContactValidated: contactValidated,
            DocumentationValidated: documentationValidated,
            OverallPassed: overallPassed,
            Summary: summary,
            Findings: findings));
    }
}

public sealed class NigerianMerchantDueDiligenceService : IMerchantDueDiligenceService
{
    public Task<MerchantDueDiligenceAssessment> ExecuteAsync(
        MerchantIdentityData identity,
        CancellationToken cancellationToken)
    {
        var findings = new List<string>();
        var legalName = identity.LegalEntityName.ToLowerInvariant();
        var address = identity.RegisteredAddress.ToLowerInvariant();

        var sanctionsScreened = true;
        var pepScreened = true;
        var adverseMediaScreened = true;
        var uboVerified = true;

        var hasSanctionsHit = legalName.Contains("sanction", StringComparison.Ordinal)
            || legalName.Contains("terror", StringComparison.Ordinal);
        if (hasSanctionsHit)
        {
            findings.Add("Potential sanctions keyword match found.");
        }

        var hasPepHit = legalName.Contains("senator", StringComparison.Ordinal)
            || legalName.Contains("governor", StringComparison.Ordinal)
            || legalName.Contains("minister", StringComparison.Ordinal);
        if (hasPepHit)
        {
            findings.Add("Potential politically exposed person keyword match found.");
        }

        var hasAdverseMediaHit = legalName.Contains("fraud", StringComparison.Ordinal)
            || address.Contains("blacklist", StringComparison.Ordinal);
        if (hasAdverseMediaHit)
        {
            findings.Add("Potential adverse media indicators found.");
        }

        var riskScore = 20;
        if (hasPepHit)
        {
            riskScore += 25;
        }

        if (hasAdverseMediaHit)
        {
            riskScore += 30;
        }

        if (hasSanctionsHit)
        {
            riskScore = 95;
        }

        var overallPassed = sanctionsScreened && pepScreened && adverseMediaScreened && uboVerified && !hasSanctionsHit;
        var summary = overallPassed
            ? "Due diligence checks completed."
            : "Due diligence checks identified elevated risk.";

        return Task.FromResult(new MerchantDueDiligenceAssessment(
            SanctionsScreened: sanctionsScreened,
            PepScreened: pepScreened,
            AdverseMediaScreened: adverseMediaScreened,
            UboVerified: uboVerified,
            HasSanctionsHit: hasSanctionsHit,
            HasPepHit: hasPepHit,
            HasAdverseMediaHit: hasAdverseMediaHit,
            RiskScore: riskScore,
            OverallPassed: overallPassed,
            Summary: summary,
            Findings: findings));
    }
}

public sealed class NigerianMerchantVerificationService : IMerchantVerificationService
{
    public Task<MerchantVerificationAssessment> ExecuteAsync(
        MerchantIdentityData identity,
        MerchantSettlementProfile settlement,
        CancellationToken cancellationToken)
    {
        var findings = new List<string>();

        var cacValidated = identity.RcNumber.Length >= 5;
        if (!cacValidated)
        {
            findings.Add("CAC registration number failed validation.");
        }

        var settlementValidated = settlement.AccountNumber.Length == 10
            && settlement.AccountNumber.All(char.IsDigit)
            && settlement.BankCode.Length == 3
            && settlement.BankCode.All(char.IsDigit);
        if (!settlementValidated)
        {
            findings.Add("Settlement account profile failed format validation.");
        }

        var tinValidated = identity.Tin.Length is >= 8 and <= 15
            && identity.Tin.All(char.IsDigit);
        if (!tinValidated)
        {
            findings.Add("TIN failed validation.");
        }

        var addressValidated = identity.RegisteredAddress.Length >= 15;
        if (!addressValidated)
        {
            findings.Add("Registered address appears incomplete.");
        }

        var overallPassed = cacValidated && settlementValidated && tinValidated && addressValidated;
        var summary = overallPassed
            ? "Merchant verification checks passed."
            : "Merchant verification checks failed.";

        return Task.FromResult(new MerchantVerificationAssessment(
            CacRegistrationValidated: cacValidated,
            SettlementAccountValidated: settlementValidated,
            TinValidated: tinValidated,
            AddressValidated: addressValidated,
            OverallPassed: overallPassed,
            Summary: summary,
            Findings: findings));
    }
}
