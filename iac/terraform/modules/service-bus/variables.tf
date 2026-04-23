variable "name" { type = string }
variable "location" { type = string }
variable "resource_group_name" { type = string }
variable "sku" {
  type    = string
  default = "Premium"
}
variable "capacity" {
  type    = number
  default = 1
}
variable "tags" { type = map(string) }

variable "queues" {
  type = list(string)
  default = [
    "merchants-inbound",
    "merchants-outbound",
    "consents-partners-inbound",
    "consents-partners-outbound",
    "identity-access-consent-inbound",
    "identity-access-consent-outbound",
    "cashflow-intel-inbound",
    "cashflow-intel-outbound",
    "collections-inbound",
    "collections-outbound",
    "payouts-inbound",
    "payouts-outbound",
    "reconciliations-inbound",
    "reconciliations-outbound",
    "risk-scoring-inbound",
    "risk-scoring-outbound",
    "rails-inbound",
    "rails-outbound"
  ]
}
