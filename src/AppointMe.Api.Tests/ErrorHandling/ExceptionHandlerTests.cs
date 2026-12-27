using System.Text.Json;
using AppointMe.Api.ErrorHandling;
using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Domain.Errors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AppointMe.Api.Tests.ErrorHandling;

public class ExceptionHandlerTests
{
    [Fact]
    public async Task should_answer_without_the_id_when_something_is_not_found()
    {
        var detail = await DetailFor(new NotFoundException("customer", Guid.NewGuid()));

        Assert.Equal("This customer no longer exists.", detail);
    }

    [Fact]
    public async Task should_answer_without_the_names_of_the_missing_permissions()
    {
        var detail = await DetailFor(new MissingPermissionException([new Permission("customers", "delete")]));

        Assert.Equal("You don't have permission to do this.", detail);
    }

    [Fact]
    public async Task should_answer_with_an_unexpected_exception_in_development()
    {
        var problem = await ProblemFor(new InvalidOperationException("The cause."), Environments.Development);

        Assert.Equal("Unexpected error occurred.", problem.GetProperty("detail").GetString());
        Assert.Equal("System.InvalidOperationException: The cause.", problem.GetProperty("exception").GetString());
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Devtest")]
    public async Task should_not_answer_with_an_unexpected_exception_outside_development(string environmentName)
    {
        var problem = await ProblemFor(new InvalidOperationException("The cause."), environmentName);

        Assert.DoesNotContain("The cause.", problem.GetRawText(), StringComparison.Ordinal);
    }

    private static async Task<string?> DetailFor(Exception exception)
    {
        var problem = await ProblemFor(exception, Environments.Production);
        return problem.GetProperty("detail").GetString();
    }

    private static async Task<JsonElement> ProblemFor(Exception exception, string environmentName)
    {
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IHostEnvironment>(new HostEnvironment(environmentName))
            .AddAppointMeErrorHandling()
            .BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services, Response = { Body = new MemoryStream() } };

        foreach (var handler in services.GetServices<IExceptionHandler>())
        {
            if (await handler.TryHandleAsync(context, exception, TestContext.Current.CancellationToken))
            {
                break;
            }
        }

        context.Response.Body.Position = 0;
        using var problem = await JsonDocument.ParseAsync(
            context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken
        );
        return problem.RootElement.Clone();
    }
}
