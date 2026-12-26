@description('Azure region for all resources.')
param location string

@description('Globally-unique Key Vault name.')
@maxLength(24)
param name string

@description('Tags applied to the vault.')
param tags object = {}

@description('Tenant ID for RBAC.')
param tenantId string = subscription().tenantId

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: name
  location: location
  tags: tags
  properties: {
    tenantId: tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 7
    enablePurgeProtection: null
    publicNetworkAccess: 'Enabled'
  }
}

// Encrypts the Data Protection keys. When it's lost, everyone has to sign in again.
resource dataProtectionKey 'Microsoft.KeyVault/vaults/keys@2023-07-01' = {
  parent: keyVault
  name: 'data-protection'
  properties: {
    kty: 'RSA'
    keySize: 2048
    keyOps: [
      'wrapKey'
      'unwrapKey'
    ]
  }
}

output id string = keyVault.id
output name string = keyVault.name
output uri string = keyVault.properties.vaultUri
output dataProtectionKeyName string = dataProtectionKey.name
output dataProtectionKeyUri string = dataProtectionKey.properties.keyUri
