@description('Azure region for all resources.')
param location string

@description('Logical SQL Server name.')
param serverName string

@description('Database name.')
param databaseName string

@description('Name of the Microsoft Entra user or group that administers the server.')
param adminName string

@description('Object ID of that user or group.')
param adminObjectId string

@description('Whether the admin is a user or a group.')
@allowed(['User', 'Group'])
param adminType string

@description('Log Analytics workspace that receives the audit log.')
param logAnalyticsWorkspaceId string

@description('Tags applied to the server and database.')
param tags object = {}

@description('Database SKU. Devtest default: Basic (5 DTU, 2 GB cap). Use S0+ when the demo dataset outgrows it.')
param databaseSku object = {
  name: 'Basic'
  tier: 'Basic'
}

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: serverName
  location: location
  tags: tags
  properties: {
    // There is no SQL login, so no password. Azure applies azureADOnlyAuthentication only when it creates the
    // server; infra/README.md describes how to switch an existing one.
    administrators: {
      administratorType: 'ActiveDirectory'
      azureADOnlyAuthentication: true
      login: adminName
      sid: adminObjectId
      principalType: adminType
      tenantId: subscription().tenantId
    }
    version: '12.0'
    publicNetworkAccess: 'Enabled'
    minimalTlsVersion: '1.2'
  }
}

resource database 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: databaseName
  location: location
  tags: tags
  sku: databaseSku
  properties: {
    collation: 'SQL_Latin1_General_CP1_CI_AS'
    zoneRedundant: false
  }
}

// Logs who signs in and who changes users, rights or tables. Azure's default set also logs every query with the
// values in it, which would copy customer data into the logs and use up the workspace's daily cap.
resource auditing 'Microsoft.Sql/servers/auditingSettings@2023-08-01-preview' = {
  parent: sqlServer
  name: 'default'
  properties: {
    state: 'Enabled'
    isAzureMonitorTargetEnabled: true
    auditActionsAndGroups: [
      'SUCCESSFUL_DATABASE_AUTHENTICATION_GROUP'
      'FAILED_DATABASE_AUTHENTICATION_GROUP'
      'DATABASE_PRINCIPAL_CHANGE_GROUP'
      'DATABASE_ROLE_MEMBER_CHANGE_GROUP'
      'DATABASE_PERMISSION_CHANGE_GROUP'
      'SCHEMA_OBJECT_PERMISSION_CHANGE_GROUP'
      'SCHEMA_OBJECT_CHANGE_GROUP'
    ]
  }
}

// The audit log of the whole server is sent from its master database.
resource masterDatabase 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: 'master'
  location: location
  properties: {}
}

resource auditLog 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = {
  scope: masterDatabase
  name: 'sql-audit'
  properties: {
    workspaceId: logAnalyticsWorkspaceId
    logs: [
      {
        category: 'SQLSecurityAuditEvents'
        enabled: true
      }
    ]
  }
}

output serverName string = sqlServer.name
output serverFqdn string = sqlServer.properties.fullyQualifiedDomainName
output databaseName string = database.name
