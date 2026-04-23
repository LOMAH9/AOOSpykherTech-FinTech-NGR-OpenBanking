variable "policy_definitions" {
  description = "Map of custom policy definitions"
  type = map(object({
    display_name = string
    mode         = string
    policy_rule  = string
    parameters   = optional(string)
    metadata     = optional(string)
  }))
  default = {}
}

variable "policy_initiatives" {
  description = "Map of policy initiatives"
  type = map(object({
    display_name       = string
    description        = string
    policy_definition_references = list(object({
      policy_definition_id = string
      parameter_values     = optional(string)
      reference_id         = string
    }))
    metadata = optional(string)
  }))
  default = {}
}

variable "policy_assignments" {
  description = "Map of policy assignments at subscription scope"
  type = map(object({
    display_name         = string
    description          = string
    policy_definition_id = string
    enforcement_mode     = string
    location             = string
    parameters           = optional(string)
    identity_enabled     = bool
  }))
  default = {}
}

variable "subscription_id" {
  description = "Subscription ID for assignment scope"
  type        = string
}

variable "tags" {
  type = map(string)
}
