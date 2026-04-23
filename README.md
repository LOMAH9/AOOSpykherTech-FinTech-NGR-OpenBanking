# AOOSpykherTech.Finance.OpenBankingNG Monorepo

Enterprise-grade, security-first monorepo for Nigerian regulated banking/fintech workloads: Merchant Treasury, Pay-by-Bank, Reconciliation, and SME Cashflow Intelligence.

## 1. Understanding

The platform is implemented in four phases:
1. Landing zone, policy guardrails, network controls, private platform services.
2. .NET backend foundation (modular clean architecture, durable functions, shared building blocks).
3. Business modules and rails with canonical payment models.
4. Frontend web and mobile channels integrated through APIM only.

## 2. Assumptions

- Management group and subscription hierarchy already exists; this repo deploys at subscription scope.
- Existing SQL server is integrated through private endpoint; SQL server provisioning is external.
- APIM subscription keys and IdP integration are controlled outside source code.
- Built-in Azure Policy definition IDs are tenant-specific and supplied through `terraform.tfvars`.
- DNS and certificate ownership for public edge domains are controlled by enterprise platform teams.

## 3. .NET 9 + Isolated Worker + Durable Caveats (verified April 9, 2026)

Verified from Microsoft docs and NuGet:
- Azure Functions runtime 4.x supports .NET 9 in isolated worker model.
- Durable in isolated model requires `Microsoft.Azure.Functions.Worker.Extensions.DurableTask` (not the in-process WebJobs package).
- In-process model support end date is November 10, 2026; isolated is the strategic path.

Compatibility caveats:
- Isolated worker package and extensions must stay version-aligned (worker core + durable + http + servicebus extension set).
- Durable orchestrators must stay deterministic; side effects must be in activities, not orchestrator bodies.
- Verify extension compatibility during CI dependency updates before production rollout.

## 4. APIM and Service Bus Assumption (explicit)

- Enqueue/publish operations are exposed behind APIM-controlled endpoints.
- Trigger-based Service Bus consumption uses direct Service Bus trigger listeners with Managed Identity.
- APIM does not proxy trigger consumption itself; it governs ingress and command publishing paths.

## Repository Layout

- `iac/terraform`: Landing zone, policy, network, APIM, private platform services.
- `src/BuildingBlocks`: Canonical models, envelope contracts, cross-cutting behaviors.
- `src/Modules`: Domain modules (`Merchants`, `Collections`, `Rails`, etc.).
- `src/Infrastructure`: Shared infrastructure services.
- `frontend`: Next.js admin/merchant websites and Expo mobile app.
- `tests`: Unit, integration, architecture, contract, and security test scaffolding.
- `docs`: Architecture, policy compliance, security, deployment, runbooks, research.

Use the canonical module paths:
- `src/Modules/<Module>/Domain`
- `src/Modules/<Module>/Application`
- `src/Modules/<Module>/Infrastructure`
- `src/Modules/<Module>/Functions`

## Build Notes

- Solution: `AOOSpykherTech.Finance.OpenBankingNG.sln`
- Some environments may block package restore or Terraform CLI execution; see `docs/AssumptionsAndLimitations.md`.

## Key Documents

- `docs/architecture/README.md`
- `docs/platform/LandingZone.md`
- `docs/platform/AzurePolicyCompliance.md`
- `docs/platform/NetworkTopology.md`
- `docs/security/ThreatModelSummary.md`
- `docs/rails/CBN-NIBSS-Research.md`
