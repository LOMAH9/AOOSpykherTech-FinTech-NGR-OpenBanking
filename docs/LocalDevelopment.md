# Local Development

## Prerequisites

- .NET SDK 9.x
- Node.js 20+
- Terraform CLI
- Azurite (for local storage emulation)
- Azure Functions Core Tools v4

## Backend Run

1. Configure local settings for each function app.
2. Start dependencies (Azurite / Service Bus emulator or test namespace).
3. Run module function app project.

## Frontend Run

- `cd frontend/admin-portal-web && npm install && npm run dev`
- `cd frontend/partner-merchant-web && npm install && npm run dev`
- `cd frontend/partner-merchant-mobile && npm install && npm run start`

## Validation

- `dotnet test AOOSpykherTech.Finance.OpenBankingNG.sln`
- `terraform fmt -recursive iac/terraform`
- `terraform validate`
