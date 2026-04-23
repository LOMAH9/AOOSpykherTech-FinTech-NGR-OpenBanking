output "vnet_id" { value = azurerm_virtual_network.this.id }
output "vnet_name" { value = azurerm_virtual_network.this.name }
output "public_subnet_id" { value = azurerm_subnet.public.id }
output "private_subnet1_id" { value = azurerm_subnet.private1.id }
output "private_subnet2_id" { value = azurerm_subnet.private2.id }
output "private_subnet3_id" { value = azurerm_subnet.private3.id }
output "function_spoke_subnet_ids" { value = { for k, v in azurerm_subnet.function_spokes : k => v.id } }
