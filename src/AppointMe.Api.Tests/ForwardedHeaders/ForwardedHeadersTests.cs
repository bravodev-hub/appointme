using System.Net;
using AppointMe.Api.ForwardedHeaders;
using AppointMe.Shared.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AppointMe.Api.Tests.ForwardedHeaders;

public class ForwardedHeadersTests
{
    private const string OriginHost = "app-origin.azurewebsites.net";

    [Fact]
    public async Task should_take_the_address_the_proxy_added_last()
    {
        var context = await Forward(("X-Forwarded-For", "198.51.100.66, 203.0.113.7:51234"));

        Assert.Equal(IPAddress.Parse("203.0.113.7"), context.Connection.RemoteIpAddress);
    }

    [Fact]
    public async Task should_take_the_public_host()
    {
        var context = await Forward(("X-Forwarded-For", "203.0.113.7"), ("X-Original-Host", "app.example.test"));

        Assert.Equal("app.example.test", context.Request.Host.Value);
    }

    [Fact]
    public async Task should_ignore_a_host_other_than_the_public_one()
    {
        var context = await Forward(("X-Forwarded-For", "203.0.113.7"), ("X-Original-Host", "evil.example"));

        Assert.Equal(OriginHost, context.Request.Host.Value);
    }

    private static async Task<HttpContext> Forward(params (string Name, string Value)[] headers)
    {
        await using var services = new ServiceCollection()
            .AddSingleton(Options.Create(new FrontendOptions { BaseUrl = new Uri("https://app.example.test") }))
            .AddAppointMeForwardedHeaders()
            .BuildServiceProvider();
        var middleware = new ForwardedHeadersMiddleware(
            _ => Task.CompletedTask,
            NullLoggerFactory.Instance,
            services.GetRequiredService<IOptions<ForwardedHeadersOptions>>()
        );

        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.5");
        context.Request.Host = new HostString(OriginHost);
        foreach (var (name, value) in headers)
        {
            context.Request.Headers[name] = value;
        }

        await middleware.Invoke(context);
        return context;
    }
}
