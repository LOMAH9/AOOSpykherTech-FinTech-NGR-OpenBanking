variable "resource_group_name" { type = string }
variable "tags" { type = map(string) }
variable "vnet_id" { type = string }
variable "zones" {
  type = list(string)
  default = [
    "privatelink.blob.core.windows.net",
    "privatelink.table.core.windows.net",
    "privatelink.queue.core.windows.net",
    "privatelink.dfs.core.windows.net",
    "privatelink.vaultcore.azure.net",
    "privatelink.servicebus.windows.net",
    "privatelink.documents.azure.com",
    "privatelink.azurewebsites.net",
    "privatelink.monitor.azure.com",
    "privatelink.database.windows.net"
  ]
}
