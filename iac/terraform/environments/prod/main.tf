module "naming" {
  source         = "../../modules/naming"
  organization   = var.organization
  platform       = var.platform
  environment    = var.environment
  location_short = var.location_short
  workload       = "platform"
}

module "rg_platform" {
  source   = "../../modules/resource-group"
  name     = "rg-${module.naming.base_name}-platform"
  location = var.location
  tags     = local.tags
}

module "rg_network" {
  source   = "../../modules/resource-group"
  name     = "rg-${module.naming.base_name}-network"
  location = var.location
  tags     = local.tags
}

module "rg_data" {
  source   = "../../modules/resource-group"
  name     = "rg-${module.naming.base_name}-data"
  location = var.location
  tags     = local.tags
}

module "rg_apps" {
  source   = "../../modules/resource-group"
  name     = "rg-${module.naming.base_name}-apps"
  location = var.location
  tags     = local.tags
}

locals {
  service_bus_name    = "sb${var.organization}${var.environment}${local.subscription_suffix}"
  key_vault_name      = substr("kv-${module.naming.base_name}-${local.subscription_suffix}", 0, 24)
  cosmos_name         = "cosmos-${module.naming.base_name}"
  storage_name        = lower(substr(replace("st${var.organization}${var.environment}${local.subscription_suffix}", "-", ""), 0, 24))
  apim_external_name  = "apim${var.organization}${var.environment}ext${local.subscription_suffix}"
  apim_internal_name  = "apim${var.organization}${var.environment}int${local.subscription_suffix}"
  api_management_domain = "api-${var.environment}.openbanking.aoo.local"
}

module "network" {
  source              = "../../modules/network-hub-spoke"
  name                = module.naming.vnet_name
  location            = var.location
  resource_group_name = module.rg_network.name
  address_space       = ["10.40.0.0/16"]
  public_subnet_prefix    = "10.40.1.0/24"
  private_subnet1_prefix  = "10.40.2.0/24"
  private_subnet2_prefix  = "10.40.3.0/24"
  private_subnet3_prefix  = "10.40.4.0/24"
  function_spoke_subnet_prefixes = local.business_functions
  tags = local.tags
}

module "private_dns" {
  source              = "../../modules/private-dns"
  resource_group_name = module.rg_network.name
  vnet_id             = module.network.vnet_id
  tags                = local.tags
}

module "monitoring" {
  source              = "../../modules/monitoring"
  name                = module.naming.base_name
  location            = var.location
  resource_group_name = module.rg_platform.name
  tags                = local.tags
  action_group_email_receivers = [
    for email in var.action_group_emails : {
      name                    = replace(email, "@", "-")
      email_address           = email
      use_common_alert_schema = true
    }
  ]
}

module "service_bus" {
  source              = "../../modules/service-bus"
  name                = local.service_bus_name
  location            = var.location
  resource_group_name = module.rg_data.name
  tags                = local.tags
}

module "key_vault" {
  source              = "../../modules/key-vault"
  name                = local.key_vault_name
  location            = var.location
  resource_group_name = module.rg_data.name
  tenant_id           = var.tenant_id
  tags                = local.tags
}

module "cosmos" {
  source              = "../../modules/cosmosdb"
  name                = local.cosmos_name
  location            = var.location
  resource_group_name = module.rg_data.name
  tags                = local.tags
}

module "storage" {
  source              = "../../modules/storage-account"
  name                = local.storage_name
  location            = var.location
  resource_group_name = module.rg_data.name
  tags                = local.tags
}

module "private_endpoint_servicebus" {
  source                         = "../../modules/private-endpoint"
  name                           = "pe-sb-${module.naming.base_name}"
  location                       = var.location
  resource_group_name            = module.rg_network.name
  subnet_id                      = module.network.private_subnet2_id
  private_connection_resource_id = module.service_bus.namespace_id
  subresource_names              = ["namespace"]
  private_dns_zone_ids           = [module.private_dns.zone_ids["privatelink.servicebus.windows.net"]]
  tags                           = local.tags
}

module "private_endpoint_keyvault" {
  source                         = "../../modules/private-endpoint"
  name                           = "pe-kv-${module.naming.base_name}"
  location                       = var.location
  resource_group_name            = module.rg_network.name
  subnet_id                      = module.network.private_subnet2_id
  private_connection_resource_id = module.key_vault.id
  subresource_names              = ["vault"]
  private_dns_zone_ids           = [module.private_dns.zone_ids["privatelink.vaultcore.azure.net"]]
  tags                           = local.tags
}

