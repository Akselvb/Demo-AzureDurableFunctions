#!/usr/bin/env bash
#
# Deletes the whole resource group (everything this demo created) and the
# subscription-scope deployment record so the same name can be reused
# (e.g. when re-deploying to a different region).
#
# Does NOT delete the AAD app registration used by DFM Easy Auth — that lives
# at tenant scope and survives teardown. See the printed reminder at the end.
#
#   ./teardown.sh

set -euo pipefail

RESOURCE_GROUP="rg-minus1-demos"
DEPLOYMENT_NAME="minus1-demos"
DFM_CLIENT_ID="19721877-956e-4078-af96-a0a40f05da66"

if ! az account show --output none 2>/dev/null; then
  echo "Not logged in to Azure. Run 'az login' first." >&2
  exit 1
fi

echo "==> Deleting subscription-scope deployment $DEPLOYMENT_NAME ..."
az deployment sub delete --name "$DEPLOYMENT_NAME" --output none 2>/dev/null || true

echo "==> Deleting resource group $RESOURCE_GROUP ..."
az group delete --name "$RESOURCE_GROUP" --yes --no-wait

echo ""
echo "Delete started (running in the background)."
echo ""
echo "REMINDER: The DFM AAD app registration ($DFM_CLIENT_ID) lives in"
echo "Entra ID (tenant scope) and is NOT deleted. The auth config and its"
echo "client secret on the Function App ARE gone with the RG."
echo ""
echo "After the next ./deploy.sh you'll need to redo the portal Easy Auth"
echo "setup (Authentication → Add identity provider → Microsoft → Express)"
echo "to put auth back on DFM. See Infrastructure/README.md → 'Etter teardown'."
