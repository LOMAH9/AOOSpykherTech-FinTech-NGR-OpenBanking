# Platform Landing Zone (Terraform-First)

## Execution Order

1. Governance + policy guardrails
2. Network + APIM + private services
3. Backend deployment modules
4. Frontend and mobile deployment integration

## Terraform Structure

- `iac/terraform/modules/*`: reusable modules
- `iac/terraform/environments/prod`: composed production environment
- `iac/terraform/policy-definitions`: custom policy rules/parameters
- `iac/terraform/policy-initiatives`: initiative metadata

## Core Modules Delivered

- naming/tagging
- resource groups
- policy definitions/initiatives/assignments
- shared VNet + subnets + NSGs
- private DNS + private endpoints
- APIM external/internal
- Service Bus + queues
- Key Vault
- Cosmos DB
- Storage (ADLS/table)
- Function App + per-function storage
- managed identities + role assignments
- Front Door + WAF assumptions
- monitoring/diagnostics/alerts

## Resource Group Pattern

- `rg-*-platform`
- `rg-*-network`
- `rg-*-data`
- `rg-*-apps`

## Management Group / Subscription Assumptions

- Assign initiative at subscription scope in this repo.
- If org requires management-group scope, shift assignment resources to MG scope with equivalent policy IDs and role model.
