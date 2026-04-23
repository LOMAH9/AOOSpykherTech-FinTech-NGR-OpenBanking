# Azure Policy Compliance

## Guardrails Modeled

- Allowed regions
- Required tags
- Naming convention audit
- Deny public IP unless approved edge
- HTTPS/TLS/security built-ins (tenant-provided IDs)
- Deny public network for Storage/Key Vault/Cosmos built-ins
- Require diagnostic settings built-ins
- Require managed identity built-ins
- Private endpoint requirements built-ins
- SKU/resource type restriction built-ins

## deny / audit / deployIfNotExists approach

- `deny`: hard controls for region, tags, public IP exposure, insecure/public surface.
- `audit`: naming policy and non-blocking hygiene checks.
- `deployIfNotExists`: expected for diagnostics and some platform settings through built-ins where enterprise policy library uses DINE; assignment identity should be enabled when required.

## Remediation Assumptions

- Remediation tasks are operated by platform security with controlled identities.
- Existing resources are remediated in waves with CAB-approved windows.

## Exemptions Process (recommended)

1. Open exemption request with control ID, business justification, scope, duration, compensating controls.
2. Security architecture approval required.
3. Time-box exemptions with auto-review date.
4. Capture exemption evidence in GRC ticketing.

## Likely Exemptions

- Approved edge public IP resources (Front Door/APIM external dependencies).
- Transitional legacy integration requiring phased private endpoint migration.
- Temporary SKU exception during migration windows.

## Evidence Collection Guidance

- Terraform plan/apply logs with policy assignment IDs.
- Azure Policy compliance snapshots per initiative.
- Diagnostic settings evidence for all major resources.
- NSG/PE/private DNS deployment evidence.
- RBAC export proving MI-based access patterns.
