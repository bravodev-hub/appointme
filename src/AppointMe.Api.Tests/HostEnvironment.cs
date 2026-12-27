using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AppointMe.Api.Tests;

internal sealed class HostEnvironment(string environmentName) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = environmentName;
    public string ApplicationName { get; set; } = "tests";
    public string ContentRootPath { get; set; } = "";
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
