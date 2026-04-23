# Network Topology and Traffic Controls

## Subnets

- `snet-public-edge`: APIM External and approved edge-facing path only
- `snet-private-platform-apis`: APIM Internal + business API hub path
- dedicated spoke subnet per business Function App
- `snet-private-data-audit`: data/private platform services tier
- `snet-private-identity-consent`: identity/authorization/mTLS/consent services

## Communication Rules Implemented

1. External ingress terminated at edge and APIM External.
2. APIM External forwards to APIM Internal.
3. Frontend -> backend traffic only through APIM chain.
4. No direct frontend -> Function App calls.
5. API-to-API HTTP via APIM Internal only.
6. Rails interaction from business APIs is asynchronous via Service Bus.
7. Trigger consumption is direct from Service Bus using Managed Identity.
8. No public access for Function, Storage, Cosmos, SQL PE, Key Vault, Service Bus PE.

## NSG Baselines

- Private subnet 1 inbound allowed from public subnet APIM path and approved internal calls.
- Private subnet 2 inbound allowed from private subnet 1 only.
- Private subnet 3 inbound allowed from private subnet 1 and approved control traffic.
- default deny inbound at each private subnet.

## Private DNS + Endpoint Pattern

Private DNS zones and PE bindings implemented for:
- blob/table/dfs
- key vault
- cosmos
- service bus
- SQL server
- app services (zone defined for workload expansion)
