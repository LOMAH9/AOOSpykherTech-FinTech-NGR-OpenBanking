# Operations Runbook Notes

## Alert Response

- APIM 5xx spike: inspect backend health, policy changes, and dependency outages.
- Service Bus DLQ growth: inspect poison messages, replay policy, and schema version mismatches.
- Durable failures: inspect orchestration instance history and failed activity payloads.
- Cosmos throttling: evaluate RU scaling and partitioning strategy.
- Key Vault failures: validate MI permissions and private DNS/endpoint reachability.

## Incident Workflow

1. Capture correlation IDs and affected workflows.
2. Identify blast radius (tenant/merchant/partner/module).
3. Apply containment.
4. Execute recovery or replay with runbook approvals.
5. Record post-incident review and control improvements.
