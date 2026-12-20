using System.Text.Json;
using AppointMe.Api.ErrorHandling;
using AppointMe.Shared.Domain.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AppointMe.Api.Tests.ErrorHandling;

public class ValidationExceptionHandlerTests
{
    [Fact]
    public async Task should_write_the_error_code_next_to_the_message()
    {
        using var problem = await Handle(new ValidationException("Too soon.", code: "invitation_sent_recently"));

        Assert.Equal("Too soon.", problem.RootElement.GetProperty("error").GetString());
        Assert.Equal("invitation_sent_recently", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task should_leave_out_the_code_when_the_exception_has_none()
    {
        using var problem = await Handle(new ValidationException("Invalid."));

        Assert.False(problem.RootElement.TryGetProperty("code", out _));
    }

    private static async Task<JsonDocument> Handle(ValidationException exception)
    {
        var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services, Response = { Body = new MemoryStream() } };
        var handler = new ValidationExceptionHandler(services.GetRequiredService<IProblemDetailsService>(),
            NullLogger<ValidationExceptionHandler>.Instance);

        await handler.TryHandleAsync(context, exception, CancellationToken.None);

        context.Response.Body.Position = 0;
        return await JsonDocument.ParseAsync(context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken);
    }
}
