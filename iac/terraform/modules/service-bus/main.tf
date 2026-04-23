resource "azurerm_servicebus_namespace" "this" {
  name                = var.name
  location            = var.location
  resource_group_name = var.resource_group_name
  sku                 = var.sku
  capacity            = var.capacity
  premium_messaging_partitions = 1
  local_auth_enabled  = false
  public_network_access_enabled = false
  minimum_tls_version = "1.2"
  tags                = var.tags
}

resource "azurerm_servicebus_queue" "queues" {
  for_each     = toset(var.queues)
  name         = each.value
  namespace_id = azurerm_servicebus_namespace.this.id

  enable_partitioning                     = false
  requires_duplicate_detection            = true
  duplicate_detection_history_time_window = "PT10M"
  max_delivery_count                      = 10
  dead_lettering_on_message_expiration    = true
  lock_duration                           = "PT2M"
  default_message_ttl                     = "P7D"
}
