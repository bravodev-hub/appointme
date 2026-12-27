using AppointMe.Shared.Configuration;
using Microsoft.Extensions.Options;
// This namespace hides ASP.NET's ForwardedHeaders enum, so it is reached through the alias.
using HttpOverrides = Microsoft.AspNetCore.HttpOverrides;

namespace AppointMe.Api.ForwardedHeaders;

/// <summary>
/// The proxy in front of the app reports the client's IP, scheme and public host; the app takes the last value it
/// added. Don't also set ASPNETCORE_FORWARDEDHEADERS_ENABLED: it adds this middleware a second time, and the second
/// read takes a value the client sent.
/// </summary>
internal static class ForwardedHeadersExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppointMeForwardedHeaders()
        {
            services
                .AddOptions<ForwardedHeadersOptions>()
                .Configure<IOptions<FrontendOptions>>(
                    (options, frontend) =>
                    {
                        options.ForwardedHeaders =
                            HttpOverrides.ForwardedHeaders.XForwardedFor
                            | HttpOverrides.ForwardedHeaders.XForwardedProto
                            | HttpOverrides.ForwardedHeaders.XForwardedHost;
                        // The Cloudflare Worker fronting devtest rewrites Host to the azurewebsites
                        // origin and carries the public hostname here instead.
                        options.ForwardedHostHeaderName = "X-Original-Host";
                        // Only the public host is accepted, so a forged one is ignored. The middleware compares hosts
                        // without ports.
                        options.AllowedHosts = [frontend.Value.BaseUrl.IdnHost];
                        options.KnownIPNetworks.Clear();
                        options.KnownProxies.Clear();
                    }
                );

            return services;
        }
    }

    extension(IApplicationBuilder app)
    {
        public IApplicationBuilder UseAppointMeForwardedHeaders()
        {
            return app.UseForwardedHeaders();
        }
    }
}
