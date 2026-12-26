// Grants the App Service managed identity the minimum permissions it needs:
//   - AcrPull on the container registry
//   - Key Vault Secrets User on the key vault
//   - Key Vault Crypto Service Encryption User on the key that encrypts the Data Protection keys
//   - Storage Blob Data Contributor on the container that holds them
// These are scoped to the respective resources so a port to Terraform stays mechanical.

@description('Principal ID of the App Service system-assigned managed identity.')
param principalId string

@description('Container Registry name to scope AcrPull onto.')
param containerRegistryName string

@description('Key Vault name to scope Key Vault Secrets User onto.')
param keyVaultName string

@description('Name of the Key Vault key to scope Key Vault Crypto Service Encryption User onto.')
param dataProtectionKeyName string

@description('Storage account that holds the Data Protection keys.')
param storageAccountName string

@description('Blob container to scope Storage Blob Data Contributor onto.')
param dataProtectionContainerName string

var acrPullRoleId = '7f951dda-4ed3-4680-a7ca-43fe172d538d'
var keyVaultSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'
var keyVaultCryptoServiceEncryptionUserRoleId = 'e147488a-f6f5-4113-8e2d-b22465e65bf6'
var storageBlobDataContributorRoleId = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'

resource registry 'Microsoft.ContainerRegistry/registries@2023-11-01-preview' existing = {
  name: containerRegistryName
}

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

resource dataProtectionKey 'Microsoft.KeyVault/vaults/keys@2023-07-01' existing = {
  parent: keyVault
  name: dataProtectionKeyName
}

resource dataProtectionContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' existing = {
  name: '${storageAccountName}/default/${dataProtectionContainerName}'
}

resource acrPull 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: registry
  name: guid(registry.id, principalId, acrPullRoleId)
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', acrPullRoleId)
    principalType: 'ServicePrincipal'
  }
}

resource kvSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, principalId, keyVaultSecretsUserRoleId)
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultSecretsUserRoleId)
    principalType: 'ServicePrincipal'
  }
}

resource dataProtectionKeyUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: dataProtectionKey
  name: guid(dataProtectionKey.id, principalId, keyVaultCryptoServiceEncryptionUserRoleId)
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultCryptoServiceEncryptionUserRoleId)
    principalType: 'ServicePrincipal'
  }
}

resource dataProtectionBlobContributor 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: dataProtectionContainer
  name: guid(dataProtectionContainer.id, principalId, storageBlobDataContributorRoleId)
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', storageBlobDataContributorRoleId)
    principalType: 'ServicePrincipal'
  }
}