module "private_endpoint_cosmos" {
  source                         = "../../modules/private-endpoint"
  name                           = "pe-cosmos-${module.naming.base_name}"
  location                       = var.location
  resource_group_name            = module.rg_network.name
  subnet_id                      = module.network.private_subnet2_id
  private_connection_resource_id = module.cosmos.id
  subresource_names              = ["Sql"]
  private_dns_zone_ids           = [module.private_dns.zone_ids["privatelink.documents.azure.com"]]
  tags                           = local.tags
}

module "private_endpoint_storage_blob" {
  source                         = "../../modules/private-endpoint"
  name                           = "pe-st-blob-${module.naming.base_name}"
  location                       = var.location
  resource_group_name            = module.rg_network.name
  subnet_id                      = module.network.private_subnet2_id
  private_connection_resource_id = module.storage.id
  subresource_names              = ["blob"]
  private_dns_zone_ids           = [module.private_dns.zone_ids["privatelink.blob.core.windows.net"]]
  tags                           = local.tags
}

module "private_endpoint_storage_dfs" {
  source                         = "../../modules/private-endpoint"
  name                           = "pe-st-dfs-${module.naming.base_name}"
  location                       = var.location
  resource_group_name            = module.rg_network.name
  subnet_id                      = module.network.private_subnet2_id
  private_connection_resource_id = module.storage.id
  subresource_names              = ["dfs"]
  private_dns_zone_ids           = [module.private_dns.zone_ids["privatelink.dfs.core.windows.net"]]
  tags                           = local.tags
}

module "private_endpoint_storage_table" {
  source                         = "../../modules/private-endpoint"
  name                           = "pe-st-table-${module.naming.base_name}"
  location                       = var.location
  resource_group_name            = module.rg_network.name
  subnet_id                      = module.network.private_subnet2_id
  private_connection_resource_id = module.storage.id
  subresource_names              = ["table"]
  private_dns_zone_ids           = [module.private_dns.zone_ids["privatelink.table.core.windows.net"]]
  tags                           = local.tags
}

module "sql_private_endpoint" {
  source                  = "../../modules/sql-private-endpoint-assumptions"
  name                    = "pe-sql-${module.naming.base_name}"
  location                = var.location
  resource_group_name     = module.rg_network.name
  subnet_id               = module.network.private_subnet2_id
  sql_server_resource_id  = var.existing_sql_server_resource_id
  private_dns_zone_ids    = [module.private_dns.zone_ids["privatelink.database.windows.net"]]
  tags                    = local.tags
}

module "apim_external" {
  source                 = "../../modules/apim"
  name                   = local.apim_external_name
  location               = var.location
  resource_group_name    = module.rg_platform.name
  publisher_name         = "AOOSpykherTech Platform"
  publisher_email        = "platform-ops@aoospykhertech.example"
  virtual_network_type   = "External"
  subnet_id              = module.network.public_subnet_id
  application_insights_instrumentation_key = module.monitoring.application_insights_instrumentation_key
  tags                   = merge(local.tags, { edgeApproved = "true" })
}

module "apim_internal" {
  source                 = "../../modules/apim"
  name                   = local.apim_internal_name
  location               = var.location
  resource_group_name    = module.rg_platform.name
  publisher_name         = "AOOSpykherTech Platform"
  publisher_email        = "platform-ops@aoospykhertech.example"
  virtual_network_type   = "Internal"
  subnet_id              = module.network.private_subnet1_id
  application_insights_instrumentation_key = module.monitoring.application_insights_instrumentation_key
  tags                   = local.tags
}

locals {
  apim_external_hostname = replace(replace(module.apim_external.gateway_url, "https://", ""), "/", "")
}

module "frontdoor_waf" {
  source                 = "../../modules/frontdoor-waf"
  name                   = module.naming.base_name
  resource_group_name    = module.rg_platform.name
  apim_external_hostname = local.apim_external_hostname
  tags                   = merge(local.tags, { edgeApproved = "true" })
}

resource "azurerm_service_plan" "functions_business" {
  name                = "asp-${module.naming.base_name}-biz"
  location            = var.location
  resource_group_name = module.rg_apps.name
  os_type             = "Linux"
  sku_name            = "P1v3"
  tags                = local.tags
}

module "function_identities" {
  for_each            = local.function_apps
  source              = "../../modules/managed-identity"
  name                = "id-${module.naming.base_name}-${local.function_name_codes[each.key]}"
  location            = var.location
  resource_group_name = module.rg_apps.name
  tags                = local.tags
}

