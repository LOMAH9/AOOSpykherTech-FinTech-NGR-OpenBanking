# Assumptions and Limitations

- Built-in Azure Policy IDs are placeholders until tenant policy catalog values are supplied.
- Some infrastructure/service settings are modeled as enterprise assumptions and require environment-specific confirmation.
- Current repository includes production-grade scaffolding and one fully implemented vertical slice (Collections). Remaining modules use baseline workflow scaffolds and require deeper domain implementation.
- Local environment currently lacks Terraform CLI in this session, so Terraform validate/fmt was not executed here.
- `dotnet build` may fail in restricted environments due restore/policy constraints; verify in CI runner with full package feed access.
