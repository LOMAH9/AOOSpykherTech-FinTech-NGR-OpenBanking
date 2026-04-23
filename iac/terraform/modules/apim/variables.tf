variable "name" { type = string }
variable "location" { type = string }
variable "resource_group_name" { type = string }
variable "publisher_name" { type = string }
variable "publisher_email" { type = string }
variable "sku_name" {
  type    = string
  default = "Premium_1"
}
variable "virtual_network_type" {
  type        = string
  description = "External or Internal"
}
variable "subnet_id" { type = string }
variable "tags" { type = map(string) }
variable "application_insights_instrumentation_key" {
  type    = string
  default = null
}
