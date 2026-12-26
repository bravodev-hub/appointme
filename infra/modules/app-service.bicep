@description('Azure region for all resources.')
param location string

@description('Globally-unique web app name.')
param name string

@description('Resource ID of the Linux App Service Plan.')
param appServicePlanId string

@description('ACR login server, e.g. acrappointmedevtest.azurecr.io.')
param acrLoginServer string

@description('Initial container image reference. CI updates this to the per-SHA tag on deploy.')
param containerImage string

@description('Key Vault URI (with trailing slash, e.g. https://kv-foo.vault.azure.net/). Use the key-vault module output rather than constructing this here.')
param keyVaultUri string

@description('Application Insights connection string; the API exports traces, metrics and logs to it.')
param appInsightsConnectionString string

@description('ASP.NET Core environment name. Selects which appsettings.<Env>.json overlays appsettings.json.')
param aspNetCoreEnvironment string = 'Devtest'

@description('Tags applied to the web app.')
param tags object = {}

@description('Name of the Key Vault secret holding the SQL connection string.')
param sqlConnectionStringSecretName string = 'AppointMeSql'

@description('Address of the blob that holds the Data Protection keys.')
param dataProtectionBlobUri string

@description('Address of the Key Vault key that encrypts the Data Protection keys, without a version, so that the key can be rotated.')
param dataProtectionKeyUri string

@description('Name of the Key Vault secret holding the Entra External ID client secret (reused for EntraIdentity Graph client).')
param entraExternalIdClientSecretSecretName string = 'EntraExternalIdClientSecret'

resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: name
  location: location
  tags: tags
  kind: 'app,linux,container'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlanId
    httpsOnly: true
    keyVaultReferenceIdentity: 'SystemAssigned'
    siteConfig: {
      linuxFxVersion: 'DOCKER|${containerImage}'
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
      acrUseManagedIdentityCreds: true
      healthCheckPath: '/health'
      // App settings are intentionally minimal: only secrets, addresses of the resources created
      // here, App Service plumbing, and the environment selector. All other configuration lives in
      // appsettings.<Env>.json (committed alongside the code), keyed by ASPNETCORE_ENVIRONMENT.
      appSettings: [
        {
          name: 'WEBSITES_PORT'
          value: '8080'
        }
        {
          name: 'WEBSITES_ENABLE_APP_SERVICE_STORAGE'
          value: 'false'
        }
        {
          name: 'DOCKER_REGISTRY_SERVER_URL'
          value: 'https://${acrLoginServer}'
        }
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: aspNetCoreEnvironment
        }
        {
          name: 'Authentication__EntraExternalId__ClientSecret'
          value: '@Microsoft.KeyVault(SecretUri=${keyVaultUri}secrets/${entraExternalIdClientSecretSecretName}/)'
        }
        {
          name: 'EntraIdentity__ClientSecret'
          value: '@Microsoft.KeyVault(SecretUri=${keyVaultUri}secrets/${entraExternalIdClientSecretSecretName}/)'
        }
        {
          name: 'ConnectionStrings__AppointMeSql'
          value: '@Microsoft.KeyVault(SecretUri=${keyVaultUri}secrets/${sqlConnectionStringSecretName}/)'
        }
        {
          name: 'DataProtection__BlobUri'
          value: dataProtectionBlobUri
        }
        {
          name: 'DataProtection__KeyUri'
          value: dataProtectionKeyUri
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: appInsightsConnectionString
        }
      ]
    }
  }
}

// No password sign-in to Kudu (scm) or FTP. Deployments go through Azure Resource Manager, and the Azure CLI signs in to
// Kudu with Microsoft Entra.
resource kuduPasswordSignIn 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2023-12-01' = {
  parent: webApp
  name: 'scm'
  properties: {
    allow: false
  }
}

resource ftpPasswordSignIn 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2023-12-01' = {
  parent: webApp
  name: 'ftp'
  properties: {
    allow: false
  }
}

output id string = webApp.id
output name string = webApp.name
output defaultHostname string = webApp.properties.defaultHostName
output principalId string = webApp.identity.principalId

@description('Every address the app can connect from, on any plan tier except Premium V4, which reports none.')
output outboundIpAddresses array = empty(webApp.properties.possibleOutboundIpAddresses)
  ? []
  : split(webApp.properties.possibleOutboundIpAddresses, ',')
