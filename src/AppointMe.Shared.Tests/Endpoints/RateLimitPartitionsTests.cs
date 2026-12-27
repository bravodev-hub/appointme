using System.Net;
using System.Security.Claims;
using AppointMe.Shared.Endpoints;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Shared.Tests.Endpoints;

public class RateLimitPartitionsTests
{
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    [Fact]
    public void should_partition_a_signed_in_user_by_their_id()
    {
        var context = Context("203.0.113.7");
        context.User = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user-1")], "test")
        );

        var partition = RateLimitPartitions.PerUser(context, permits: 5, Hour);

        Assert.Equal("user:user-1", partition.PartitionKey);
    }

    [Fact]
    public void should_partition_a_request_without_a_user_by_client_ip()
    {
        var partition = RateLimitPartitions.PerUser(Context("203.0.113.7"), permits: 5, Hour);

        Assert.Equal("ip:203.0.113.7", partition.PartitionKey);
    }

    private static DefaultHttpContext Context(string remoteIp) =>
        new() { Connection = { RemoteIpAddress = IPAddress.Parse(remoteIp) } };
}
