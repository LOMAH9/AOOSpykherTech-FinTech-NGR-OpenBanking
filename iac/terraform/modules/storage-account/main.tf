resource "azurerm_storage_account" "this" {
  name                            = var.name
  resource_group_name             = var.resource_group_name
  location                        = var.location
  account_tier                    = "Standard"
  account_replication_type        = "ZRS"
  account_kind                    = "StorageV2"
  is_hns_enabled                  = true
  min_tls_version                 = "TLS1_2"
  allow_nested_items_to_be_public = false
  public_network_access_enabled   = false
  shared_access_key_enabled       = false
  infrastructure_encryption_enabled = true
  tags                            = var.tags

  blob_properties {
    delete_retention_policy {
      days = 30
    }
    versioning_enabled = true
  }
}

resource "azurerm_storage_table" "idempotency" {
  name                 = "idempotency"
  storage_account_name = azurerm_storage_account.this.name
}

resource "azurerm_storage_table" "checkpoints" {
  name                 = "checkpoints"
  storage_account_name = azurerm_storage_account.this.name
}

resource "azurerm_storage_data_lake_gen2_filesystem" "audit" {
  name               = "audit-evidence"
  storage_account_id = azurerm_storage_account.this.id
}

resource "azurerm_storage_data_lake_gen2_filesystem" "archive" {
  name               = "archive-payloads"
  storage_account_id = azurerm_storage_account.this.id
}
