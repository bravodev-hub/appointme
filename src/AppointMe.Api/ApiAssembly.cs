using System.Reflection;

namespace AppointMe.Api;

public static class ApiAssembly
{
    public static Assembly Instance => typeof(ApiAssembly).Assembly;
}
