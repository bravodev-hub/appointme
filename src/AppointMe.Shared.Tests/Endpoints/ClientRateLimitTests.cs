using System.Net;
using AppointMe.Shared.Endpoints;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Shared.Tests.Endpoints;

public class ClientRateLimitTests
{
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    [Fact]
    public void should_give_each_endpoint_and_client_ip_its_own_budget()
    {
        var signup = Endpoint("POST /signup", new ClientRateLimit(10, Hour));
        var demoLogin = Endpoint("GET /login/demo", new ClientRateLimit(60, Hour));

        string[] keys =
        [
            ClientRateLimit.Partition(Context(signup, "203.0.113.7")).PartitionKey,
            ClientRateLimit.Partition(Context(signup, "203.0.113.8")).PartitionKey,
            ClientRateLimit.Partition(Context(demoLogin, "203.0.113.7")).PartitionKey,
        ];

        Assert.Equal(keys.Length, keys.Distinct().Count());
    }

    [Fact]
    public void should_allow_the_permits_the_endpoint_declares()
    {
        var partition = ClientRateLimit.Partition(
            Context(Endpoint("POST /signup", new ClientRateLimit(2, Hour)), "203.0.113.7")
        );
        using var limiter = partition.Factory(partition.PartitionKey);

        using var first = limiter.AttemptAcquire();
        using var second = limiter.AttemptAcquire();
        using var third = limiter.AttemptAcquire();

        Assert.True(first.IsAcquired && second.IsAcquired && !third.IsAcquired);
    }

    [Fact]
    public void should_not_limit_an_endpoint_that_declares_no_client_limit()
    {
        var partition = ClientRateLimit.Partition(Context(Endpoint("GET /me"), "203.0.113.7"));
        using var limiter = partition.Factory(partition.PartitionKey);

        using var lease = limiter.AttemptAcquire(permitCount: 1000);

        Assert.True(lease.IsAcquired);
    }

    private static Endpoint Endpoint(string displayName, params object[] metadata) =>
        new(requestDelegate: null, new EndpointMetadataCollection(metadata), displayName);

    private static DefaultHttpContext Context(Endpoint endpoint, string remoteIp)
    {
        var context = new DefaultHttpContext { Connection = { RemoteIpAddress = IPAddress.Parse(remoteIp) } };
        context.SetEndpoint(endpoint);
        return context;
    }
}
