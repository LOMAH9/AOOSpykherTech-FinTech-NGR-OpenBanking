# Deployment Guide

## Platform First

1. `cd iac/terraform/environments/prod`
2. `terraform init`
3. `terraform plan -var-file=terraform.tfvars`
4. `terraform apply -var-file=terraform.tfvars`

## Backend

1. Build/publish each function app artifact.
2. Deploy through CI pipeline to private Function App instances.
3. Bind managed identity, app settings, and APIM API definitions.

## Frontend

1. Build Next.js apps with environment values for APIM endpoint.
2. Deploy web apps behind approved edge path.
3. Build mobile app with Expo EAS and secure runtime configuration.

## Release Gates

- architecture review signoff
- security review signoff
- policy compliance pass
- threat model pass
- runbook readiness
- DR and rollback plan checked
