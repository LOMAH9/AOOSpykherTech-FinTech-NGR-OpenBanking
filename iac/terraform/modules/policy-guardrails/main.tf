resource "azurerm_policy_definition" "custom" {
  for_each = var.policy_definitions

  name         = each.key
  policy_type  = "Custom"
  mode         = each.value.mode
  display_name = each.value.display_name
  policy_rule  = each.value.policy_rule
  parameters   = try(each.value.parameters, null)
  metadata     = try(each.value.metadata, null)
}

resource "azurerm_policy_set_definition" "initiative" {
  for_each = var.policy_initiatives

  name         = each.key
  policy_type  = "Custom"
  display_name = each.value.display_name
  description  = each.value.description
  metadata     = try(each.value.metadata, null)

  dynamic "policy_definition_reference" {
    for_each = each.value.policy_definition_references
    content {
      policy_definition_id = policy_definition_reference.value.policy_definition_id
      parameter_values     = try(policy_definition_reference.value.parameter_values, null)
      reference_id         = policy_definition_reference.value.reference_id
    }
  }
}

resource "azurerm_subscription_policy_assignment" "this" {
  for_each = var.policy_assignments

  name                 = each.key
  display_name         = each.value.display_name
  description          = each.value.description
  policy_definition_id = each.value.policy_definition_id
  subscription_id      = var.subscription_id
  enforce              = each.value.enforcement_mode == "Default" ? true : false
  location             = each.value.identity_enabled ? each.value.location : null
  parameters           = try(each.value.parameters, null)

  dynamic "identity" {
    for_each = each.value.identity_enabled ? [1] : []
    content {
      type = "SystemAssigned"
    }
  }

  non_compliance_message {
    content = "Resource violates platform guardrails. See policy exemption process in docs/platform/AzurePolicyCompliance.md"
  }
}
