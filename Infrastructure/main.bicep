// Subscription-scoped entry point. Creates the resource group and
// hands off to the resources module that provisions everything inside it.
targetScope = 'subscription'

@description('Azure region for the resource group and all resources.')
param location string = 'norwayeast'

@description('Name of the resource group.')
param resourceGroupName string = 'rg-minus1-demos'

// NOTE: these three names must be GLOBALLY unique across Azure
// (storage + *.azurewebsites.net). Override them from deploy.sh.
@description('Storage account name (3-24 lowercase alphanumeric, globally unique).')
param storageAccountName string = 'stmin1demos${uniqueString(subscription().id, resourceGroupName)}'

@description('Demo Function App name (globally unique).')
param demoAppName string = 'func-minus1-demos-${uniqueString(subscription().id, resourceGroupName)}'

@description('DFM Function App name (globally unique).')
param dfmAppName string = 'func-minus1-dfm-${uniqueString(subscription().id, resourceGroupName)}'

// We REUSE an existing App Service Plan instead of creating a new one,
// because creating a fresh B1 Linux plan repeatedly hit capacity errors
// (03029) across norwayeast / northeurope / westeurope. The existing plan
// already has allocated capacity, so the Function Apps just hook into it.
@description('Resource group containing the existing App Service Plan to reuse.')
param existingPlanResourceGroup string

@description('Name of the existing App Service Plan to reuse. Must be Linux and B1 or higher.')
param existingPlanName string

resource rg 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: resourceGroupName
  location: location
}

module resources 'resources.bicep' = {
  name: 'minus1-demos-resources'
  scope: rg
  params: {
    location: location
    storageAccountName: storageAccountName
    demoAppName: demoAppName
    dfmAppName: dfmAppName
    existingPlanResourceGroup: existingPlanResourceGroup
    existingPlanName: existingPlanName
  }
}

output resourceGroupName string = rg.name
output demoFunctionAppName string = resources.outputs.demoFunctionAppName
output demoFunctionAppHostName string = resources.outputs.demoFunctionAppHostName
output dfmFunctionAppName string = resources.outputs.dfmFunctionAppName
output dfmUrl string = resources.outputs.dfmUrl
