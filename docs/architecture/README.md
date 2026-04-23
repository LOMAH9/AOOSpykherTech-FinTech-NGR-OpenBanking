# Architecture Overview

## External Channels

- Admin Portal (`frontend/admin-portal-web`)
- Partner Merchant Web (`frontend/partner-merchant-web`)
- Partner Merchant Mobile (`frontend/partner-merchant-mobile`)

All synchronous channel traffic is routed via:
- Front Door + WAF (edge)
- APIM External
- APIM Internal
- Private Function APIs

## Backend Modules

- Merchants
- ConsentsAndPartners
- IdentityAccessConsent
- CashflowAnalyticsIntel
- Collections
- Payouts
- Reconciliations
- RiskScoring
- Rails

Each module has `Domain`, `Application`, `Infrastructure`, `Functions` projects.

## Data Strategy

- SQL: relational operational records (existing SQL integrated via private endpoint).
- Cosmos DB: workflow/state/reconciliation document artifacts.
- ADLS Gen2 Blob: immutable audit evidence and archive payloads.
- Table Storage: idempotency/checkpoint metadata.

## Messaging Strategy

- Shared Service Bus namespace with 18 required inbound/outbound queues.
- Correlation ID, causation ID, idempotency key, version in message envelope.
- DLQ handling through queue settings and alerting on dead-letter growth.

## Security-by-Design

- Private endpoints for stateful services.
- No direct public backend exposure.
- Managed Identity and Key Vault-first secret handling.
- Deterministic durable orchestrators; side effects in activities.
- APIM-only frontend integration path.
