#!/usr/bin/env bash
# Deploys infrastructure (Bicep) and publishes the demo function code.
#
# Usage:
#   ./deploy.sh           Full deploy (infra + DFM settings + code)
#   ./deploy.sh --code    Only publish the demo code (skip infra + DFM settings)
#
# Requires: az (logged in), dotnet, zip. See README for details.

set -euo pipefail

SKIP_INFRA=false
case "${1:-}" in
  ""|"--full")        SKIP_INFRA=false ;;
  "--code"|"--code-only") SKIP_INFRA=true ;;
  *) echo "Unknown argument: $1. Use --code to skip infra, or no argument for full deploy." >&2; exit 1 ;;
esac

# ---- Config -----------------------------------------------------------------
SUBSCRIPTION="3e3c1761-9fde-4918-b6ab-eb471703734b"
EXISTING_PLAN_NAME="plan-m1-marketdatahub-linux-web-prod"   # Linux S1, reused
RESOURCE_GROUP="rg-minus1-demos"
STORAGE_ACCOUNT="stminus1demosdf"
DEMO_APP="func-minus1-demos-df"
DFM_APP="func-minus1-demos-dfm"
# -----------------------------------------------------------------------------

DEPLOYMENT_NAME="minus1-demos"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"

if ! az account show --output none 2>/dev/null; then
  echo "Not logged in to Azure. Run 'az login' first." >&2
  exit 1
fi

if [[ -n "$SUBSCRIPTION" ]]; then
  echo "==> Using subscription $SUBSCRIPTION"
  az account set --subscription "$SUBSCRIPTION"
fi

if [[ "$SKIP_INFRA" != "true" ]]; then
  echo "==> Resolving existing plan $EXISTING_PLAN_NAME ..."
  EXISTING_PLAN_RG=$(az appservice plan list --query "[?name=='$EXISTING_PLAN_NAME'].resourceGroup | [0]" -o tsv)
  LOCATION=$(az appservice plan list --query "[?name=='$EXISTING_PLAN_NAME'].location | [0]" -o tsv)
  if [[ -z "$EXISTING_PLAN_RG" || -z "$LOCATION" ]]; then
    echo "Could not find App Service Plan '$EXISTING_PLAN_NAME'." >&2
    exit 1
  fi
  echo "    rg=$EXISTING_PLAN_RG location=$LOCATION"

  echo "==> Deploying infrastructure (Bicep) to $LOCATION ..."
  az deployment sub create \
    --name "$DEPLOYMENT_NAME" \
    --location "$LOCATION" \
    --template-file "$SCRIPT_DIR/main.bicep" \
    --parameters \
        location="$LOCATION" \
        resourceGroupName="$RESOURCE_GROUP" \
        storageAccountName="$STORAGE_ACCOUNT" \
        demoAppName="$DEMO_APP" \
        dfmAppName="$DFM_APP" \
        existingPlanResourceGroup="$EXISTING_PLAN_RG" \
        existingPlanName="$EXISTING_PLAN_NAME" \
    --output none

  # Additive — preserves MICROSOFT_PROVIDER_AUTHENTICATION_SECRET set by portal Easy Auth.
  echo "==> Setting DFM app settings ..."
  STORAGE_KEY=$(az storage account keys list \
    --resource-group "$RESOURCE_GROUP" \
    --account-name "$STORAGE_ACCOUNT" \
    --query "[0].value" -o tsv)
  STORAGE_CONN="DefaultEndpointsProtocol=https;AccountName=${STORAGE_ACCOUNT};EndpointSuffix=core.windows.net;AccountKey=${STORAGE_KEY}"

  az functionapp config appsettings set \
    --resource-group "$RESOURCE_GROUP" \
    --name "$DFM_APP" \
    --settings \
      "AzureWebJobsStorage=$STORAGE_CONN" \
      "FUNCTIONS_EXTENSION_VERSION=~4" \
      "FUNCTIONS_WORKER_RUNTIME=dotnet-isolated" \
      "WEBSITE_RUN_FROM_PACKAGE=https://www.nuget.org/api/v2/package/DurableFunctionsMonitor.DotNetIsolated/6.8.1" \
      "DFM_HUB_NAME=Minus1DemoHub" \
    --output none
fi

echo "==> Publishing function code to $DEMO_APP ..."
PUBLISH_DIR="$PROJECT_DIR/bin/Release/publish"
ZIP_FILE="$PROJECT_DIR/bin/Release/app.zip"

cd "$PROJECT_DIR"
rm -rf "$PUBLISH_DIR" "$ZIP_FILE"
dotnet publish -c Release -o "$PUBLISH_DIR" --nologo --verbosity quiet
(cd "$PUBLISH_DIR" && zip -qr "$ZIP_FILE" .)

az functionapp deployment source config-zip \
  --resource-group "$RESOURCE_GROUP" \
  --name "$DEMO_APP" \
  --src "$ZIP_FILE" \
  --output none

echo ""
echo "Done."
echo "  Demo app : https://${DEMO_APP}.azurewebsites.net"
if [[ "$SKIP_INFRA" != "true" ]]; then
  echo "  DFM      : https://${DFM_APP}.azurewebsites.net"
fi
