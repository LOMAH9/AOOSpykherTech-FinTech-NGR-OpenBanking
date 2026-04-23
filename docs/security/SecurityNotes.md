# Security Notes

## Secure Coding Checklist

- Validate every inbound payload with explicit rules.
- Keep triggers transport-only; business logic in handlers/activities.
- Never log tokens, secrets, or raw PII.
- Use managed identity and RBAC over connection strings where possible.
- Use idempotency keys and replay protection.
- Keep durable orchestrators deterministic.
- Encrypt sensitive fields and sign critical records where required.
- Apply least privilege role assignments.

## PII Handling

- classify records as `restricted` by default in this platform
- redact account identifiers in logs
- keep immutable audit evidence in dedicated storage path

## Non-repudiation Guidance

- include correlation/causation/idempotency in business events
- hash critical audit content
- timestamp consistently in UTC
- preserve original provider references for dispute timelines
