# Frontend and Mobile

## Applications

- `frontend/admin-portal-web`: admin operations portal
- `frontend/partner-merchant-web`: merchant operations portal
- `frontend/partner-merchant-mobile`: Expo app (iOS/Android)

## Integration Contract

- APIM-only backend access
- typed API clients
- environment-based endpoints and keys
- correlation headers for observability

## UX/Quality Baseline

- responsive, accessible page scaffolding
- loading/error fallback handling
- test scaffolding via Vitest

## Important Security Notes

- no direct calls to Function App endpoints
- do not store secrets in client code
- use APIM subscription/product controls and OAuth access tokens
