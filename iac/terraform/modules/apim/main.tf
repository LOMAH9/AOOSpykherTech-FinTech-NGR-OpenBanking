resource "azurerm_api_management" "this" {
  name                = var.name
  location            = var.location
  resource_group_name = var.resource_group_name
  publisher_name      = var.publisher_name
  publisher_email     = var.publisher_email
  sku_name            = var.sku_name
  virtual_network_type = var.virtual_network_type

  virtual_network_configuration {
    subnet_id = var.subnet_id
  }

  public_network_access_enabled = var.virtual_network_type == "Internal" ? false : true
  zones                         = ["1", "2", "3"]
  tags                          = var.tags

  identity {
    type = "SystemAssigned"
  }

  security {
    enable_backend_ssl30                                = false
    enable_backend_tls10                                = false
    enable_backend_tls11                                = false
    enable_frontend_ssl30                               = false
    enable_frontend_tls10                               = false
    enable_frontend_tls11                               = false
    tls_ecdhe_ecdsa_with_aes128_cbc_sha_ciphers_enabled = false
    tls_ecdhe_ecdsa_with_aes256_cbc_sha_ciphers_enabled = false
    tls_rsa_with_aes128_cbc_sha256_ciphers_enabled       = false
    tls_rsa_with_aes128_cbc_sha_ciphers_enabled          = false
    tls_rsa_with_aes128_gcm_sha256_ciphers_enabled       = true
    tls_rsa_with_aes256_cbc_sha256_ciphers_enabled       = false
    tls_rsa_with_aes256_cbc_sha_ciphers_enabled          = false
    tls_rsa_with_aes256_gcm_sha384_ciphers_enabled       = true
    triple_des_ciphers_enabled                           = false
  }
}

resource "azurerm_api_management_logger" "appi" {
  count               = var.application_insights_instrumentation_key == null ? 0 : 1
  name                = "appinsights"
  api_management_name = azurerm_api_management.this.name
  resource_group_name = var.resource_group_name

  application_insights {
    instrumentation_key = var.application_insights_instrumentation_key
  }
}

resource "azurerm_api_management_diagnostic" "global" {
  count                      = var.application_insights_instrumentation_key == null ? 0 : 1
  identifier                 = "applicationinsights"
  resource_group_name        = var.resource_group_name
  api_management_name        = azurerm_api_management.this.name
  api_management_logger_id   = azurerm_api_management_logger.appi[0].id

  sampling_percentage       = 100
  always_log_errors         = true
  log_client_ip             = false
  verbosity                 = "information"
  http_correlation_protocol = "W3C"

  frontend_request {
    body_bytes = 0
    headers_to_log = ["x-correlation-id", "x-causation-id"]
  }

  frontend_response {
    body_bytes = 0
    headers_to_log = ["x-correlation-id"]
  }

  backend_request {
    body_bytes = 0
    headers_to_log = ["x-correlation-id", "x-causation-id"]
  }

  backend_response {
    body_bytes = 0
    headers_to_log = ["x-correlation-id"]
  }
}
