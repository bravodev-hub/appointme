using './main.bicep'

param environmentName = 'devtest'

// The Microsoft Entra user or group that administers the SQL server (see infra/README.md, step 1).
param sqlAdminName = readEnvironmentVariable('SQL_ADMIN_NAME')
param sqlAdminObjectId = readEnvironmentVariable('SQL_ADMIN_OBJECT_ID')
param sqlAdminType = readEnvironmentVariable('SQL_ADMIN_TYPE', 'User')

// Entra External ID values, Wolverine transport, and demo flag now live in
// src/AppointMe.Api/appsettings.<Env>.json — Bicep no longer pushes them as App Service
// settings. Only secrets (KV refs), addresses of the resources created here, App Service plumbing,
// and ASPNETCORE_ENVIRONMENT remain in Bicep's appSettings.
//
// The image that the app runs after this deployment (see infra/README.md, step 1). There is no default, because it would
// replace the image of an app that already exists.
param initialContainerImage = readEnvironmentVariable('INITIAL_CONTAINER_IMAGE')

// Custom hostname is optional. Set CUSTOM_HOSTNAME=app.appointme.dev to bind a subdomain
// with a free App Service Managed Certificate. DNS records must already exist at the
// registrar (see infra/modules/custom-domain.bicep header).
param customHostname = readEnvironmentVariable('CUSTOM_HOSTNAME', '')
