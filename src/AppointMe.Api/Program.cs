using AppointMe.Api.Antiforgery;
using AppointMe.Api.ApiVersioning;
using AppointMe.Api.Authentication;
using AppointMe.Api.Authentication.DemoLogin;
using AppointMe.Api.Authorization;
using AppointMe.Api.DataProtection;
using AppointMe.Api.ErrorHandling;
using AppointMe.Api.ForwardedHeaders;
using AppointMe.Api.Frontend;
using AppointMe.Api.Hangfire;
using AppointMe.Api.HealthChecks;
using AppointMe.Api.Json;
using AppointMe.Api.MultiTenancy;
using AppointMe.Api.OpenApi;
using AppointMe.Api.OpenTelemetry;
using AppointMe.Api.RateLimiting;
using AppointMe.Api.SecurityHeaders;
using AppointMe.Api.Wolverine;
using AppointMe.Booking.Configuration;
using AppointMe.Crm.Configuration;
using AppointMe.Identity.Configuration;
using AppointMe.Organizations.Configuration;
using AppointMe.Shared.Configuration;
using AppointMe.Shared.Database.Migrations;
using AppointMe.Shared.Endpoints;
using JasperFx;

// Two kinds of run boot the app without its real configuration, both in the Codegen environment, whose
// appsettings.Codegen.json supplies placeholder values:
//   1. Wolverine's `codegen` command (`codegen write`, `codegen test`), detected from the command line, so it
//      works without ASPNETCORE_ENVIRONMENT being set.
//   2. The OpenAPI document written on every build, which gets the environment from
//      <OpenApiGenerationEnvironment> in the project file.
var isWolverineCodegenCommand = CodeGenerationDetection.IsRunningCodegenCommand();

var builder = WebApplication.CreateBuilder(
    new WebApplicationOptions { Args = args, EnvironmentName = isWolverineCodegenCommand ? "Codegen" : null }
);

var isCodegen = builder.Environment.IsEnvironment("Codegen");
var isOpenApiGeneration = isCodegen && !isWolverineCodegenCommand;

builder
    .Services.AddAppointMeErrorHandling()
    .AddAppointMeApiVersioning()
    .AddAppointMeMultiTenancy(tenancy => tenancy.FromHeader("X-Company-Id"))
    .AddAppointMeAuthentication(builder.Configuration)
    .AddAppointMeAuthorization()
    .AddAppointMeAntiforgery()
    .AddAppointMeRateLimiting()
    .AddAppointMeJsonOptions()
    .AddAppointMeOpenApi()
    .AddResponseCompression()
    .AddAppointMeOpenTelemetry(builder.Configuration)
    .AddAppointMeHealthChecks();

if (!isCodegen)
{
    builder.Services.AddAppointMeHangfire(builder.Configuration);
}

builder
    .Services.AddSharedModule(builder.Configuration)
    .AddIdentityModule(builder.Configuration)
    .AddOrganizationsModule()
    .AddCrmModule()
    .AddBookingModule();

builder.Services.AddDemoMode(builder.Configuration);

builder.Services.AddAppointMeForwardedHeaders();

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

builder.Services.AddAppointMeDataProtection(builder.Configuration);

builder.Host.AddWolverine(builder.Configuration, builder.Environment, isCodegen);

var app = builder.Build();

// Commands such as `help` and `describe` build the app too, but don't start it.
var isStarting = args is [] or ["run", ..] || args[0].StartsWith('-');

if (isStarting && !isCodegen)
{
    // Only the migrations create the database on a new server, and Hangfire connects to it as soon as its
    // dashboard is mapped below.
    await app.MigrateDatabases();
}

app.UseAppointMeForwardedHeaders();
app.UseAppointMeSecurityHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseExceptionHandler();
app.UseAppointMeFrontendFiles();
app.UseAppointMeMultiTenancy();
app.UseAuthentication();
app.UseAuthorization();
app.UseAppointMeAntiforgery();
app.UseRateLimiter();

app.MapEndpoints();
app.MapAppointMeHealthChecks();

if (!isCodegen)
{
    app.MapAppointMeHangfireDashboard();
}

app.MapAppointMeFrontend();

// The OpenAPI build step only needs a running host, and it fails the build on anything written to standard
// error. RunJasperFxCommands reports its command discovery there, so this run starts the host without it.
if (isOpenApiGeneration)
{
    await app.RunAsync();
    return 0;
}

return await app.RunJasperFxCommands(args);
