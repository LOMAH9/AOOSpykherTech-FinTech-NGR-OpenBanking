output "namespace_id" { value = azurerm_servicebus_namespace.this.id }
output "namespace_name" { value = azurerm_servicebus_namespace.this.name }
output "queue_ids" { value = { for k, v in azurerm_servicebus_queue.queues : k => v.id } }