module "function_storage_accounts" {
  for_each            = local.function_apps
  source              = "../../modules/function-storage-account"
  name                = lower(format("st%s%s%s", substr(var.organization, 0, 3), substr(var.environment, 0, 3), substr(md5(each.key), 0, 16)))
  location            = var.location
  resource_group_name = module.rg_apps.name
  tags                = local.tags
}

module "function_apps" {
  for_each                         = local.function_apps
  source                           = "../../modules/function-app"
  name                             = "func-${module.naming.base_name}-${local.function_name_codes[each.key]}"
  location                         = var.location
  resource_group_name              = module.rg_apps.name
  service_plan_id                  = azurerm_service_plan.functions_business.id
  storage_account_name             = module.function_storage_accounts[each.key].name
  storage_account_access_key       = module.function_storage_accounts[each.key].primary_access_key
  subnet_id                        = module.network.function_spoke_subnet_ids[each.key]
  application_insights_connection_string = module.monitoring.application_insights_connection_string
  user_assigned_identity_ids       = [module.function_identities[each.key].id]
  app_settings = {
    "ServiceBus__Namespace"                  = module.service_bus.namespace_name
    "Storage__AuditContainer"                = "audit-evidence"
    "Storage__ArchiveContainer"              = "archive-payloads"
    "Cosmos__AccountName"                    = module.cosmos.name
    "KeyVault__Uri"                          = module.key_vault.vault_uri
    "Messaging__InboundQueue"                = "${local.function_queue_prefixes[each.key]}-inbound"
    "Messaging__OutboundQueue"               = "${local.function_queue_prefixes[each.key]}-outbound"
    "AzureWebJobsFeatureFlags"               = "EnableWorkerIndexing"
  }
  tags = local.tags
}

module "role_assignment_apim_internal_sb_sender" {
  source               = "../../modules/role-assignment"
  scope                = module.service_bus.namespace_id
  role_definition_name = "Azure Service Bus Data Sender"
  principal_id         = module.apim_internal.principal_id
}

module "role_assignment_functions_sb_receiver" {
  for_each             = module.function_apps
  source               = "../../modules/role-assignment"
  scope                = module.service_bus.namespace_id
  role_definition_name = "Azure Service Bus Data Receiver"
  principal_id         = each.value.principal_id
}

module "role_assignment_functions_kv_secrets" {
  for_each             = module.function_apps
  source               = "../../modules/role-assignment"
  scope                = module.key_vault.id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = each.value.principal_id
}

module "role_assignment_functions_storage_blob" {
  for_each             = module.function_apps
  source               = "../../modules/role-assignment"
  scope                = module.storage.id
  role_definition_name = "Storage Blob Data Contributor"
  principal_id         = each.value.principal_id
}

module "role_assignment_functions_storage_table" {
  for_each             = module.function_apps
  source               = "../../modules/role-assignment"
  scope                = module.storage.id
  role_definition_name = "Storage Table Data Contributor"
  principal_id         = each.value.principal_id
}

module "policy_custom" {
  source = "../../modules/policy-guardrails"
  subscription_id = var.subscription_id
  tags   = local.tags

  policy_definitions = {
    "allowed-locations-custom" = {
      display_name = "Allowed Azure Regions (Custom)"
      mode         = "All"
      policy_rule  = file("../../policy-definitions/allowed-locations.rule.json")
      parameters   = file("../../policy-definitions/allowed-locations.parameters.json")
      metadata     = jsonencode({ category = "General" })
    }
    "required-tags-custom" = {
      display_name = "Require Enterprise Tags"
      mode         = "Indexed"
      policy_rule  = file("../../policy-definitions/required-tags.rule.json")
      metadata     = jsonencode({ category = "Tags" })
    }
    "deny-public-ip-unless-approved-custom" = {
      display_name = "Deny Public IP except approved edge"
      mode         = "All"
      policy_rule  = file("../../policy-definitions/deny-public-ip-unless-approved.rule.json")
      metadata     = jsonencode({ category = "Network" })
    }
    "naming-convention-audit-custom" = {
      display_name = "Audit naming convention"
      mode         = "All"
      policy_rule  = file("../../policy-definitions/naming-convention-audit.rule.json")
      parameters   = file("../../policy-definitions/naming-convention-audit.parameters.json")
      metadata     = jsonencode({ category = "General" })
    }
  }

  policy_initiatives = {}
  policy_assignments = {}
}

