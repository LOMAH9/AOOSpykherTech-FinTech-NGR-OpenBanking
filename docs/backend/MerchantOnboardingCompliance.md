# Merchant Onboarding Compliance Notes

## Workflow Stages

1. Intake and onboarding record creation
2. KYC checks
3. Enhanced due diligence checks
4. Merchant/business verification checks
5. Decisioning (approve, reject, manual review)
6. Outbound event publication for downstream onboarding fulfilment

## Security-First Controls Modeled

- idempotency key support for onboarding start requests
- correlation and causation IDs propagated end-to-end
- durable workflow stages to keep deterministic orchestration and auditable activities
- structured, tamper-evident-oriented audit entries with hashed details
- no raw PII payloads published to outbound queues
- least-privilege auth policy seam via `IRequestAuthorizer`
- validation-first command handling via FluentValidation + MediatR pipeline behaviors

## KYC/Due Diligence/Verification Checks Modeled

- KYC:
  - BVN format/length validation
  - NIN validation (when supplied)
  - contact profile validation
  - mandatory KYC documents presence checks
- Due Diligence:
  - sanctions screening indicator
  - PEP indicator
  - adverse media indicator
  - UBO verification flag
  - risk scoring and thresholding
- Verification:
  - CAC registration validation
  - settlement account format validation
  - TIN validation
  - registered address completeness check

## Decisioning Policy

- reject on sanctions hit or hard KYC/verification failure
- manual review on elevated PEP/adverse-media/risk score conditions
- approve when mandatory checks pass and risk threshold is acceptable

## Integration Seams (Production Hardening)

- plug `IMerchantKycService` into certified KYC providers and NIBSS/identity verification channels
- plug `IMerchantDueDiligenceService` into sanctions/PEP/adverse-media providers
- plug `IMerchantVerificationService` into CAC/business-registry and account-verification services
- persist onboarding records in SQL/Cosmos and archive evidentiary artifacts in immutable Blob storage
