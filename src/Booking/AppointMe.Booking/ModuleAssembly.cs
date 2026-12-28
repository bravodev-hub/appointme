using System.Reflection;

namespace AppointMe.Booking;

public static class ModuleAssembly
{
    public static Assembly Instance => typeof(ModuleAssembly).Assembly;
}
