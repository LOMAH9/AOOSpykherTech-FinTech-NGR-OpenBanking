# Backend Solution

## Stack

- .NET 9
- Azure Functions v4 isolated worker
- Durable Functions
- MediatR / IMediator
- FluentValidation
- Structured logging + OpenTelemetry hooks

## Clean Architecture

Per module:
- `Domain`: entities, aggregate invariants, interfaces
- `Application`: commands/queries/handlers/validators
- `Infrastructure`: persistence/messaging/security adapter implementations
- `Functions`: HTTP + Service Bus triggers, durable orchestrators, activities

## Implemented Vertical Slice

`Collections` module includes:
- HTTP ingress (`collections/initiate`) to Durable orchestration start
- deterministic orchestrator + activity dispatch to MediatR
- service bus publish to `rails-inbound`
- in-memory persistence + audit sink seam
- idempotency/correlation envelope fields
- status endpoint

## Business API Function Apps (non-empty workflow baseline)

- `Merchants`: merchant onboarding workflow with staged KYC, due diligence, verification and approval/manual-review/rejection decisioning. HTTP start/status + `merchants-inbound` queue trigger + durable orchestration/activity + `merchants-outbound` publishing.
- `ConsentsAndPartners`: HTTP start/status + `consents-partners-inbound` queue trigger + durable orchestration/activity + `consents-partners-outbound` publishing.
- `IdentityAccessConsent`: consent issue/revoke/renew HTTP flows + `identity-access-consent-inbound` queue trigger + durable orchestration.
- `CashflowAnalyticsIntel`: HTTP start/status + `cashflow-intel-inbound` queue trigger + durable orchestration/activity + outbound publishing.
- `Collections`: HTTP start/status + `collections-inbound` + `rails-outbound` queue triggers + durable orchestration/activity + `collections-outbound` publishing.
- `Payouts`: HTTP start/status + `payouts-inbound` queue trigger + durable orchestration/activity + `payouts-outbound` publishing.
- `Reconciliations`: HTTP start/status + `reconciliations-inbound` queue trigger + durable orchestration/activity + `reconciliations-outbound` publishing.
- `RiskScoring`: HTTP start/status + `risk-scoring-inbound` queue trigger + durable orchestration/activity + `risk-scoring-outbound` publishing.
- `Rails`: `rails-inbound` queue-driven routing handler + adapter execution + `rails-outbound` publishing.

Detailed endpoint and queue mapping: `docs/backend/BusinessApiFunctionApps.md`.
Merchant onboarding compliance and control notes: `docs/backend/MerchantOnboardingCompliance.md`.

## Rails Module

- canonical routing command
- policy engine
- NPS ISO 20022 adapter seam
- legacy NIP SOAP adapter seam
- routing decision persistence seam

## IdentityAccessConsent Module

- consent issue/revoke/renew workflow
- token validation + mTLS trust store abstractions
- robust MFA/2FA flows:
  - identity user registration
  - TOTP enrollment and activation
  - recovery code rotation
  - sign-in challenge issuance and verification
  - step-up challenge issuance for high-risk operations
  - trusted device handling with lockout/rate-limiting controls
- durable orchestration for consent and identity lifecycle operations

### Entra Cloud Authentication Alignment

- supports both:
  - Microsoft Entra ID (B2B/workforce tenant) tokens
  - Entra External ID / Azure AD B2C policy-based tokens
- validates JWT issuer, signing keys, audience and lifetime through OpenID Connect discovery metadata
- validates B2C policy claim (`tfp`/`acr`) against configured allowed policies
- enforces scope/role policy checks at HTTP ingress before orchestration scheduling
- keeps durable activity execution deterministic by treating ingress authorization as the trust boundary

## Data / Infrastructure Services

- shared platform infrastructure includes SQL, Cosmos, Blob, Table, Service Bus, Key Vault, Redis, hashing, signing, QR, mTLS, REST/SOAP clients, App Insights and OpenTelemetry hooks
- see `docs/backend/DataInfrastructure.md` for service catalog and implementation notes
