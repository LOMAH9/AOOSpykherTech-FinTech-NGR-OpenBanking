# Policy Guardrails Module

Creates custom policy definitions, initiatives, and subscription-scope assignments.

## Notes
- Use Azure Policy for governance guardrails; use Terraform resources for workload deployment.
- For `deployIfNotExists`/`modify` assignments, enable assignment identity.
- Exemptions are intentionally externalized to controlled change process (documented under `docs/platform/AzurePolicyCompliance.md`).
