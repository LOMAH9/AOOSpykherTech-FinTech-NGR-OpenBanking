locals {
  subscription_suffix = substr(replace(var.subscription_id, "-", ""), 0, 6)

  tags = {
    environment        = var.environment
    owner              = var.owner
    costCenter         = var.cost_center
    dataClassification = "restricted"
    complianceTier     = "regulated-banking"
    workload           = "merchant-treasury-paybybank"
    managedBy          = "terraform"
  }

  business_functions = {
    merchants                          = "10.40.10.0/24"
    consentsandpartners                = "10.40.11.0/24"
    identityaccessconsent              = "10.40.12.0/24"
    cashflowanalyticsintel             = "10.40.13.0/24"
    collections                        = "10.40.14.0/24"
    payouts                            = "10.40.15.0/24"
    reconciliations                    = "10.40.16.0/24"
    riskscoring                        = "10.40.17.0/24"
    rails                              = "10.40.18.0/24"
  }

  built_in_assignments = {
    for k, id in var.builtin_policy_definition_ids : "asg-${k}" => {
      display_name         = "Guardrail ${k}"
      description          = "Built-in policy assignment for ${k}"
      policy_definition_id = id
      enforcement_mode     = "Default"
      location             = var.location
      parameters           = null
      identity_enabled     = false
    } if trim(id) != ""
  }

  function_apps = local.business_functions

  function_name_codes = {
    merchants                        = "mrc"
    consentsandpartners              = "cnp"
    identityaccessconsent            = "iac"
    cashflowanalyticsintel           = "sci"
    collections                      = "col"
    payouts                          = "pay"
    reconciliations                  = "rec"
    riskscoring                      = "rsk"
    rails                            = "ral"
  }

  function_queue_prefixes = {
    merchants                        = "merchants"
    consentsandpartners              = "consents-partners"
    identityaccessconsent            = "identity-access-consent"
    cashflowanalyticsintel           = "cashflow-intel"
    collections                      = "collections"
    payouts                          = "payouts"
    reconciliations                  = "reconciliations"
    riskscoring                      = "risk-scoring"
    rails                            = "rails"
  }
}
