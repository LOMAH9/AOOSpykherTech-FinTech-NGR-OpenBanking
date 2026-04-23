# Threat Model Summary

## Trust Boundaries

- Internet channels to edge and APIM external
- APIM external to APIM internal
- APIM internal to private function apps
- function apps to private data/messaging planes
- rails adapters to external payment networks/providers

## Priority Threats

- unauthorized direct backend access bypassing APIM
- credential/token replay
- message replay and duplicate processing
- PII leakage in logs
- compromised downstream rail/provider payloads
- privilege escalation through overly broad RBAC

## Mitigations in Baseline

- private network + no public backend exposure
- managed identity and key vault references
- correlation/idempotency envelope and duplicate detection
- defensive validation and deterministic orchestration pattern
- audit event hashing seam for tamper-evident evidence
- policy guardrails denying insecure/public configurations

## Required Next Hardening

- full STRIDE-per-module threat model workshop
- key/cert rotation automation playbook
- WAF and APIM abuse protection tuning
- centralized fraud/risk signal fusion and anomaly alerts
