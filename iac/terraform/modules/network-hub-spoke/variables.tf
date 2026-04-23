variable "name" { type = string }
variable "location" { type = string }
variable "resource_group_name" { type = string }
variable "address_space" { type = list(string) }
variable "tags" { type = map(string) }

variable "public_subnet_prefix" { type = string }
variable "private_subnet1_prefix" { type = string }
variable "private_subnet2_prefix" { type = string }
variable "private_subnet3_prefix" { type = string }

variable "function_spoke_subnet_prefixes" {
  description = "Function app dedicated spoke subnets inside shared VNet"
  type        = map(string)
}
