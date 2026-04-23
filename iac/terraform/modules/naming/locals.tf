locals {
  normalized = lower(join("-", [
    var.organization,
    var.platform,
    var.environment,
    var.location_short,
    var.workload,
    var.instance
  ]))

  sanitized = replace(local.normalized, "_", "-")
}
