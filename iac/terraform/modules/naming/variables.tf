variable "organization" {
  description = "Organization short code"
  type        = string
}

variable "platform" {
  description = "Platform short code"
  type        = string
}

variable "environment" {
  description = "Environment code (prod/nonprod/sbx)"
  type        = string
}

variable "location_short" {
  description = "Azure region short code"
  type        = string
}

variable "workload" {
  description = "Workload/module code"
  type        = string
}

variable "instance" {
  description = "Two digit instance"
  type        = string
  default     = "01"
}
