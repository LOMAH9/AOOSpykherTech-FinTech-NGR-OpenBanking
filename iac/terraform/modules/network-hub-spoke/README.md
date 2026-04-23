# Hub-Spoke Shared VNet Module

Implements a regulated-network baseline:
- `snet-public-edge`: internet-facing APIM external/edge path only
- `snet-private-platform-apis`: APIM internal + business API hub/spokes
- `snet-private-data-audit`: data services private tier
- `snet-private-identity-consent`: identity/authorization/mTLS/consent tier
- dedicated spoke subnet per Function App with delegation to `Microsoft.Web/serverFarms`

NSG rules are opinionated toward the platform communication controls documented in `docs/platform/NetworkTopology.md`.
