resource "azurerm_linux_function_app" "this" {
  name                       = var.name
  location                   = var.location
  resource_group_name        = var.resource_group_name
  service_plan_id            = var.service_plan_id
  storage_account_name       = var.storage_account_name
  storage_account_access_key = var.storage_account_access_key
  https_only                 = true
  public_network_access_enabled = false
  virtual_network_subnet_id  = var.subnet_id
  tags                       = var.tags

  site_config {
    ftps_state = "Disabled"
    minimum_tls_version = "1.2"
    vnet_route_all_enabled = true
    application_stack {
      dotnet_version = "9.0"
      use_dotnet_isolated_runtime = true
    }
  }

  identity {
    type         = length(var.user_assigned_identity_ids) > 0 ? "SystemAssigned, UserAssigned" : "SystemAssigned"
    identity_ids = length(var.user_assigned_identity_ids) > 0 ? var.user_assigned_identity_ids : null
  }

  app_settings = merge({
    "FUNCTIONS_EXTENSION_VERSION"              = "~4"
    "FUNCTIONS_WORKER_RUNTIME"                 = "dotnet-isolated"
    "WEBSITE_RUN_FROM_PACKAGE"                 = "1"
    "APPLICATIONINSIGHTS_CONNECTION_STRING"    = var.application_insights_connection_string
    "WEBSITE_VNET_ROUTE_ALL"                   = "1"
  }, var.app_settings)
}
