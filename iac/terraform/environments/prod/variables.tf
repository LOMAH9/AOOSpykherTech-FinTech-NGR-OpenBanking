variable "subscription_id" { type = string }
variable "tenant_id" { type = string }
variable "location" {
  type    = string
  default = "westeurope"
}
variable "organization" {
  type    = string
  default = "aoo"
}
variable "platform" {
  type    = string
  default = "obng"
}
variable "environment" {
  type    = string
  default = "prod"
}
variable "location_short" {
  type    = string
  default = "weu"
}

variable "owner" { type = string }
variable "cost_center" { type = string }
variable "action_group_emails" {
  type    = list(string)
  default = []
}

variable "allowed_locations" {
  type    = list(string)
  default = ["westeurope", "uksouth"]
}

variable "existing_sql_server_resource_id" {
  description = "Existing SQL server resource ID"
  type        = string
}

variable "builtin_policy_definition_ids" {
  description = "Built-in policy definition IDs by key. Keep blank to skip assignment until tenant confirms exact IDs."
  type        = map(string)
  default = {
    enforce_https_only                 = ""
    deny_storage_public_network        = ""
    deny_kv_public_network             = ""
    deny_cosmos_public_network         = ""
    require_diagnostic_settings        = ""
    require_managed_identity           = ""
    enforce_storage_secure_transfer    = ""
    enforce_kv_soft_delete_purge       = ""
    enforce_min_tls_appservice         = ""
    enforce_min_tls_storage            = ""
    require_nsg_on_subnets             = ""
    require_private_endpoint_storage   = ""
    require_private_endpoint_keyvault  = ""
    require_private_endpoint_cosmosdb  = ""
    restrict_resource_types            = ""
    restrict_skus                      = ""
  }
}
