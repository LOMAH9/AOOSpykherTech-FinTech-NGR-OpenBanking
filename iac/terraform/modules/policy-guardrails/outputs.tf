output "custom_policy_definition_ids" {
  value = { for k, v in azurerm_policy_definition.custom : k => v.id }
}

output "initiative_ids" {
  value = { for k, v in azurerm_policy_set_definition.initiative : k => v.id }
}

output "assignment_ids" {
  value = { for k, v in azurerm_subscription_policy_assignment.this : k => v.id }
}
