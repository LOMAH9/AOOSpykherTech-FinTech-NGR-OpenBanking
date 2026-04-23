output "base_name" {
  value       = local.sanitized
  description = "Base normalized resource name"
}

output "rg_name" {
  value       = "rg-${local.sanitized}"
  description = "Resource group name"
}

output "vnet_name" {
  value       = "vnet-${local.sanitized}"
  description = "Virtual network name"
}

output "law_name" {
  value       = "log-${local.sanitized}"
  description = "Log Analytics workspace name"
}
