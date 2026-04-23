variable "name" { type = string }
variable "resource_group_name" { type = string }
variable "sku_name" {
  type    = string
  default = "Premium_AzureFrontDoor"
}
variable "apim_external_hostname" { type = string }
variable "tags" { type = map(string) }
