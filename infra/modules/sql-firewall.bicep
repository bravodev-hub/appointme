// Lets only the given addresses reach the SQL server.

@description('Logical SQL Server name.')
param serverName string

@description('IPv4 addresses that may connect.')
param allowedAddresses array

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' existing = {
  name: serverName
}

resource rules 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = [
  for (address, index) in allowedAddresses: {
    parent: sqlServer
    name: 'app-service-${index}'
    properties: {
      startIpAddress: address
      endIpAddress: address
    }
  }
]
