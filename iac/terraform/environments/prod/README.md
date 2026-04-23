# Production Environment

This environment composes landing zone controls first, then platform services and private workload fabric.

## Deploy

```bash
terraform init
terraform plan -var-file=terraform.tfvars
terraform apply -var-file=terraform.tfvars
```

## Notes
- Replace built-in policy definition IDs with your tenant-approved IDs.
- Existing SQL server is treated as an external dependency and integrated via private endpoint.
- All function apps are private-only and VNet integrated.
