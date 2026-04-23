# Business API Function Apps

Canonical location:
- `src/Modules/<Module>/Functions`

## Implemented API/Queue Mapping

- Merchants
  - HTTP: `POST /merchants/operations/start`, `POST /merchants/onboarding/start`, `GET /merchants/operations/status/{instanceId}`
  - Queues: `merchants-inbound` trigger, `merchants-outbound` publish (onboarding outcome events)
- ConsentsAndPartners
  - HTTP: `POST /consents-partners/operations/start`, `GET /consents-partners/operations/status/{instanceId}`
  - Queues: `consents-partners-inbound` trigger, `consents-partners-outbound` publish
- IdentityAccessConsent
  - HTTP consent lifecycle: `POST /consents`, `POST /consents/{consentId}/revoke`, `POST /consents/{consentId}/renew`
  - HTTP identity/MFA lifecycle:
    - `POST /identity/users/register`
    - `POST /identity/mfa/totp/enrollments`
    - `POST /identity/mfa/totp/enrollments/{enrollmentId}/activate`
    - `POST /identity/mfa/recovery-codes/rotate`
    - `POST /identity/auth/challenges`
    - `POST /identity/auth/challenges/{challengeId}/verify`
    - `POST /identity/auth/step-up/challenges`
    - `GET /identity/auth/challenges/{challengeId}`
    - `GET /identity/auth/workflows/{instanceId}`
  - Queues: `identity-access-consent-inbound` trigger, consent orchestration dispatch, identity auth/step-up orchestration dispatch
  - Auth model:
    - Entra B2B and Entra B2C bearer tokens supported
    - protected endpoints enforce scope/role policy at ingress
    - sign-in challenge and verification flows remain non-bearer to support user login
- CashflowAnalyticsIntel
  - HTTP: `POST /cashflow-intel/operations/start`, `GET /cashflow-intel/operations/status/{instanceId}`
  - Queues: `cashflow-intel-inbound` trigger, `cashflow-intel-outbound` publish
- Collections
  - HTTP: `POST /collections/initiate`, `GET /collections/status/{instanceId}`
  - Queues: `collections-inbound` trigger, `collections-outbound` publish, rails integration via `rails-inbound` / `rails-outbound`
- Payouts
  - HTTP: `POST /payouts/operations/start`, `GET /payouts/operations/status/{instanceId}`
  - Queues: `payouts-inbound` trigger, `payouts-outbound` publish
- Reconciliations
  - HTTP: `POST /reconciliations/operations/start`, `GET /reconciliations/operations/status/{instanceId}`
  - Queues: `reconciliations-inbound` trigger, `reconciliations-outbound` publish
- RiskScoring
  - HTTP: `POST /risk-scoring/operations/start`, `GET /risk-scoring/operations/status/{instanceId}`
  - Queues: `risk-scoring-inbound` trigger, `risk-scoring-outbound` publish
- Rails
  - Queue: `rails-inbound` trigger routing, `rails-outbound` publish

## Durable Pattern

Each module follows:
- HTTP/queue trigger -> orchestrator start
- orchestrator -> activity
- activity -> MediatR application handler
- handler -> infrastructure dispatch/persistence abstractions
