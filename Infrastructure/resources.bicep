// Must match the existing plan's region — Function Apps must be co-located
// with their App Service Plan.
@description('Azure region. Must match the existing plan.')
param location string

// Auth: DFM is gated by App Service Easy Auth, configured ONCE in the portal
// (Authentication → Add identity provider → Microsoft → Express). Bicep
// intentionally does NOT manage authsettingsV2 or the auth client secret —
// they live on the Function App across deploys (see comment on dfmAppSettings
// below for how that's preserved).
// DFM_NONCE is also intentionally NOT set — its mere presence makes DFM
// require an x-dfm-nonce header on every request and breaks Easy Auth.

@description('Storage account name (3-24 lowercase alphanumeric, globally unique).')
param storageAccountName string

@description('Demo Function App name (globally unique).')
param demoAppName string

@description('DFM Function App name (globally unique).')
param dfmAppName string

// REUSED, not created. Creating a new B1 Linux plan kept failing with
// capacity errors (03029) across multiple Azure regions, so we hook into
// an existing production plan that already has compute allocated.
@description('Resource group containing the existing App Service Plan to reuse.')
param existingPlanResourceGroup string

@description('Name of the existing App Service Plan to reuse.')
param existingPlanName string

resource plan 'Microsoft.Web/serverfarms@2023-12-01' existing = {
  name: existingPlanName
  scope: resourceGroup(existingPlanResourceGroup)
}

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: storageAccountName
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
  properties: {
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
    allowBlobPublicAccess: false
  }
}

var storageConnectionString = 'DefaultEndpointsProtocol=https;AccountName=${storage.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${storage.listKeys().keys[0].value}'

// Function App #1: hosts the demo orchestrators (.NET 10 isolated).
resource demoApp 'Microsoft.Web/sites@2023-12-01' = {
  name: demoAppName
  location: location
  kind: 'functionapp,linux'
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNET-ISOLATED|10.0'
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      use32BitWorkerProcess: false
      alwaysOn: true
      appSettings: [
        {
          name: 'AzureWebJobsStorage'
          value: storageConnectionString
        }
        {
          name: 'FUNCTIONS_EXTENSION_VERSION'
          value: '~4'
        }
        {
          name: 'FUNCTIONS_WORKER_RUNTIME'
          value: 'dotnet-isolated'
        }
      ]
    }
  }
}

// Function App #2: Durable Functions Monitor.
// Standalone .NET 8 isolated Function App that pulls DFM straight from NuGet
// via WEBSITE_RUN_FROM_PACKAGE. Points at the demo's storage so it can read
// the same task hub.
//
// NOTE: app settings are intentionally NOT managed by Bicep. deploy.sh sets
// them via 'az functionapp config appsettings set', which merges additively
// instead of replacing. That way the MICROSOFT_PROVIDER_AUTHENTICATION_SECRET
// app setting added by portal Easy Auth Express survives every redeploy.
// (Trying to do this in Bicep with union(list(...), ...) hits ARM's circular
// dependency check because the appsettings resource would reference itself.)
resource dfmApp 'Microsoft.Web/sites@2023-12-01' = {
  name: dfmAppName
  location: location
  kind: 'functionapp,linux'
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNET-ISOLATED|8.0'
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      use32BitWorkerProcess: false
      alwaysOn: true
    }
  }
}

output demoFunctionAppName string = demoApp.name
output demoFunctionAppHostName string = demoApp.properties.defaultHostName
output dfmFunctionAppName string = dfmApp.name
output dfmUrl string = 'https://${dfmApp.properties.defaultHostName}'
output storageAccountName string = storage.name
