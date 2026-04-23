resource "azurerm_log_analytics_workspace" "this" {
  name                = "${var.name}-law"
  location            = var.location
  resource_group_name = var.resource_group_name
  sku                 = "PerGB2018"
  retention_in_days   = 90
  tags                = var.tags
}

resource "azurerm_application_insights" "this" {
  name                = "${var.name}-appi"
  location            = var.location
  resource_group_name = var.resource_group_name
  workspace_id        = azurerm_log_analytics_workspace.this.id
  application_type    = "web"
  tags                = var.tags
}

resource "azurerm_monitor_action_group" "platform" {
  name                = "ag-${var.name}"
  resource_group_name = var.resource_group_name
  short_name          = "agplat"
  tags                = var.tags

  dynamic "email_receiver" {
    for_each = var.action_group_email_receivers
    content {
      name                    = email_receiver.value.name
      email_address           = email_receiver.value.email_address
      use_common_alert_schema = email_receiver.value.use_common_alert_schema
    }
  }
}

resource "azurerm_monitor_diagnostic_setting" "diag" {
  for_each                   = toset(var.diagnostic_target_resource_ids)
  name                       = "diag-${substr(md5(each.value), 0, 8)}"
  target_resource_id         = each.value
  log_analytics_workspace_id = azurerm_log_analytics_workspace.this.id

  enabled_log {
    category_group = "allLogs"
  }

  metric {
    category = "AllMetrics"
    enabled  = true
  }
}

resource "azurerm_monitor_metric_alert" "apim_5xx" {
  count               = var.apim_resource_id == null ? 0 : 1
  name                = "alrt-${var.name}-apim-5xx"
  resource_group_name = var.resource_group_name
  scopes              = [var.apim_resource_id]
  description         = "APIM 5xx spike"
  severity            = 1
  frequency           = "PT5M"
  window_size         = "PT5M"
  tags                = var.tags

  criteria {
    metric_namespace = "Microsoft.ApiManagement/service"
    metric_name      = "Requests"
    aggregation      = "Total"
    operator         = "GreaterThan"
    threshold        = 20

    dimension {
      name     = "BackendResponseCode"
      operator = "Include"
      values   = ["5xx"]
    }
  }

  action {
    action_group_id = azurerm_monitor_action_group.platform.id
  }
}

resource "azurerm_monitor_metric_alert" "servicebus_deadletter" {
  count               = var.service_bus_namespace_id == null ? 0 : 1
  name                = "alrt-${var.name}-sb-dlq"
  resource_group_name = var.resource_group_name
  scopes              = [var.service_bus_namespace_id]
  description         = "Dead-letter growth"
  severity            = 2
  frequency           = "PT5M"
  window_size         = "PT15M"
  tags                = var.tags

  criteria {
    metric_namespace = "Microsoft.ServiceBus/namespaces"
    metric_name      = "DeadletteredMessages"
    aggregation      = "Total"
    operator         = "GreaterThan"
    threshold        = 10
  }

  action {
    action_group_id = azurerm_monitor_action_group.platform.id
  }
}

resource "azurerm_monitor_metric_alert" "cosmos_throttling" {
  count               = var.cosmos_account_id == null ? 0 : 1
  name                = "alrt-${var.name}-cosmos-throttle"
  resource_group_name = var.resource_group_name
  scopes              = [var.cosmos_account_id]
  description         = "Cosmos throttling"
  severity            = 2
  frequency           = "PT5M"
  window_size         = "PT5M"
  tags                = var.tags

  criteria {
    metric_namespace = "Microsoft.DocumentDB/databaseAccounts"
    metric_name      = "TotalRequests"
    aggregation      = "Count"
    operator         = "GreaterThan"
    threshold        = 100

    dimension {
      name     = "StatusCode"
      operator = "Include"
      values   = ["429"]
    }
  }

  action {
    action_group_id = azurerm_monitor_action_group.platform.id
  }
}

resource "azurerm_monitor_scheduled_query_rules_alert_v2" "durable_failures" {
  name                = "alrt-${var.name}-durable-failures"
  location            = var.location
  resource_group_name = var.resource_group_name
  evaluation_frequency = "PT5M"
  window_duration     = "PT15M"
  scopes              = [azurerm_log_analytics_workspace.this.id]
  severity            = 1
  criteria {
    query = <<-QUERY
      traces
      | where message has "Durable" and message has_any ("Failed", "Error")
      | summarize failures=count() by bin(TimeGenerated, 5m)
      | where failures > 0
    QUERY

    time_aggregation_method = "Count"
    threshold               = 0
    operator                = "GreaterThan"
  }

  action {
    action_groups = [azurerm_monitor_action_group.platform.id]
  }

  tags = var.tags
}
