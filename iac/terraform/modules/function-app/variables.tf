variable "name" { type = string }
variable "location" { type = string }
variable "resource_group_name" { type = string }
variable "service_plan_id" { type = string }
variable "storage_account_name" { type = string }
variable "storage_account_access_key" { type = string }
variable "subnet_id" { type = string }
variable "application_insights_connection_string" { type = string }
variable "user_assigned_identity_ids" {
  type    = list(string)
  default = []
}
variable "app_settings" {
  type    = map(string)
  default = {}
}
variable "tags" { type = map(string) }
