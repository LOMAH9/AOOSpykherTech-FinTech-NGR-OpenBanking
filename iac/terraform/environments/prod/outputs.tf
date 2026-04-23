output "resource_groups" {
  value = {
    platform = module.rg_platform.name
    network  = module.rg_network.name
    data     = module.rg_data.name
    apps     = module.rg_apps.name
  }
}

output "vnet_id" {
  value = module.network.vnet_id
}

output "apim_gateways" {
  value = {
    external = module.apim_external.gateway_url
    internal = module.apim_internal.gateway_url
  }
}

output "service_bus_namespace" {
  value = module.service_bus.namespace_name
}

output "policy_assignment_ids" {
  value = module.policy_assignments.assignment_ids
}
