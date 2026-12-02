# The platform's terraform.yml sets these two (TF_VAR_props, TF_VAR_deployment_props).
variable "props" {
  type        = string
  description = "JSON with the project properties from bcc-platform-deploy (project_name, app_environment, gcp.project_id, gcp.location)."
  validation {
    condition     = can(jsondecode(var.props))
    error_message = "props must be valid JSON."
  }
}

variable "deployment_props" {
  type        = string
  description = "JSON with the deployment properties from bcc-platform-deploy (repo_name, repo_owner, repo_path, component_name)."
  validation {
    condition     = can(jsondecode(var.deployment_props))
    error_message = "deployment_props must be valid JSON."
  }
}

# The BCC monitoring collector. deploy.yml and infra.yml pass both from the org-level GitHub values the other
# BCC services use (OTEL_EXPORTER_OTLP_ENDPOINT_DEV/_PROD and the secrets OTEL_EXPORTER_OTLP_AUTH_KEY_DEV/_PROD).
variable "otel_exporter_otlp_endpoint" {
  type        = string
  description = "OTLP (gRPC) endpoint of the BCC monitoring collector."
}

variable "otel_exporter_otlp_auth_key" {
  type        = string
  sensitive   = true
  description = "Auth key of the BCC monitoring collector. Written to Secret Manager write-only, never into state."
}

# deploy.yml and infra.yml pass these from the environment secrets OIDC_CLIENT_SECRET and ENTRA_CLIENT_SECRET of the GitHub
# environment. Empty where the provider is off; secrets.tf refuses an empty value where it is on.
variable "oidc_client_secret" {
  type        = string
  sensitive   = true
  default     = ""
  description = "Client secret of the environment's BCC Signon client. Written to Secret Manager write-only, never into state."
}

variable "entra_client_secret" {
  type        = string
  sensitive   = true
  default     = ""
  description = "Client secret of the environment's Entra app registration. Written to Secret Manager write-only, never into state."
}
