using AppointMe.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

if (!builder.ExecutionContext.IsPublishMode)
{
    DevCertificate.EnsureTrusted();
}

var passwordParameter = builder.AddParameter("sqlPassword", "Password1");

var sqlServer = builder
    .AddSqlServer("appointme-sql", passwordParameter)
    .WithImage("mssql/server:2025-CU10-ubuntu-24.04")
    .WithHostPort(60740)
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

var database = sqlServer.AddDatabase("AppointMeSql", "AppointMe");

var keycloak = builder
    .AddKeycloak("keycloak", 8082, builder.AddParameter("username", "admin"), builder.AddParameter("password", "admin"))
    .WithDataVolume()
    .WithRealmImport("appointme-realm.json")
    .WithLifetime(ContainerLifetime.Persistent);

// Keycloak's single endpoint is named "http", but Aspire switches its scheme to https whenever a trusted
// dev certificate is available. Handing the API this reference (instead of the fixed https URL in its
// appsettings.Development.json, which stays for running outside Aspire) keeps the API on whatever scheme
// Keycloak actually serves.
var keycloakEndpoint = keycloak.GetEndpoint("http");

var mailpit = builder
    .AddContainer("Mailpit", "axllent/mailpit", "v1.32.0")
    .WithEndpoint(8026, 8025, name: "web-ui", scheme: "http")
    .WithEndpoint(1026, 1025, name: "smtp-server")
    .WithLifetime(ContainerLifetime.Persistent);

var appointmeApi = builder
    .AddDotnetProject("appointme-api", "../AppointMe.Api/AppointMe.Api.csproj", options =>
        options.LaunchProfileName = "https"
    )
    .WithReference(database)
    .WithReference(keycloak)
    .WithEnvironment(
        "Authentication__Keycloak__Authority",
        ReferenceExpression.Create($"{keycloakEndpoint}/realms/appointme")
    )
    .WithEnvironment("KeycloakAdmin__BaseUrl", keycloakEndpoint)
    .WaitFor(database)
    .WaitFor(keycloak)
    .WaitFor(mailpit)
    .WithHttpHealthCheck("/health", endpointName: "https")
    .WithExternalHttpEndpoints();

sqlServer.WithCommand(
    "reset-local-data",
    "Reset local data",
    context => LocalData.Reset(context, [sqlServer.Resource, keycloak.Resource], appointmeApi.Resource),
    new CommandOptions
    {
        Description = "Deletes the database and all Keycloak data. Both start again as on the first run.",
        ConfirmationMessage = "Delete the local database and all local Keycloak users?",
        IconName = "Delete",
    }
);

appointmeApi.WithCommand(
    "convert-id",
    "Convert an id",
    IdConverter.Convert,
    new CommandOptions
    {
        Description = "Turns an id of the API into the GUID that the database and the logs have, or a GUID into an id.",
        Arguments =
        [
            new InteractionInput
            {
                Name = "id",
                Label = "Id or GUID",
                Description =
                    "For an id, write its prefix in front of the GUID: cus_01890a5d-ac96-774b-bcce-b302099a8057",
                Placeholder = "cus_01h455vb4pex5vsknk084sn02q",
                InputType = InputType.Text,
                Required = true,
            },
        ],
        IconName = "ArrowSwap",
        IsHighlighted = true,
    }
);

// AddViteApp runs `npm install` first and gives the app a single endpoint named "http". The dev server uses the
// .NET dev certificate, and the Keycloak realm's redirect URIs and the API's Frontend:BaseUrl expect
// https://localhost:5173, so that endpoint is pinned to 5173 and switched to https rather than adding a second one.
// --no-save installs the locked versions without rewriting package-lock.json, so a launch never leaves lockfile
// changes behind (npm install would otherwise rewrite it whenever the local npm differs from the one that wrote it).
#pragma warning disable ASPIRECERTIFICATES001 // The certificate methods are for evaluation only
builder
    .AddViteApp(name: "appointme-frontend", appDirectory: "../AppointMe.Frontend")
    .WithNpm(installArgs: ["--no-save"])
    .WithHttpsDeveloperCertificate()
    .WithHttpsCertificateConfiguration(context =>
    {
        context.EnvironmentVariables["HTTPS_CERTIFICATE"] = context.CertificatePath;
        context.EnvironmentVariables["HTTPS_CERTIFICATE_KEY"] = context.KeyPath;
        return Task.CompletedTask;
    })
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = 5173;
        endpoint.UriScheme = "https";
    })
    .WithReference(appointmeApi)
    .WaitFor(appointmeApi);
#pragma warning restore ASPIRECERTIFICATES001

await builder.Build().RunAsync();