locals {
  policy_refs_custom = [
    {
      policy_definition_id = module.policy_custom.custom_policy_definition_ids["allowed-locations-custom"]
      reference_id         = "allowed-locations-custom"
      parameter_values     = jsonencode({ allowedLocations = { value = var.allowed_locations } })
    },
    {
      policy_definition_id = module.policy_custom.custom_policy_definition_ids["required-tags-custom"]
      reference_id         = "required-tags-custom"
      parameter_values     = null
    },
    {
      policy_definition_id = module.policy_custom.custom_policy_definition_ids["deny-public-ip-unless-approved-custom"]
      reference_id         = "deny-public-ip-unless-approved-custom"
      parameter_values     = null
    },
    {
      policy_definition_id = module.policy_custom.custom_policy_definition_ids["naming-convention-audit-custom"]
      reference_id         = "naming-convention-audit-custom"
      parameter_values     = jsonencode({ namePattern = { value = "^(rg|vnet|nsg|rt|pip|apim|kv|st|sb|cosmos|func|appi|log|afd)-[a-z0-9-]{3,70}$" } })
    }
  ]

  policy_refs_builtins = [
    for key, id in var.builtin_policy_definition_ids : {
      policy_definition_id = id
      reference_id         = key
      parameter_values     = null
    } if trim(id) != ""
  ]

  initiative_id = "/subscriptions/${var.subscription_id}/providers/Microsoft.Authorization/policySetDefinitions/reg-fintech-platform-guardrails"
}

module "policy_initiative" {
  source = "../../modules/policy-guardrails"
  subscription_id = var.subscription_id
  tags   = local.tags

  policy_definitions = {}

  policy_initiatives = {
    "reg-fintech-platform-guardrails" = {
      display_name = "Regulated Fintech Platform Guardrails"
      description  = trimspace(file("../../policy-initiatives/regulated-fintech-banking.description.txt"))
      metadata     = jsonencode({ category = "Regulated Fintech" })
      policy_definition_references = concat(local.policy_refs_custom, local.policy_refs_builtins)
    }
  }

  policy_assignments = {}
}

module "policy_assignments" {
  source = "../../modules/policy-guardrails"
  subscription_id = var.subscription_id
  tags   = local.tags

  policy_definitions = {}
  policy_initiatives = {}

  policy_assignments = {
    "asg-reg-fintech-platform-guardrails" = {
      display_name         = "Assign Regulated Fintech Guardrails"
      description          = "Enterprise landing zone guardrails"
      policy_definition_id = local.initiative_id
      enforcement_mode     = "Default"
      location             = var.location
      parameters           = null
      identity_enabled     = false
    }
  }
}

resource "azurerm_monitor_diagnostic_setting" "diag_apim_external" {
  name                       = "diag-apim-external"
  target_resource_id         = module.apim_external.id
  log_analytics_workspace_id = module.monitoring.log_analytics_workspace_id

  enabled_log {
    category_group = "allLogs"
  }

  metric {
    category = "AllMetrics"
    enabled  = true
  }
}

resource "azurerm_monitor_diagnostic_setting" "diag_apim_internal" {
  name                       = "diag-apim-internal"
  target_resource_id         = module.apim_internal.id
  log_analytics_workspace_id = module.monitoring.log_analytics_workspace_id

  enabled_log {
    category_group = "allLogs"
  }

  metric {
    category = "AllMetrics"
    enabled  = true
  }
}

resource "azurerm_monitor_diagnostic_setting" "diag_service_bus" {
  name                       = "diag-servicebus"
  target_resource_id         = module.service_bus.namespace_id
  log_analytics_workspace_id = module.monitoring.log_analytics_workspace_id

  enabled_log {
    category_group = "allLogs"
  }

  metric {
    category = "AllMetrics"
    enabled  = true
  }
}

resource "azurerm_monitor_diagnostic_setting" "diag_key_vault" {
  name                       = "diag-keyvault"
  target_resource_id         = module.key_vault.id
  log_analytics_workspace_id = module.monitoring.log_analytics_workspace_id

  enabled_log {
    category = "AuditEvent"
  }

  metric {
    category = "AllMetrics"
    enabled  = true
  }
}

resource "azurerm_monitor_diagnostic_setting" "diag_cosmos" {
  name                       = "diag-cosmos"
  target_resource_id         = module.cosmos.id
  log_analytics_workspace_id = module.monitoring.log_analytics_workspace_id

  enabled_log {
    category_group = "allLogs"
  }

  metric {
    category = "AllMetrics"
    enabled  = true
  }
}

resource "azurerm_monitor_diagnostic_setting" "diag_storage" {
  name                       = "diag-storage"
  target_resource_id         = module.storage.id
  log_analytics_workspace_id = module.monitoring.log_analytics_workspace_id

  enabled_log {
    category_group = "allLogs"
  }

  metric {
    category = "Transaction"
    enabled  = true
  }
}
