variable "name" { type = string }
variable "location" { type = string }
variable "resource_group_name" { type = string }
variable "tags" { type = map(string) }

variable "diagnostic_target_resource_ids" {
  description = "Resource IDs to attach diagnostic settings"
  type        = list(string)
  default     = []
}

variable "action_group_email_receivers" {
  type = list(object({
    name                    = string
    email_address           = string
    use_common_alert_schema = bool
  }))
  default = []
}

variable "apim_resource_id" {
  type    = string
  default = null
}

variable "service_bus_namespace_id" {
  type    = string
  default = null
}

variable "cosmos_account_id" {
  type    = string
  default = null
}
